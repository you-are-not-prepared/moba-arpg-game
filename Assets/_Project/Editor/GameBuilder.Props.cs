using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Moba.EditorTools
{
    // Map props (game#50): low-poly trees, rocks, crystals, pillars, stalagmites and braziers, made in code (no
    // outside models). They stand on the wall tops, or are small enough to walk over (grass tufts, pebbles), so they
    // never change the NavMesh or sight. Each map has a theme; props are merged into one mesh per 20m chunk and material.
    public static partial class GameBuilder
    {
        enum PropTheme { None, Forest, Zones, Cave, Ruins, Tropical, Sky, Steppe, Gloam, Snow, Machine }

        const float PropChunk = 20f;

        static float WallHeight(LayoutSpec spec) => spec.Cave ? 3.5f : 3f;

        // ---------- Shapes (flat-shaded: every triangle has its own vertices) ----------

        // A cone or a tapered prism round `at`, pointing up. `bottom` closes it underneath (for canopies in the air).
        static void Cone(MeshBuilder b, Vector3 at, float r0, float r1, float h, int sides, float yaw, bool bottom = false)
        {
            Vector3 top = at + Vector3.up * h;
            for (int i = 0; i < sides; i++)
            {
                float a0 = yaw + i * 2f * Mathf.PI / sides, a1 = yaw + (i + 1) * 2f * Mathf.PI / sides;
                var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 p0 = at + d0 * r0, p1 = at + d1 * r0;
                if (r1 <= 0.001f)
                    b.Triangle(p0, p1, top, d0 + d1);
                else
                {
                    Vector3 q0 = top + d0 * r1, q1 = top + d1 * r1;
                    b.Triangle(p0, p1, q1, d0 + d1);
                    b.Triangle(p0, q1, q0, d0 + d1);
                    b.Triangle(q0, q1, top, Vector3.up);
                }
                if (bottom) b.Triangle(p0, p1, at, Vector3.down);
            }
        }

        static readonly Vector3[] IcoVertices = BuildIcoVertices();
        static readonly int[] IcoTriangles =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
        };

        static Vector3[] BuildIcoVertices()
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            return new[]
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            }.Select(v => v.normalized).ToArray();
        }

        // A lumpy ball (rocks, round canopies): an icosahedron with each corner pushed in or out a little.
        static void Blob(MeshBuilder b, Vector3 center, Vector3 scale, float yaw, float jitter, System.Random rng)
        {
            Quaternion rot = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
            var v = new Vector3[IcoVertices.Length];
            for (int i = 0; i < v.Length; i++)
                v[i] = center + rot * Vector3.Scale(IcoVertices[i] * (1f + ((float)rng.NextDouble() * 2f - 1f) * jitter), scale);
            for (int i = 0; i < IcoTriangles.Length; i += 3)
            {
                Vector3 a = v[IcoTriangles[i]], c1 = v[IcoTriangles[i + 1]], c2 = v[IcoTriangles[i + 2]];
                b.Triangle(a, c1, c2, (a + c1 + c2) / 3f - center);
            }
        }

        // A crystal: a six-sided double point, tilted, its foot a little under the surface.
        static void Crystal(MeshBuilder b, Vector3 at, float radius, float height, Quaternion tilt)
        {
            Vector3 foot = at + tilt * (Vector3.down * 0.15f), tip = at + tilt * (Vector3.up * height);
            Vector3 mid = at + tilt * (Vector3.up * height * 0.3f);
            var ring = new Vector3[6];
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                ring[i] = mid + tilt * new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            }
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = ring[i], q = ring[(i + 1) % 6];
                b.Triangle(p, q, tip, (p + q) * 0.5f - mid + (tip - mid) * 0.1f);
                b.Triangle(p, q, foot, (p + q) * 0.5f - mid - (tip - mid) * 0.1f);
            }
        }

        // ---------- Props ----------

        sealed class PropBatches
        {
            readonly Dictionary<(Material, int, int), MeshBuilder> _batches = new();

            public MeshBuilder For(Material mat, Vector3 at)
            {
                var key = (mat, Mathf.FloorToInt((at.x + MapHalfSize) / PropChunk), Mathf.FloorToInt((at.z + MapHalfSize) / PropChunk));
                if (!_batches.TryGetValue(key, out MeshBuilder builder)) _batches[key] = builder = new MeshBuilder();
                return builder;
            }

            public IEnumerable<((Material, int, int) Key, MeshBuilder Builder)> All => _batches.Select(p => (p.Key, p.Value));
        }

        // The map's prop materials, each made the first time a prop uses it (so a map only gets the ones it needs).
        sealed class PropMats
        {
            readonly LayoutSpec _spec;
            readonly Dictionary<string, Material> _made = new();

            public PropMats(LayoutSpec spec) => _spec = spec;

            Material Get(string name, Color color, float glow = 0f)
            {
                if (_made.TryGetValue(name, out Material mat)) return mat;
                string path = $"Prop_{_spec.Id}_{name}";
                return _made[name] = glow > 0f ? EmissiveMat(path, color, glow) : Mat(path, color);
            }

            public Material Trunk => Get("Trunk", new Color(0.33f, 0.24f, 0.16f));
            public Material Leaves => Get("Leaves", new Color(0.27f, 0.47f, 0.21f));
            public Material LeavesDark => Get("LeavesDark", new Color(0.18f, 0.35f, 0.19f));
            public Material Rock => Get("Rock", _spec.WallSide * 1.1f);
            public Material Grass => Get("Grass", Color.Lerp(_spec.Ground, _spec.BrushColor, 0.6f));
            public Material Pebble => Get("Pebble", Color.Lerp(_spec.Ground, _spec.WallTop, 0.6f));
            public Material Ember => Get("Ember", new Color(1f, 0.42f, 0.12f), 2f);
            public Material EmberRock => Get("EmberRock", new Color(0.2f, 0.16f, 0.15f));
            public Material Ice => Get("Ice", new Color(0.72f, 0.9f, 0.98f), 0.5f);
            public Material Snow => Get("Snow", new Color(0.78f, 0.86f, 0.88f));
            public Material Pillar => Get("Pillar", new Color(0.4f, 0.39f, 0.46f));
            public Material StormCrystal => Get("StormCrystal", new Color(0.72f, 0.55f, 1f), 1.6f);
            public Material Grove => Get("Grove", new Color(0.24f, 0.52f, 0.33f));
            public Material Stalagmite => Get("Stalagmite", new Color(0.26f, 0.23f, 0.23f));
            public Material Rubble => Get("Rubble", new Color(0.21f, 0.19f, 0.2f));
            public Material Iron => Get("Iron", new Color(0.16f, 0.15f, 0.15f));
            public Material Brass => Get("Brass", new Color(0.66f, 0.49f, 0.24f));
            public Material Copper => Get("Copper", new Color(0.55f, 0.31f, 0.2f));
            public Material Verdigris => Get("Verdigris", new Color(0.29f, 0.46f, 0.42f));
            public Material Flame => Get("Flame", new Color(1f, 0.6f, 0.25f), 3f);
            public Material Sandstone => Get("Sandstone", _spec.WallTop * 0.95f);
            public Material Terracotta => Get("Terracotta", new Color(0.76f, 0.38f, 0.25f));
            public Material TerracottaDark => Get("TerracottaDark", new Color(0.64f, 0.31f, 0.21f));
            public Material DryBush => Get("DryBush", new Color(0.46f, 0.45f, 0.24f));
            public Material PalmTrunk => Get("PalmTrunk", new Color(0.55f, 0.43f, 0.29f));
            public Material PalmLeaf => Get("PalmLeaf", new Color(0.26f, 0.56f, 0.22f));
            public Material PalmLeafDark => Get("PalmLeafDark", new Color(0.18f, 0.44f, 0.2f));
            public Material Coconut => Get("Coconut", new Color(0.36f, 0.26f, 0.15f));
            public Material Shell => Get("Shell", new Color(0.96f, 0.9f, 0.82f));
            public Material ShellPink => Get("ShellPink", new Color(0.95f, 0.7f, 0.64f));
            public Material Driftwood => Get("Driftwood", new Color(0.66f, 0.6f, 0.5f));
        }

        // How far each solid cell is from open ground, in cells (8-way); outside the map counts as solid.
        static int[] SolidDepth(bool[] solid)
        {
            var depth = new int[solid.Length];
            var queue = new Queue<int>();
            for (int i = 0; i < solid.Length; i++)
            {
                if (solid[i]) depth[i] = int.MaxValue;
                else queue.Enqueue(i);
            }
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                int x = i % SolidSize, z = i / SolidSize;
                for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, nz = z + dz;
                    if (nx < 0 || nz < 0 || nx >= SolidSize || nz >= SolidSize) continue;
                    int n = nz * SolidSize + nx;
                    if (depth[n] <= depth[i] + 1) continue;
                    depth[n] = depth[i] + 1;
                    queue.Enqueue(n);
                }
            }
            return depth;
        }

        static int SolidIndex(Vector3 p)
        {
            int x = Mathf.FloorToInt((p.x + MapHalfSize) / SolidCell), z = Mathf.FloorToInt((p.z + MapHalfSize) / SolidCell);
            return x < 0 || z < 0 || x >= SolidSize || z >= SolidSize ? -1 : z * SolidSize + x;
        }

        // Places the map's props and returns their root (outside the map, so the NavMesh never sees them).
        static Transform BuildProps(LayoutSpec spec, bool[] solid, List<Mesh> meshes)
        {
            if (spec.Props == PropTheme.None) return null;
            var m = new PropMats(spec);
            var batches = new PropBatches();
            var rng = new System.Random(spec.Id.Aggregate(7, (h, c) => unchecked(h * 31 + c)) & 0x7fffffff);
            float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            bool Chance(float p) => rng.NextDouble() < p;
            int[] depth = SolidDepth(solid);
            float top = WallHeight(spec);

            void Conifer(Vector3 at, float s, Material leaves)
            {
                float yaw = Range(0f, Mathf.PI);
                Cone(batches.For(m.Trunk, at), at, 0.18f * s, 0.12f * s, 0.9f * s, 5, yaw);
                Cone(batches.For(leaves, at), at + Vector3.up * 0.6f * s, 1.05f * s, 0f, 1.5f * s, 7, yaw, bottom: true);
                Cone(batches.For(leaves, at), at + Vector3.up * 1.35f * s, 0.8f * s, 0f, 1.3f * s, 7, yaw + 0.3f, bottom: true);
                Cone(batches.For(leaves, at), at + Vector3.up * 2.05f * s, 0.55f * s, 0f, 1.05f * s, 7, yaw + 0.6f, bottom: true);
            }

            // A conifer with snow on its upper branches.
            void SnowConifer(Vector3 at, float s)
            {
                float yaw = Range(0f, Mathf.PI);
                Cone(batches.For(m.Trunk, at), at, 0.18f * s, 0.12f * s, 0.9f * s, 5, yaw);
                Cone(batches.For(m.LeavesDark, at), at + Vector3.up * 0.6f * s, 1.05f * s, 0f, 1.5f * s, 7, yaw, bottom: true);
                Cone(batches.For(Chance(0.5f) ? m.Snow : m.LeavesDark, at), at + Vector3.up * 1.35f * s, 0.8f * s, 0f, 1.3f * s, 7, yaw + 0.3f, bottom: true);
                Cone(batches.For(m.Snow, at), at + Vector3.up * 2.05f * s, 0.55f * s, 0f, 1.05f * s, 7, yaw + 0.6f, bottom: true);
            }

            void RoundTree(Vector3 at, float s, Material leaves)
            {
                float yaw = Range(0f, Mathf.PI);
                Cone(batches.For(m.Trunk, at), at, 0.2f * s, 0.13f * s, 1.3f * s, 5, yaw);
                Blob(batches.For(leaves, at), at + Vector3.up * 2f * s, new Vector3(1f, 0.85f, 1f) * s, yaw, 0.18f, rng);
                if (Chance(0.6f))
                {
                    var side = new Vector3(Range(-0.6f, 0.6f), 0f, Range(-0.6f, 0.6f)) * s;
                    Blob(batches.For(leaves, at), at + side + Vector3.up * 2.5f * s, new Vector3(0.65f, 0.6f, 0.65f) * s, yaw, 0.2f, rng);
                }
            }

            void Rock(Vector3 at, float r, Material mat) =>
                Blob(batches.For(mat, at), at + Vector3.up * r * 0.1f, new Vector3(r * Range(0.9f, 1.2f), r * Range(0.55f, 0.8f), r), Range(0f, Mathf.PI), 0.22f, rng);

            void CrystalCluster(Vector3 at, float s, Material mat)
            {
                int count = rng.Next(3, 6);
                for (int i = 0; i < count; i++)
                {
                    var off = i == 0 ? Vector3.zero : new Vector3(Range(-0.5f, 0.5f), 0f, Range(-0.5f, 0.5f)) * s;
                    Quaternion tilt = Quaternion.Euler(i == 0 ? Range(-8f, 8f) : Range(-35f, 35f), Range(0f, 360f), i == 0 ? Range(-8f, 8f) : Range(-35f, 35f));
                    float h = (i == 0 ? 1.6f : Range(0.6f, 1.1f)) * s;
                    Crystal(batches.For(mat, at), at + off, h * 0.22f, h, tilt);
                }
            }

            // A gear lying flat: one outline with eight teeth, raised, and a hub.
            void Cog(Vector3 at, float r, Material mat)
            {
                MeshBuilder b = batches.For(mat, at);
                float yaw = Range(0f, Mathf.PI);
                const int points = 32;
                Vector3 Rim(int i)
                {
                    float a = yaw + i * Mathf.PI * 2f / points;
                    return at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (i % 4 < 2 ? r : r * 0.78f);
                }
                Vector3 up = Vector3.up * 0.22f;
                for (int i = 0; i < points; i++)
                {
                    Vector3 p = Rim(i), q = Rim(i + 1);
                    b.Triangle(at + up, p + up, q + up, Vector3.up);
                    var outward = Vector3.Cross(Vector3.up, q - p);
                    if (Vector3.Dot(outward, p + q - at * 2f) < 0f) outward = -outward;
                    b.Triangle(p, q, q + up, outward);
                    b.Triangle(p, q + up, p + up, outward);
                }
                Cone(batches.For(m.Iron, at), at + up, r * 0.3f, r * 0.24f, 0.16f, 6, yaw);
            }

            // A boiler: a riveted tank with a domed lid, sometimes a short chimney.
            void Boiler(Vector3 at, float s)
            {
                float yaw = Range(0f, Mathf.PI), h = Range(0.9f, 1.5f) * s;
                Material mat = Chance(0.5f) ? m.Copper : m.Brass;
                Cone(batches.For(mat, at), at, 0.75f * s, 0.75f * s, h, 10, yaw);
                Cone(batches.For(m.Iron, at), at + Vector3.up * h * 0.45f, 0.8f * s, 0.8f * s, 0.12f * s, 10, yaw, bottom: true);
                Cone(batches.For(mat, at), at + Vector3.up * h, 0.75f * s, 0.3f * s, 0.3f * s, 10, yaw);
                if (Chance(0.6f)) Cone(batches.For(m.Iron, at), at + Vector3.up * (h + 0.3f * s), 0.16f * s, 0.2f * s, 0.7f * s, 8, yaw);
            }

            // A run of pipe along the wall top.
            void Pipe(Vector3 at, float length)
            {
                Quaternion turn = Quaternion.Euler(0f, Chance(0.5f) ? 0f : 90f, 0f);
                Material mat = Chance(0.5f) ? m.Verdigris : m.Copper;
                Box(batches.For(mat, at), at + Vector3.up * 0.28f, new Vector3(0.3f, 0.3f, length), turn);
                foreach (float end in new[] { -0.5f, 0.5f })
                    Box(batches.For(m.Iron, at), at + turn * new Vector3(0f, 0.2f, end * length * 0.8f), new Vector3(0.44f, 0.5f, 0.16f), turn);
            }

            void Pillar(Vector3 at, float s)
            {
                float h = Range(1.2f, 2.6f) * s, yaw = Range(0f, Mathf.PI);
                Cone(batches.For(m.Pillar, at), at, 0.45f * s, 0.38f * s, h, 6, yaw);
                // Some carry a crystal on top.
                if (Chance(0.5f)) CrystalCluster(at + Vector3.up * h, 0.5f * s, m.StormCrystal);
            }

            void Stalagmite(Vector3 at, float s)
            {
                Cone(batches.For(m.Stalagmite, at), at, 0.4f * s, 0f, Range(1.2f, 2.2f) * s, 6, Range(0f, Mathf.PI));
                if (Chance(0.5f))
                {
                    var off = new Vector3(Range(-0.6f, 0.6f), 0f, Range(-0.6f, 0.6f)) * s;
                    Cone(batches.For(m.Stalagmite, at), at + off, 0.25f * s, 0f, Range(0.6f, 1.1f) * s, 5, Range(0f, Mathf.PI));
                }
            }

            // A palm: a curved trunk in short tapered pieces, a crown of drooping fronds, a few coconuts.
            void Palm(Vector3 at, float s)
            {
                float yaw = Range(0f, Mathf.PI * 2f);
                var lean = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)) * Range(0.12f, 0.3f) * s;
                const int pieces = 6;
                float h = Range(2.6f, 3.4f) * s, piece = h / pieces;
                Vector3 p = at;
                for (int i = 0; i < pieces; i++)
                {
                    float r0 = Mathf.Lerp(0.2f, 0.12f, i / (float)pieces) * s, r1 = Mathf.Lerp(0.2f, 0.12f, (i + 1f) / pieces) * s;
                    Cone(batches.For(m.PalmTrunk, at), p, r0, r1, piece * 1.05f, 6, yaw + i * 0.4f);
                    p += Vector3.up * piece + lean * (i + 1) / pieces;
                }
                int fronds = rng.Next(6, 9);
                for (int i = 0; i < fronds; i++)
                {
                    float a = yaw + i * Mathf.PI * 2f / fronds + Range(-0.2f, 0.2f);
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    var side = new Vector3(-dir.z, 0f, dir.x) * 0.32f * s;
                    float length = Range(1.6f, 2.1f) * s;
                    Vector3 mid = p + dir * length * 0.55f + Vector3.up * 0.3f * s, tip = p + dir * length + Vector3.down * Range(0.4f, 0.8f) * s;
                    MeshBuilder leaf = batches.For(Chance(0.5f) ? m.PalmLeaf : m.PalmLeafDark, at);
                    var normal = Vector3.Cross(tip - p, side);
                    leaf.Triangle(p, mid - side, tip, normal);
                    leaf.Triangle(p, tip, mid + side, normal);
                    leaf.Triangle(p, mid - side, tip, -normal);
                    leaf.Triangle(p, tip, mid + side, -normal);
                }
                for (int i = 0, n = rng.Next(0, 4); i < n; i++)
                    Blob(batches.For(m.Coconut, at), p + new Vector3(Range(-0.2f, 0.2f), -0.15f, Range(-0.2f, 0.2f)) * s,
                        Vector3.one * 0.13f * s, 0f, 0.1f, rng);
            }

            void Brazier(Vector3 at)
            {
                Cone(batches.For(m.Iron, at), at, 0.12f, 0.1f, 0.5f, 6, 0f);
                Cone(batches.For(m.Iron, at), at + Vector3.up * 0.5f, 0.2f, 0.42f, 0.25f, 8, 0f, bottom: true);
                Crystal(batches.For(m.Flame, at), at + Vector3.up * 0.75f, 0.24f, 0.7f, Quaternion.identity);
                Crystal(batches.For(m.Flame, at), at + new Vector3(0.12f, 0.7f, 0.05f), 0.14f, 0.45f, Quaternion.Euler(12f, 40f, 0f));
            }

            // Which zone a spot on Zones belongs to (the nearest zone within 24m of its centre).
            string ZoneAt(Vector3 p)
            {
                Decor best = null;
                float bestD = 24f;
                foreach (Decor d in spec.Decor)
                {
                    if (!d.Name.StartsWith("Zone_")) continue;
                    float dist = Vector3.Distance(Flat(p), Flat(d.Center));
                    if (dist < bestD) { bestD = dist; best = d; }
                }
                return best?.Name;
            }

            // On a wall top: `d` is how deep inside the wall the spot is (cells of 0.5m).
            void WallProp(Vector3 p, int d)
            {
                Vector3 at = p + Vector3.up * top;
                float room = d * SolidCell + 0.3f; // how far a prop may spread before it hangs over the edge
                switch (spec.Props)
                {
                    case PropTheme.Forest:
                        if (d >= 3)
                        {
                            float s = Mathf.Min(Range(0.85f, 1.25f), room / 1.1f);
                            if (Chance(0.55f)) Conifer(at, s, Chance(0.5f) ? m.LeavesDark : m.Leaves);
                            else RoundTree(at, s, Chance(0.5f) ? m.Leaves : m.LeavesDark);
                        }
                        else if (Chance(0.45f)) Rock(at, Range(0.5f, 1f), m.Rock);
                        break;
                    case PropTheme.Zones:
                        string zone = ZoneAt(p);
                        float zs = Mathf.Min(Range(0.85f, 1.2f), room / 1.1f);
                        if (zone == "Zone_Grove" && d >= 3) RoundTree(at, zs, Chance(0.5f) ? m.Grove : m.Leaves);
                        else if (zone == "Zone_Frost" && d >= 3) Conifer(at, zs, m.Snow);
                        else if (zone == "Zone_Frost" && Chance(0.5f)) CrystalCluster(at, Range(0.6f, 0.9f), m.Ice);
                        else if (zone == "Zone_Ember" && Chance(0.4f)) CrystalCluster(at, Range(0.5f, 0.8f), m.Ember);
                        else if (zone == "Zone_Ember") Rock(at, Range(0.6f, 1.1f), m.EmberRock);
                        else if (zone == "Zone_Storm" && d >= 2 && Chance(0.6f)) Pillar(at, Range(0.8f, 1.1f));
                        else if (zone == "Zone_Storm" && Chance(0.4f)) CrystalCluster(at, Range(0.5f, 0.7f), m.StormCrystal);
                        else if (zone == null && d >= 3 && Chance(0.4f)) Conifer(at, zs, m.LeavesDark);
                        else if (Chance(0.6f)) Rock(at, Range(0.5f, 1f), m.Rock);
                        break;
                    case PropTheme.Cave:
                        if (d <= 6 && Chance(0.45f)) Stalagmite(at, Range(0.7f, 1.3f));
                        else if (Chance(0.12f)) Rock(at, Range(0.5f, 1.1f), m.Rubble);
                        break;
                    case PropTheme.Machine:
                        // Nearly all of it within 6m of where players walk: nobody sees the middle of the rock.
                        if (d > 12 && Chance(0.92f)) break;
                        if (d >= 4 && Chance(0.2f)) Cog(at, Mathf.Min(Range(0.9f, 1.7f), room), Chance(0.6f) ? m.Brass : m.Copper);
                        else if (d >= 3 && Chance(0.13f)) Boiler(at, Mathf.Min(Range(0.8f, 1.3f), room));
                        else if (d >= 4 && Chance(0.25f)) Pipe(at, Range(1.6f, 2.6f));
                        else if (d <= 2 && Chance(0.15f)) Cone(batches.For(m.Iron, at), at, 0.2f, 0.16f, Range(0.5f, 1.1f), 6, 0f);
                        break;
                    case PropTheme.Ruins:
                        if (spec.Walls.Any(w => w.House && DistanceToPolyline(w.Points, p) <= w.Width * 0.5f + 0.3f))
                        {
                            // A ruined house: a tiled roof, some of it fallen in.
                            if (Chance(0.85f))
                                Cone(batches.For(Chance(0.5f) ? m.Terracotta : m.TerracottaDark, at), at, Mathf.Min(1.25f, room), 0f,
                                    Range(0.45f, 0.6f), 4, Mathf.PI * 0.25f);
                        }
                        else if (Mathf.Abs(p.x) <= 32.5f && Mathf.Abs(p.z) <= 32.5f)
                        {
                            // The city wall: battlements along the edges, now and then a broken column.
                            if (d <= 2 && Chance(0.55f)) Cone(batches.For(m.Sandstone, at), at, 0.42f, 0.42f, Range(0.5f, 0.8f), 4, Mathf.PI * 0.25f);
                            else if (d > 2 && Chance(0.1f)) Cone(batches.For(m.Sandstone, at), at, 0.35f, 0.3f, Range(0.8f, 2f), 6, Range(0f, Mathf.PI));
                        }
                        else if (Chance(0.5f)) Rock(at, Range(0.5f, 1f), m.Sandstone);
                        else if (Chance(0.4f)) Blob(batches.For(m.DryBush, at), at + Vector3.up * 0.3f, new Vector3(0.7f, 0.5f, 0.7f), Range(0f, Mathf.PI), 0.25f, rng);
                        break;
                    case PropTheme.Tropical:
                        if (d >= 3 && Chance(0.5f)) Palm(at, Mathf.Min(Range(0.85f, 1.15f), room / 1.1f));
                        else if (Chance(0.45f)) Rock(at, Range(0.5f, 1f), m.Rock);
                        else if (Chance(0.4f)) Blob(batches.For(m.PalmLeafDark, at), at + Vector3.up * 0.3f, new Vector3(0.7f, 0.45f, 0.7f), Range(0f, Mathf.PI), 0.25f, rng);
                        break;
                    case PropTheme.Gloam:
                        // Old trees, crowded and dark, with mossy boulders at the edges.
                        if (d >= 2 && Chance(0.8f))
                        {
                            float s = Mathf.Min(Range(1.1f, 1.6f), room);
                            if (Chance(0.5f)) Conifer(at, s, m.LeavesDark);
                            else RoundTree(at, s, Chance(0.35f) ? m.Leaves : m.LeavesDark);
                        }
                        else if (Chance(0.4f)) Rock(at, Range(0.4f, 0.9f), m.Rock);
                        break;
                    case PropTheme.Steppe:
                        // Bare ridges: boulders, dry bushes, now and then a lone tree.
                        if (d >= 3 && Chance(0.18f)) RoundTree(at, Mathf.Min(Range(0.8f, 1.1f), room / 1.1f), m.DryBush);
                        else if (Chance(0.5f)) Rock(at, Range(0.5f, 1.1f), m.Rock);
                        else if (Chance(0.4f)) Blob(batches.For(m.DryBush, at), at + Vector3.up * 0.3f, new Vector3(0.7f, 0.45f, 0.7f), Range(0f, Mathf.PI), 0.25f, rng);
                        break;
                    case PropTheme.Snow:
                        // Snowy conifers and slate, some of it under snow; sparser on the massifs.
                        if (d > 8 && Chance(0.8f)) break;
                        if (d >= 3 && Chance(0.65f)) SnowConifer(at, Mathf.Min(Range(0.85f, 1.3f), room / 1.1f));
                        else if (Chance(0.55f)) Rock(at, Range(0.5f, 1.1f), Chance(0.4f) ? m.Snow : m.Rock);
                        break;
                    case PropTheme.Sky:
                        // White columns, some broken, and small trees on the bases' rims.
                        if (d <= 2 && Chance(0.3f)) Cone(batches.For(m.Sandstone, at), at, 0.4f, 0.34f, Range(0.6f, 2.4f), 8, Range(0f, Mathf.PI));
                        else if (d >= 2 && Chance(0.4f)) RoundTree(at, Mathf.Min(Range(0.7f, 1f), room / 1.1f), Chance(0.5f) ? m.Leaves : m.Grove);
                        else if (Chance(0.3f)) Rock(at, Range(0.4f, 0.8f), m.Rock);
                        break;
                }
            }

            // Wall tops: a jittered grid.
            float spacing = spec.Props == PropTheme.Cave ? 2.6f : 2.1f;
            for (float z = -MapHalfSize + spacing * 0.5f; z < MapHalfSize; z += spacing)
            for (float x = -MapHalfSize + spacing * 0.5f; x < MapHalfSize; x += spacing)
            {
                var p = new Vector3(x + Range(-0.4f, 0.4f) * spacing, 0f, z + Range(-0.4f, 0.4f) * spacing);
                int i = SolidIndex(p);
                if (i < 0 || !solid[i]) continue;
                WallProp(p, Mathf.Min(depth[i], 1000));
            }

            // Open ground on the outdoor maps: grass tufts and pebbles, low enough to walk over, never on lanes, paths,
            // clearings, bases, camps or brush.
            if (!spec.Cave)
            {
                const float groundSpacing = 1.5f;
                for (float z = -MapHalfSize + 1f; z < MapHalfSize - 1f; z += groundSpacing)
                for (float x = -MapHalfSize + 1f; x < MapHalfSize - 1f; x += groundSpacing)
                {
                    if (!Chance(0.4f)) continue;
                    var p = new Vector3(x + Range(-0.5f, 0.5f) * groundSpacing, 0f, z + Range(-0.5f, 0.5f) * groundSpacing);
                    int i = SolidIndex(p);
                    if (i < 0 || solid[i]) continue;
                    // Skyreach: nothing in the sky or in a current's ring.
                    if (spec.Sky != null && (!spec.Sky.OnLand(p) || spec.Sky.Currents.Any(c => Vector3.Distance(p, c.A) < 2.5f || Vector3.Distance(p, c.B) < 2.5f)))
                        continue;
                    // Tidewater: nothing in the water; shells and driftwood on the sand.
                    if (spec.Lagoon != null)
                    {
                        int sx = i % SolidSize, sz = i / SolidSize;
                        if (spec.Lagoon.IsWet(sx, sz) || spec.Lagoon.OnBridge(p)) continue;
                        if (OnBeach(spec.Lagoon, sx, sz))
                        {
                            if (Chance(0.25f))
                                Blob(batches.For(m.Driftwood, p), p + Vector3.up * 0.04f, new Vector3(Range(0.5f, 0.9f), 0.07f, 0.09f), Range(0f, Mathf.PI), 0.15f, rng);
                            else if (Chance(0.5f))
                                Blob(batches.For(Chance(0.5f) ? m.Shell : m.ShellPink, p), p, new Vector3(Range(0.08f, 0.14f), 0.05f, Range(0.08f, 0.14f)), Range(0f, Mathf.PI), 0.3f, rng);
                            continue;
                        }
                    }
                    if (DistanceToLanes(spec, p) < LaneHalfWidth + 0.6f
                        || spec.Strips.Any(s => DistanceToPolyline(s.Points, p) < s.Width * 0.5f + 0.3f)
                        || spec.Decor.Any(d => Vector3.Distance(Flat(p), Flat(d.Center)) < d.Radius + 0.5f)
                        || spec.Brush.Any(b => Vector3.Distance(Flat(p), Flat(b.Center)) < b.Radius + 0.5f)
                        || spec.Camps.Any(c => Vector3.Distance(Flat(p), Flat(c)) < 4f)
                        || Vector3.Distance(Flat(p), Flat(spec.BlueCore)) < BaseRimOuter + 1f
                        || Vector3.Distance(Flat(p), Flat(spec.RedCore)) < BaseRimOuter + 1f)
                        continue;
                    if (Chance(0.7f))
                    {
                        MeshBuilder g = batches.For(m.Grass, p);
                        int blades = rng.Next(3, 6);
                        for (int k = 0; k < blades; k++)
                        {
                            float yaw = Range(0f, Mathf.PI);
                            var across = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)) * Range(0.07f, 0.12f);
                            Vector3 at = p + new Vector3(Range(-0.2f, 0.2f), 0f, Range(-0.2f, 0.2f));
                            Vector3 tip = at + new Vector3(Range(-0.1f, 0.1f), Range(0.22f, 0.4f), Range(-0.1f, 0.1f));
                            var normal = Vector3.Cross(across, Vector3.up);
                            g.Triangle(at - across, at + across, tip, normal);
                            g.Triangle(at - across, at + across, tip, -normal);
                        }
                    }
                    else Blob(batches.For(m.Pebble, p), p, new Vector3(Range(0.12f, 0.25f), Range(0.06f, 0.12f), Range(0.12f, 0.25f)), Range(0f, Mathf.PI), 0.25f, rng);
                }
            }

            if (spec.Rails != null) RailProps(spec, batches, m);

            // Lamps with a prop: a brazier on the nearest ledge (the light moves to it), or crystals on the walls round it.
            foreach (Lamp lamp in spec.Light.Lamps)
            {
                if (lamp.Prop == LampProp.None) continue;
                if (lamp.Prop == LampProp.Brazier)
                {
                    if (!NearestEdge(lamp.Position, 8f, out Vector3 edge, out Vector3 open)) continue;
                    Brazier(edge + Vector3.up * top);
                    lamp.Position = edge + (open - edge).normalized * 0.8f;
                }
                else
                {
                    Material glow = EmissiveMat($"Prop_{spec.Id}_Crystal_{ColorUtility.ToHtmlStringRGB(lamp.Color)}", lamp.Color, 1.1f);
                    int placed = 0;
                    for (int tries = 0; tries < 200 && placed < 4; tries++)
                    {
                        float a = Range(0f, Mathf.PI * 2f), r = Range(4f, 9f);
                        Vector3 p = lamp.Position + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                        int i = SolidIndex(p);
                        if (i < 0 || !solid[i] || depth[i] > 3) continue;
                        CrystalCluster(p + Vector3.up * top, Range(0.9f, 1.4f), glow);
                        placed++;
                    }
                }
            }

            bool NearestEdge(Vector3 from, float within, out Vector3 edge, out Vector3 open)
            {
                edge = open = from;
                float best = within;
                bool found = false;
                for (float dz = -within; dz <= within; dz += SolidCell)
                for (float dx = -within; dx <= within; dx += SolidCell)
                {
                    Vector3 p = from + new Vector3(dx, 0f, dz);
                    int i = SolidIndex(p);
                    if (i < 0 || !solid[i] || depth[i] != 1) continue;
                    float dist = Mathf.Sqrt(dx * dx + dz * dz);
                    if (dist >= best) continue;
                    best = dist;
                    edge = SolidCenter(i % SolidSize, i / SolidSize);
                    found = true;
                }
                if (!found) return false;
                // The open side: the nearest open cell next to the edge cell.
                for (float dz = -SolidCell; dz <= SolidCell; dz += SolidCell)
                for (float dx = -SolidCell; dx <= SolidCell; dx += SolidCell)
                {
                    int i = SolidIndex(edge + new Vector3(dx, 0f, dz));
                    if (i >= 0 && !solid[i]) { open = SolidCenter(i % SolidSize, i / SolidSize); return true; }
                }
                open = from;
                return true;
            }

            var root = new GameObject("Props").transform;
            foreach (((Material mat, int cx, int cz), MeshBuilder builder) in batches.All)
                AddChunk(root, $"Props_{mat.name}_{cx}_{cz}", builder, mat, meshes);
            return root;
        }
    }
}
