using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Moba.Objectives;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Moba.EditorTools
{
    // Map terrain (game#50; proposal in moba-arpg-ideas maps-and-layouts/mvp-layouts): walls and cliffs from the
    // layout's data instead of random rocks, the sight grid they make (MapTerrain), brush, jungle camps, river and path
    // strips, per-map lighting and post-processing, and the minimap picture. Everything comes from one solid grid, so
    // the walls you see, the NavMesh, what blocks sight and the minimap always agree.
    public static partial class GameBuilder
    {
        // The solid grid: 0.5m cells over the whole map.
        const float SolidCell = 0.5f;
        const int SolidSize = (int)(MapHalfSize * 2f / SolidCell);
        // Walls are built in chunks of this many cells a side (fog of war dims each chunk on its own).
        const int ChunkCells = 20;
        const float BaseRimInner = BaseRadius + 0.3f;
        const float BaseRimOuter = BaseRadius + 2.1f;
        const float MinimapPixelsPerMetre = 2f;

        class WallLine
        {
            public Vector3[] Points;
            public float Width = 4.5f;
            // A ruined house's wall (Breach): roofs on top instead of battlements.
            public bool House;
        }

        // A flat strip on the ground: a river or a path. Walls keep out of it.
        class Strip
        {
            public string Name;
            public Vector3[] Points;
            public float Width;
            public Color Color;
        }

        class BrushSpot
        {
            public Vector3 Center;
            public float Radius;
        }

        // What stands at a lamp (GameBuilder.Props.cs): nothing, a brazier on the nearest ledge, or crystals round it.
        enum LampProp { None, Brazier, Crystals }

        class Lamp
        {
            public Vector3 Position;
            public Color Color;
            public float Range = 12f, Intensity = 2f;
            public LampProp Prop;
        }

        class MapLighting
        {
            public Color Sun = Color.white;
            public float SunIntensity = 1f;
            public Vector3 SunAngles = new(55f, -35f, 0f);
            public Color Sky = new(0.55f, 0.6f, 0.7f), Equator = new(0.45f, 0.46f, 0.45f), GroundLight = new(0.3f, 0.28f, 0.25f);
            public float Exposure, Contrast = 8f, Saturation = 8f, Bloom = 0.4f, Vignette = 0.18f;
            public Color Filter = Color.white;
            public List<Lamp> Lamps = new();
        }

        // ---------- Mirroring (each layout is designed for one part of the map and mirrored, so it's fair) ----------

        // Across the mid lane (x = z): one team's top jungle <-> its bottom jungle on Classic.
        static Vector3 MirrorDiagonal(Vector3 p) => new(p.z, 0f, p.x);
        // Through the centre: Blue <-> Red on Classic.
        static Vector3 PointFlip(Vector3 p) => new(-p.x, 0f, -p.z);
        // x -> -x: Blue <-> Red on Zones and Delve.
        static Vector3 MirrorX(Vector3 p) => new(-p.x, 0f, p.z);
        // z -> -z: north <-> south on Zones.
        static Vector3 MirrorZ(Vector3 p) => new(p.x, 0f, -p.z);

        static IEnumerable<Vector3[]> FourWays(Vector3[] pts, Func<Vector3, Vector3> first, Func<Vector3, Vector3> second)
        {
            Vector3[] b = pts.Select(first).ToArray();
            yield return pts;
            yield return b;
            yield return pts.Select(second).ToArray();
            yield return b.Select(second).ToArray();
        }

        static List<WallLine> Walls4(Func<Vector3, Vector3> first, Func<Vector3, Vector3> second, params Vector3[][] lines) =>
            lines.SelectMany(l => FourWays(l, first, second)).Select(p => new WallLine { Points = p }).ToList();

        static List<BrushSpot> Brush4(Func<Vector3, Vector3> first, Func<Vector3, Vector3> second, params (float X, float Z, float R)[] spots) =>
            spots.SelectMany(s => FourWays(new[] { P(s.X, s.Z) }, first, second).Select(p => new BrushSpot { Center = p[0], Radius = s.R }))
                .ToList();

        static List<Vector3> Points4(Func<Vector3, Vector3> first, Func<Vector3, Vector3> second, params Vector3[] points) =>
            points.SelectMany(p => FourWays(new[] { p }, first, second).Select(q => q[0])).ToList();

        static Vector3[] Line(params Vector3[] points) => points;

        // Zones: a middle path from each base to the Guardian, and one from each zone round to its shard pit.
        static List<Strip> ZonesPaths()
        {
            var path = new Color(0.4f, 0.37f, 0.29f);
            var strips = new List<Strip>
            {
                new() { Name = "PathBlue", Points = Line(P(-44, 0), P(-11, 0)), Width = 5f, Color = path },
                new() { Name = "PathRed", Points = Line(P(44, 0), P(11, 0)), Width = 5f, Color = path },
            };
            int n = 0;
            foreach (Vector3[] pts in FourWays(Line(P(-28, 44), P(-18, 50), P(-3, 44)), MirrorZ, MirrorX))
                strips.Add(new Strip { Name = $"PathOuter{n++}", Points = pts, Width = 5f, Color = path });
            return strips;
        }

        // Delve: warm torches along the shaft and tunnels, cold crystals in the deep, violet ones at the Reliquary.
        static List<Lamp> DelveLamps()
        {
            var torch = new Color(1f, 0.68f, 0.38f);
            var deep = new Color(0.45f, 0.7f, 1f);
            var relic = new Color(0.75f, 0.55f, 1f);
            var lamps = new List<Lamp>();
            foreach (Vector3 p in new[] { P(-38, 12), P(38, 12), P(-28, -24), P(28, -24), P(-22, 44), P(22, 44), P(-39, 36), P(39, 36) })
                lamps.Add(new Lamp { Position = p, Color = torch, Range = 13f, Intensity = 2.5f, Prop = LampProp.Brazier });
            foreach (Vector3 p in new[] { P(0, -40), P(-10, -60), P(10, -60) })
                lamps.Add(new Lamp { Position = p, Color = deep, Range = 15f, Intensity = 3f, Prop = LampProp.Crystals });
            lamps.Add(new Lamp { Position = P(0, 14), Color = relic, Range = 14f, Intensity = 3f, Prop = LampProp.Crystals });
            return lamps;
        }

        // ---------- The solid grid ----------

        static Vector3 SolidCenter(int x, int z) =>
            new(-MapHalfSize + (x + 0.5f) * SolidCell, 0f, -MapHalfSize + (z + 0.5f) * SolidCell);

        static float DistanceToPolyline(Vector3[] pts, Vector3 p)
        {
            if (pts.Length == 1) return Vector3.Distance(Flat(pts[0]), Flat(p));
            float best = float.MaxValue;
            for (int i = 0; i < pts.Length - 1; i++) best = Mathf.Min(best, DistanceToSegment(p, pts[i], pts[i + 1]));
            return best;
        }

        // Where the lanes (and paths that start at a base) leave a base: the rim wall gets a gap there.
        static List<float> BaseGaps(LayoutSpec spec, Vector3 core)
        {
            var gaps = new List<float>();
            void Add(Vector3[] pts)
            {
                Vector3 start = Vector3.Distance(Flat(pts[0]), Flat(core)) < Vector3.Distance(Flat(pts[^1]), Flat(core)) ? pts[0] : pts[^1];
                if (Vector3.Distance(Flat(start), Flat(core)) > BaseRadius + 6f) return;
                // Where the line crosses the rim.
                Vector3[] ordered = start == pts[0] ? pts : pts.Reverse().ToArray();
                Vector3 exit = PointAtDistance(ordered, BaseRadius + 1f, out _);
                for (float d = 0f; d < 40f; d += 0.25f)
                {
                    Vector3 q = PointAtDistance(ordered, d, out _);
                    if (Vector3.Distance(Flat(q), Flat(core)) >= BaseRadius + 1f)
                    {
                        exit = q;
                        break;
                    }
                }
                gaps.Add(Mathf.Atan2(exit.z - core.z, exit.x - core.x));
            }
            foreach (LanePath lane in spec.Lanes) Add(lane.points);
            foreach (Strip s in spec.Strips) Add(s.Points);
            return gaps;
        }

        static bool[] BuildSolidGrid(LayoutSpec spec)
        {
            var solid = new bool[SolidSize * SolidSize];
            var cores = new[] { spec.BlueCore, spec.RedCore };
            var gaps = cores.Select(c => BaseGaps(spec, c)).ToArray();
            for (int z = 0; z < SolidSize; z++)
            for (int x = 0; x < SolidSize; x++)
            {
                Vector3 p = SolidCenter(x, z);
                bool s;
                if (spec.Cave)
                {
                    // Solid rock, with the lane, the tunnels, the chambers and the bases carved out of it.
                    s = DistanceToLanes(spec, p) > LaneHalfWidth + 2f
                        && spec.Carve.All(c => DistanceToPolyline(c.Points, p) > c.Width * 0.5f)
                        && cores.All(c => Vector3.Distance(Flat(p), Flat(c)) > BaseRadius + 1f);
                }
                else
                {
                    s = spec.Walls.Any(w => DistanceToPolyline(w.Points, p) <= w.Width * 0.5f);
                    // The rim wall round each base, open where the lanes leave.
                    for (int c = 0; c < 2 && !s; c++)
                    {
                        float d = Vector3.Distance(Flat(p), Flat(cores[c]));
                        if (d < BaseRimInner || d > BaseRimOuter) continue;
                        float angle = Mathf.Atan2(p.z - cores[c].z, p.x - cores[c].x);
                        s = gaps[c].All(g => Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, g * Mathf.Rad2Deg)) > 24f);
                    }
                    // Walls never cut into lanes, paths, the river, objective clearings or camps.
                    if (s && (DistanceToLanes(spec, p) < LaneHalfWidth + 1.5f
                              || spec.Strips.Any(st => DistanceToPolyline(st.Points, p) < st.Width * 0.5f + 1f)
                              || spec.Decor.Any(d => Vector3.Distance(Flat(p), Flat(d.Center)) < d.Radius + 1.5f)
                              || spec.Camps.Any(c => Vector3.Distance(Flat(p), Flat(c)) < 4.5f)))
                        s = false;
                }
                solid[z * SolidSize + x] = s;
            }
            return solid;
        }

        // The sight grid (MapTerrain): 1m cells, blocked where most of the cell is wall.
        static byte[] SightGrid(bool[] solid, int size)
        {
            int factor = SolidSize / size;
            var bits = new byte[(size * size + 7) / 8];
            for (int z = 0; z < size; z++)
            for (int x = 0; x < size; x++)
            {
                int count = 0;
                for (int dz = 0; dz < factor; dz++)
                for (int dx = 0; dx < factor; dx++)
                    if (solid[(z * factor + dz) * SolidSize + x * factor + dx]) count++;
                if (count * 2 < factor * factor) continue;
                int i = z * size + x;
                bits[i >> 3] |= (byte)(1 << (i & 7));
            }
            return bits;
        }

        // ---------- Wall meshes (marching squares over the solid grid, raised into walls) ----------

        // Each case's inside polygon, counter-clockwise from above: 0-3 = corners (bottom-left, bottom-right,
        // top-right, top-left), 4-7 = edge midpoints (bottom, right, top, left).
        static readonly int[][] MarchingCases =
        {
            new int[0], new[] { 0, 4, 7 }, new[] { 4, 1, 5 }, new[] { 0, 1, 5, 7 }, new[] { 5, 2, 6 },
            new[] { 0, 4, 5, 2, 6, 7 }, new[] { 4, 1, 2, 6 }, new[] { 0, 1, 2, 6, 7 }, new[] { 7, 6, 3 },
            new[] { 0, 4, 6, 3 }, new[] { 4, 1, 5, 6, 3, 7 }, new[] { 0, 1, 5, 6, 3 }, new[] { 7, 5, 2, 3 },
            new[] { 0, 4, 5, 2, 3 }, new[] { 4, 1, 2, 3, 7 }, new[] { 0, 1, 2, 3 },
        };

        sealed class MeshBuilder
        {
            public readonly List<Vector3> Vertices = new();
            public readonly List<int> Triangles = new();

            // A triangle facing `normal` (its winding is fixed to match).
            public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f) (b, c) = (c, b);
                int i = Vertices.Count;
                Vertices.Add(a);
                Vertices.Add(b);
                Vertices.Add(c);
                Triangles.Add(i);
                Triangles.Add(i + 1);
                Triangles.Add(i + 2);
            }

            public void Polygon(IReadOnlyList<Vector3> pts, Vector3 normal)
            {
                for (int i = 1; i < pts.Count - 1; i++) Triangle(pts[0], pts[i], pts[i + 1], normal);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(Vertices);
                mesh.SetTriangles(Triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        // Builds the walls as one top mesh and one side mesh per chunk. The tops also get a hidden floor at 0.9m
        // inside the wall, so no NavMesh is baked inside a wall (the ground there has too little headroom).
        static Transform BuildWalls(LayoutSpec spec, bool[] solid, Transform parent, Material top, Material side, List<Mesh> meshes)
        {
            var root = new GameObject("Walls").transform;
            root.SetParent(parent, false);
            var modifier = root.gameObject.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = 1; // Not Walkable
            float height = WallHeight(spec);
            const float hiddenFloor = 0.9f;
            bool S(int x, int z) => x >= 0 && z >= 0 && x < SolidSize && z < SolidSize && solid[z * SolidSize + x];

            var corner = new Vector3[8];
            var bits = new bool[4];
            int chunks = (SolidSize - 1 + ChunkCells - 1) / ChunkCells;
            for (int cz = 0; cz < chunks; cz++)
            for (int cx = 0; cx < chunks; cx++)
            {
                var tops = new MeshBuilder();
                var sides = new MeshBuilder();
                int x0 = cx * ChunkCells, z0 = cz * ChunkCells;
                int x1 = Mathf.Min(x0 + ChunkCells, SolidSize - 1), z1 = Mathf.Min(z0 + ChunkCells, SolidSize - 1);

                bool full = true;
                for (int z = z0; z <= z1 && full; z++)
                for (int x = x0; x <= x1 && full; x++)
                    full = S(x, z);
                if (full)
                {
                    Vector3 a = SolidCenter(x0, z0), c = SolidCenter(x1, z1);
                    var quad = new[] { a, new Vector3(c.x, 0f, a.z), c, new Vector3(a.x, 0f, c.z) };
                    tops.Polygon(quad.Select(v => v + Vector3.up * height).ToArray(), Vector3.up);
                    tops.Polygon(quad.Select(v => v + Vector3.up * hiddenFloor).ToArray(), Vector3.up);
                }
                else
                {
                    for (int z = z0; z < z1; z++)
                    {
                        // Runs of fully solid squares in a row become one quad.
                        int run = -1;
                        void FlushRun(int end)
                        {
                            if (run < 0) return;
                            Vector3 a = SolidCenter(run, z), c = SolidCenter(end, z + 1);
                            var quad = new[] { a, new Vector3(c.x, 0f, a.z), c, new Vector3(a.x, 0f, c.z) };
                            tops.Polygon(quad.Select(v => v + Vector3.up * height).ToArray(), Vector3.up);
                            tops.Polygon(quad.Select(v => v + Vector3.up * hiddenFloor).ToArray(), Vector3.up);
                            run = -1;
                        }
                        for (int x = x0; x < x1; x++)
                        {
                            bits[0] = S(x, z);
                            bits[1] = S(x + 1, z);
                            bits[2] = S(x + 1, z + 1);
                            bits[3] = S(x, z + 1);
                            int index = (bits[0] ? 1 : 0) | (bits[1] ? 2 : 0) | (bits[2] ? 4 : 0) | (bits[3] ? 8 : 0);
                            if (index == 15)
                            {
                                if (run < 0) run = x;
                                continue;
                            }
                            FlushRun(x);
                            if (index == 0) continue;
                            corner[0] = SolidCenter(x, z);
                            corner[1] = SolidCenter(x + 1, z);
                            corner[2] = SolidCenter(x + 1, z + 1);
                            corner[3] = SolidCenter(x, z + 1);
                            corner[4] = (corner[0] + corner[1]) * 0.5f;
                            corner[5] = (corner[1] + corner[2]) * 0.5f;
                            corner[6] = (corner[2] + corner[3]) * 0.5f;
                            corner[7] = (corner[3] + corner[0]) * 0.5f;
                            int[] poly = MarchingCases[index];
                            tops.Polygon(poly.Select(k => corner[k] + Vector3.up * height).ToArray(), Vector3.up);
                            tops.Polygon(poly.Select(k => corner[k] + Vector3.up * hiddenFloor).ToArray(), Vector3.up);
                            // The contour: polygon edges between two edge midpoints. Inside is on the left (counter-clockwise),
                            // so the outside is on the right.
                            for (int k = 0; k < poly.Length; k++)
                            {
                                int a = poly[k], b = poly[(k + 1) % poly.Length];
                                if (a < 4 || b < 4) continue;
                                Vector3 p = corner[a], q = corner[b];
                                Vector3 d = q - p;
                                var outward = new Vector3(d.z, 0f, -d.x);
                                Vector3 up = Vector3.up * height;
                                sides.Triangle(p, q, q + up, outward);
                                sides.Triangle(p, q + up, p + up, outward);
                            }
                        }
                        FlushRun(x1);
                    }
                }
                AddChunk(root, $"Walls_{cx}_{cz}_Top", tops, top, meshes);
                AddChunk(root, $"Walls_{cx}_{cz}_Side", sides, side, meshes);
            }
            return root;
        }

        static void AddChunk(Transform root, string name, MeshBuilder builder, Material mat, List<Mesh> meshes)
        {
            if (builder.Vertices.Count == 0) return;
            Mesh mesh = builder.ToMesh(name);
            meshes.Add(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.isStatic = true;
        }

        // ---------- Strips, brush, camps ----------

        static void BuildStrips(LayoutSpec spec, Transform parent)
        {
            if (spec.Strips.Count == 0) return;
            var root = new GameObject("Strips").transform;
            root.SetParent(parent, false);
            foreach (Strip s in spec.Strips)
            {
                Material mat = Mat($"Strip_{spec.Id}_{s.Name}", s.Color);
                for (int i = 0; i < s.Points.Length - 1; i++)
                {
                    Vector3 a = s.Points[i], b = s.Points[i + 1];
                    GameObject strip = Primitive(PrimitiveType.Cube, $"{s.Name}_{i}", root, (a + b) * 0.5f + Vector3.up * 0.001f,
                        new Vector3(s.Width, 0.004f, Vector3.Distance(a, b)), mat);
                    strip.transform.rotation = Quaternion.LookRotation(b - a);
                    strip.isStatic = true;
                }
                for (int i = 0; i < s.Points.Length; i++)
                    Visual(PrimitiveType.Cylinder, root, s.Points[i] + Vector3.up * 0.001f,
                        new Vector3(s.Width, 0.002f, s.Width), mat).name = $"{s.Name}_joint_{i}";
            }
        }

        // Tall grass: a patch of thin blades in one mesh. Not part of the NavMesh: units walk through it.
        static Transform BuildBrush(LayoutSpec spec, List<Mesh> meshes)
        {
            if (spec.Brush.Count == 0) return null;
            var root = new GameObject("Brush").transform;
            // Steam glows a little, or it would look like rubble in the dim halls.
            Material light = spec.Props == PropTheme.Machine
                ? EmissiveMat($"Brush_{spec.Id}", spec.BrushColor, 0.3f)
                : Mat($"Brush_{spec.Id}", spec.BrushColor);
            // Skyreach: low banks of cloud instead of grass; Clockwork: steam.
            bool puffs = spec.Sky != null || spec.Props == PropTheme.Machine;
            Material floor = Mat($"BrushFloor_{spec.Id}", spec.BrushColor * (puffs ? 0.85f : 0.55f));
            var rng = new System.Random(spec.Id.Aggregate(31, (h, c) => unchecked(h * 17 + c)) & 0x7fffffff);
            float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int n = 0; n < spec.Brush.Count; n++)
            {
                BrushSpot spot = spec.Brush[n];
                var builder = new MeshBuilder();
                int blades = Mathf.RoundToInt(Mathf.PI * spot.Radius * spot.Radius * 4f);
                if (puffs)
                {
                    for (int i = 0; i < blades / 3; i++)
                    {
                        float r = spot.Radius * Mathf.Sqrt((float)rng.NextDouble()) * 0.85f, a = Range(0f, Mathf.PI * 2f);
                        Blob(builder, new Vector3(Mathf.Cos(a) * r, Range(0.15f, 0.7f), Mathf.Sin(a) * r),
                            new Vector3(Range(0.4f, 0.7f), Range(0.25f, 0.4f), Range(0.4f, 0.7f)) * (spec.Sky != null ? 1f : 1.35f), a, spec.Sky != null ? 0.12f : 0.05f, rng);
                    }
                    blades = 0;
                }
                for (int i = 0; i < blades; i++)
                {
                    float r = spot.Radius * Mathf.Sqrt((float)rng.NextDouble()) * 0.95f;
                    float angle = Range(0f, Mathf.PI * 2f);
                    var at = new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
                    float h = Range(1f, 1.6f), w = Range(0.35f, 0.6f);
                    float yaw = Range(0f, Mathf.PI);
                    var across = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)) * w * 0.5f;
                    var lean = new Vector3(Range(-0.2f, 0.2f), 0f, Range(-0.2f, 0.2f));
                    Vector3 tip = at + lean + Vector3.up * h;
                    var normal = Vector3.Cross(across, Vector3.up);
                    builder.Triangle(at - across, at + across, tip, normal);
                    builder.Triangle(at - across, at + across, tip, -normal);
                }
                Mesh mesh = builder.ToMesh($"Brush_{spec.Id}_{n}");
                meshes.Add(mesh);
                var go = new GameObject($"Brush_{n}");
                go.transform.SetParent(root, false);
                go.transform.position = spot.Center;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = light;
                go.isStatic = true;
                // Darker ground under the grass, so the patch reads from above.
                Visual(PrimitiveType.Cylinder, go.transform, Vector3.up * 0.007f, new Vector3(spot.Radius * 2f, 0.005f, spot.Radius * 2f), floor)
                    .name = "Floor";
            }
            return root;
        }

        // A camp monster: 300 health, 15 damage, and 35 gold and 60 XP to the hero that lands the last hit.
        static void CreateCampMonster(Mats m)
        {
            Material hide = Mat("Neutral_CampMonster", new Color(0.45f, 0.38f, 0.3f));
            const float radius = 0.6f, height = 1.3f;
            GameObject go = UnitRoot("Neutral_CampMonster", radius, height);
            Visual(PrimitiveType.Capsule, go.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(1.2f, height * 0.5f, 1.4f), hide);
            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, height * 0.8f, 0.55f), new Vector3(0.5f, 0.3f, 0.4f), hide);
            Unit unit = ConfigureUnit(go, Team.Neutral, UnitKind.Monster, health: 300f, radius: radius, barHeight: height + 0.5f);
            unit.sightRadius = 6f;
            unit.goldBounty = 35;
            unit.xpBounty = 60f;
            ConfigureAttacker(go, damage: 15f, range: 0.7f, aps: 1f, projectileSpeed: 0f, size: 0f,
                origin: Vector3.zero, mat: null, swing: m.MeleeSlash);
            ConfigureAgent(go, radius, height, speed: 3.6f);
            var ai = go.AddComponent<NeutralAI>();
            ai.leashRange = 10f;
            go.AddComponent<CampMonster>();
            MakeNetworked(go, moving: true);
            SavePrefab(go, "Neutral_CampMonster");
        }

        static readonly Color CampGround = new(0.33f, 0.29f, 0.22f);

        static void CreateCamps(LayoutSpec spec, Transform map)
        {
            if (spec.Camps.Count == 0) return;
            Material ground = Mat("Camp_Ground", CampGround);
            var monster = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/Neutral_CampMonster.prefab");
            var root = new GameObject("JungleCamps").transform;
            for (int i = 0; i < spec.Camps.Count; i++)
            {
                var camp = new GameObject($"Camp_{i}").AddComponent<JungleCamp>();
                camp.transform.SetParent(root, false);
                camp.transform.position = spec.Camps[i];
                camp.monsters = new[] { monster, monster };
                camp.offsets = new[] { new Vector3(-1.3f, 0f, 0.4f), new Vector3(1.3f, 0f, -0.4f) };
                camp.firstSpawn = ObjectiveTime(60f, first: true);
                camp.respawn = ObjectiveTime(90f, first: false);
                Visual(PrimitiveType.Cylinder, map, spec.Camps[i] + Vector3.up * 0.003f, new Vector3(7f, 0.003f, 7f), ground).name = $"CampGround_{i}";
            }
        }

        // ---------- Lighting ----------

        static void BuildLighting(LayoutSpec spec, Camera camera)
        {
            MapLighting l = spec.Light;
            var sun = Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(l.SunAngles);
                sun.color = l.Sun;
                sun.intensity = l.SunIntensity;
                sun.shadows = LightShadows.Soft;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = l.Sky;
            RenderSettings.ambientEquatorColor = l.Equator;
            RenderSettings.ambientGroundColor = l.GroundLight;

            if (l.Lamps.Count > 0)
            {
                var lamps = new GameObject("Lamps").transform;
                for (int i = 0; i < l.Lamps.Count; i++)
                {
                    Lamp lamp = l.Lamps[i];
                    var light = new GameObject($"Lamp_{i}").AddComponent<Light>();
                    light.transform.SetParent(lamps, false);
                    light.transform.position = lamp.Position + Vector3.up * 3f;
                    light.type = LightType.Point;
                    light.color = lamp.Color;
                    light.range = lamp.Range;
                    light.intensity = lamp.Intensity;
                    light.shadows = LightShadows.None;
                }
            }

            string path = $"{ScenesDir}/{spec.SceneName}_Volume.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            T Add<T>() where T : VolumeComponent
            {
                T component = profile.Add<T>(true);
                component.name = typeof(T).Name;
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
                return component;
            }
            Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var color = Add<ColorAdjustments>();
            color.postExposure.Override(l.Exposure);
            color.contrast.Override(l.Contrast);
            color.saturation.Override(l.Saturation);
            color.colorFilter.Override(l.Filter);
            var bloom = Add<Bloom>();
            bloom.threshold.Override(1f);
            bloom.intensity.Override(l.Bloom);
            Add<Vignette>().intensity.Override(l.Vignette);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var volume = new GameObject("PostProcessing").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }

        // ---------- Minimap picture ----------

        static Texture2D BuildMinimap(LayoutSpec spec, bool[] solid)
        {
            int size = Mathf.RoundToInt(MapHalfSize * 2f * MinimapPixelsPerMetre);
            var pixels = new Color32[size * size];
            // Walls in a colour of their own (darker than anything walkable).
            Color wall = spec.Cave ? new Color(0.1f, 0.09f, 0.1f) : new Color(0.17f, 0.17f, 0.16f);
            Color brush = spec.BrushColor;
            for (int z = 0; z < size; z++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector3(-MapHalfSize + (x + 0.5f) / MinimapPixelsPerMetre, 0f, -MapHalfSize + (z + 0.5f) / MinimapPixelsPerMetre);
                Color c = spec.Ground;
                if (InFloor(spec, p, out Color floor)) c = floor;
                foreach (Decor d in spec.Decor)
                    if (Vector3.Distance(Flat(p), Flat(d.Center)) <= d.Radius) c = d.Color;
                if (LagoonColor(spec, p, out Color lagoon)) c = lagoon;
                if (SkyColor(spec, p, out Color sky)) c = sky;
                foreach (Strip s in spec.Strips)
                    if (DistanceToPolyline(s.Points, p) <= s.Width * 0.5f) c = s.Color;
                if (spec.Camps.Any(cp => Vector3.Distance(Flat(p), Flat(cp)) <= 3.5f)) c = CampGround;
                if (DistanceToLanes(spec, p) <= LaneHalfWidth) c = spec.Lane;
                if (Vector3.Distance(Flat(p), Flat(spec.BlueCore)) <= BaseRadius) c = Color.Lerp(c, new Color(0.25f, 0.45f, 0.85f), 0.45f);
                if (Vector3.Distance(Flat(p), Flat(spec.RedCore)) <= BaseRadius) c = Color.Lerp(c, new Color(0.85f, 0.3f, 0.25f), 0.45f);
                if (spec.Brush.Any(b => Vector3.Distance(Flat(p), Flat(b.Center)) <= b.Radius)) c = brush;
                if (CurrentColor(spec, p, out Color wind)) c = wind;
                int sx = Mathf.Clamp(Mathf.FloorToInt((p.x + MapHalfSize) / SolidCell), 0, SolidSize - 1);
                int sz = Mathf.Clamp(Mathf.FloorToInt((p.z + MapHalfSize) / SolidCell), 0, SolidSize - 1);
                if (solid[sz * SolidSize + sx]) c = wall;
                c.a = 1f;
                pixels[z * size + x] = c;
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            string path = $"{ScenesDir}/{spec.SceneName}_Minimap.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------- All of it ----------

        // Builds the terrain under `map` (walls are baked into the NavMesh) and returns what fog of war should dim.
        static Transform[] BuildTerrain(LayoutSpec spec, Transform map, Camera camera)
        {
            bool[] solid = BuildSolidGrid(spec);
            BuildStrips(spec, map);

            // Meshes live in one asset per map, so the scene stays small.
            string meshPath = $"{ScenesDir}/{spec.SceneName}_Terrain.asset";
            AssetDatabase.DeleteAsset(meshPath);
            var meshes = new List<Mesh>();
            Transform walls = BuildWalls(spec, solid, map, Mat($"WallTop_{spec.Id}", spec.WallTop), Mat($"WallSide_{spec.Id}", spec.WallSide), meshes);
            if (spec.Lagoon != null)
            {
                BuildLagoonGrids(spec.Lagoon);
                BuildLagoon(spec, map, meshes);
            }
            if (spec.Sky != null)
            {
                BuildSkyGrid(spec);
                BuildSky(spec, map, meshes);
            }
            Transform brush = BuildBrush(spec, meshes);
            Transform props = BuildProps(spec, solid, meshes); // before the lighting: braziers move their lamps
            if (meshes.Count > 0)
            {
                AssetDatabase.CreateAsset(meshes[0], meshPath);
                for (int i = 1; i < meshes.Count; i++) AssetDatabase.AddObjectToAsset(meshes[i], meshPath);
            }

            var terrain = new GameObject("Terrain").AddComponent<MapTerrain>();
            const int sightSize = (int)(MapHalfSize * 2f);
            terrain.worldMin = new Vector2(-MapHalfSize, -MapHalfSize);
            terrain.cellSize = 1f;
            terrain.width = sightSize;
            terrain.height = sightSize;
            terrain.sightBlocked = SightGrid(WithCrackedWalls(spec, solid), sightSize);
            terrain.brush = spec.Brush.Select(b => new MapTerrain.BrushPatch { center = b.Center, radius = b.Radius }).ToArray();
            terrain.minimap = BuildMinimap(spec, solid);

            CreateCamps(spec, map);
            BuildLighting(spec, camera);
            return new[] { walls, brush, props }.Where(t => t != null).ToArray();
        }
    }
}
