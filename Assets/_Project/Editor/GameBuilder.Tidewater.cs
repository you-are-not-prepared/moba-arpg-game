using System;
using System.Collections.Generic;
using System.Linq;
using Moba.Objectives;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Moba.EditorTools
{
    // Tidewater (game#83; proposal in moba-arpg-ideas maps-and-layouts/tidewater-and-breach): two shore lanes round a
    // lagoon, bases in the south and north. Deep water blocks walking but not sight, spells or attacks. Bridges lead
    // from each base to the Guardian's islet and from each lane to its Shrine islet. At low tide (every 2:00 for 40s,
    // first at 1:00) four sandbars rise across the lagoon's corners and two run from the shrine islets to the centre;
    // Essence Shards wash up on two of them (Scripts/Objectives/Tide.cs).
    //
    // The lagoon is cut out of the ground mesh, so no NavMesh is baked over the water; the water you see lies just
    // below the ground. Sandbars are baked as their own NavMesh area with a walkable surface hidden under the water,
    // and carving obstacles close them while the tide is in.
    public static partial class GameBuilder
    {
        const float TideFirstLow = 60f, TidePeriod = 120f, TideLowSeconds = 40f, TideReturnSeconds = 3f, TideWarnSeconds = 10f;

        // Heights of the lagoon's layers (the ground is at 0): the sandbars' walkable surface lies under the water, and
        // their sand rises above it at low tide.
        const float WaterY = -0.02f, DeepY = -0.019f, ShallowsY = -0.015f, BarNavY = -0.03f, SandUpY = -0.008f;

        class Lagoon
        {
            public Vector3 Center;
            public Vector2 Radii, DeepRadii;
            public float Beach = 4f;
            public List<(Vector3 Center, float Radius)> Islets = new();
            public List<Vector3[]> Bridges = new();
            public float BridgeWidth = 6f;
            public List<Vector3[]> Bars = new();
            public float BarWidth = 6.5f;
            public Color Water, Deep, Shallows, Sand, Wood, WoodDark;

            // Built from the shapes above (solid-grid cells): the water, sandbars included, and the sandbars.
            public bool[] Wet, Bar;

            public bool InEllipse(Vector3 p, float grow)
            {
                float x = (p.x - Center.x) / (Radii.x + grow), z = (p.z - Center.z) / (Radii.y + grow);
                return x * x + z * z <= 1f;
            }

            public bool InDeep(Vector3 p)
            {
                float x = (p.x - Center.x) / DeepRadii.x, z = (p.z - Center.z) / DeepRadii.y;
                return x * x + z * z <= 1f;
            }

            // Islets reach a metre past their grass (the sand round them).
            public bool OnIslet(Vector3 p, float grow = 1f) => Islets.Any(i => Vector3.Distance(Flat(p), Flat(i.Center)) <= i.Radius + grow);
            public bool OnBridge(Vector3 p) => Bridges.Any(b => DistanceToPolyline(b, p) <= BridgeWidth * 0.5f);
            public bool IsWater(Vector3 p) => InEllipse(p, 0f) && !OnIslet(p) && !OnBridge(p);
            public bool IsWet(int x, int z) => x >= 0 && z >= 0 && x < SolidSize && z < SolidSize && Wet[z * SolidSize + x];
            public bool IsBar(int x, int z) => x >= 0 && z >= 0 && x < SolidSize && z < SolidSize && Bar[z * SolidSize + x];
        }

        static LayoutSpec TidewaterLayout()
        {
            var sand = new Color(0.87f, 0.8f, 0.62f);
            var wood = new Color(0.55f, 0.41f, 0.26f);
            var lagoon = new Lagoon
            {
                Center = P(0, 0), Radii = new Vector2(38f, 31f), DeepRadii = new Vector2(26f, 20f),
                Islets = { (P(0, 0), 10f), (P(-23, 6), 6.5f), (P(23, -6), 6.5f) },
                // One from each base to the Guardian's islet, one from each lane to its Shrine islet.
                Bridges = { Line(P(0, -44), P(0, -9)), Line(P(0, 44), P(0, 9)), Line(P(-44, 6), P(-23, 6)), Line(P(44, -6), P(23, -6)) },
                // From each shrine islet to the centre, and one across each corner of the lagoon, shore to bridge.
                Bars = { Line(P(-23, 6), P(0, 0)), Line(P(23, -6), P(0, 0)) },
                Water = new Color(0.12f, 0.53f, 0.63f), Deep = new Color(0.07f, 0.37f, 0.52f), Shallows = new Color(0.36f, 0.72f, 0.74f),
                Sand = sand, Wood = wood, WoodDark = wood * 0.65f,
            };
            lagoon.Bars.AddRange(FourWays(Line(P(-37, -15), P(-20, -22), P(0, -23)), MirrorX, MirrorZ));

            var spec = new LayoutSpec
            {
                Id = "tidewater", Name = "Tidewater", Props = PropTheme.Tropical,
                Description = "Two shore lanes round a lagoon. Deep water blocks walking but not sight or spells; bridges lead " +
                              "to the Guardian's islet and the two Shrines. At low tide, every 2:00 for 40s, sandbars rise " +
                              "across the lagoon and Essence Shards wash up on them.",
                BlueCore = P(0, -56), RedCore = P(0, 56),
                Lanes =
                {
                    Lane("West", P(0, -56), P(-34, -52), P(-54, -30), P(-56, 0), P(-54, 30), P(-34, 52), P(0, 56)),
                    Lane("East", P(0, -56), P(34, -52), P(54, -30), P(56, 0), P(54, 30), P(34, 52), P(0, 56)),
                },
                Ground = new Color(0.25f, 0.42f, 0.23f), Lane = new Color(0.8f, 0.7f, 0.5f),
                WallTop = new Color(0.56f, 0.53f, 0.47f), WallSide = new Color(0.43f, 0.4f, 0.36f),
                BrushColor = new Color(0.2f, 0.5f, 0.2f),
                // Designed for Blue's west quarter, then mirrored west-east and Blue-Red.
                Walls = Walls4(MirrorX, MirrorZ, Line(P(-46, -36), P(-38, -42)), Line(P(-17, -38), P(-10, -40))),
                Brush = Brush4(MirrorX, MirrorZ, (-46, -14, 3.2f), (-6.5f, -36.5f, 2.6f), (-30, -30, 2.6f)),
                Camps = Points4(MirrorX, MirrorZ, P(-24, -42)),
                Light = new MapLighting
                {
                    // A high noon sun (short shadows), a light blue sky, and bloom for the sparkle on the water.
                    Sun = new Color(1f, 0.96f, 0.88f), SunIntensity = 1.45f, SunAngles = new Vector3(68f, -25f, 0f),
                    Sky = new Color(0.62f, 0.75f, 0.9f), Equator = new Color(0.55f, 0.6f, 0.58f), GroundLight = new Color(0.4f, 0.36f, 0.28f),
                    Contrast = 8f, Saturation = 14f, Bloom = 0.7f, Vignette = 0.15f,
                },
                Objectives =
                {
                    new ObjectiveSpot { Kind = "guardian", Position = P(0, 0) },
                    new ObjectiveSpot { Kind = "shrine", Position = P(-23, 6) },
                    new ObjectiveSpot { Kind = "shrine", Position = P(23, -6) },
                    // On two of the corner sandbars, so they come with the tide (see CreateObjectiveSpawner).
                    new ObjectiveSpot { Kind = "shard", Position = P(-20, -22) },
                    new ObjectiveSpot { Kind = "shard", Position = P(20, 22) },
                },
                Lagoon = lagoon,
            };
            // The bridges are strips too: walls keep off them, and the base rims open toward the mid bridges.
            for (int i = 0; i < lagoon.Bridges.Count; i++)
                spec.Strips.Add(new Strip { Name = $"Bridge{i}", Points = lagoon.Bridges[i], Width = lagoon.BridgeWidth, Color = wood });
            return spec;
        }

        // ---------- The lagoon's grids ----------

        static void BuildLagoonGrids(Lagoon l)
        {
            l.Wet = new bool[SolidSize * SolidSize];
            l.Bar = new bool[SolidSize * SolidSize];
            float half = l.BarWidth * 0.5f;
            for (int z = 0; z < SolidSize; z++)
            for (int x = 0; x < SolidSize; x++)
            {
                Vector3 p = SolidCenter(x, z);
                if (!l.IsWater(p)) continue;
                int i = z * SolidSize + x;
                l.Wet[i] = true;
                l.Bar[i] = l.Bars.Any(b => DistanceToPolyline(b, p) <= half);
            }
        }

        // The part of a sandbar that lies over water: from the first to the last place along it where any of its width
        // is water. Ends inside the bar go a metre further, so the boxes of neighbouring pieces overlap at the bends.
        static List<(Vector3 A, Vector3 B)> SandbarPieces(Lagoon l, Vector3[] bar)
        {
            float half = l.BarWidth * 0.5f, total = 0f;
            for (int i = 0; i < bar.Length - 1; i++) total += Vector3.Distance(bar[i], bar[i + 1]);
            float first = -1f, last = -1f;
            for (float d = 0f; d <= total; d += 0.1f)
            {
                Vector3 c = PointAtDistance(bar, d, out int seg);
                Vector3 dir = Flat(bar[Mathf.Min(seg + 1, bar.Length - 1)] - bar[seg]).normalized;
                var side = new Vector3(-dir.z, 0f, dir.x);
                bool wet = false;
                for (float o = -half; o <= half && !wet; o += 0.25f) wet = l.IsWater(c + side * o);
                if (!wet) continue;
                if (first < 0f) first = d;
                last = d;
            }
            var pieces = new List<(Vector3, Vector3)>();
            if (first < 0f) return pieces;
            first = Mathf.Max(0f, first - 0.5f);
            last = Mathf.Min(total, last + 0.5f);
            float start = 0f;
            for (int i = 0; i < bar.Length - 1; i++)
            {
                float length = Vector3.Distance(bar[i], bar[i + 1]);
                float a = Mathf.Max(first, start), b = Mathf.Min(last, start + length);
                if (b > a)
                {
                    Vector3 dir = (bar[i + 1] - bar[i]).normalized;
                    Vector3 pa = bar[i] + dir * (a - start), pb = bar[i] + dir * (b - start);
                    if (a > first + 0.01f) pa -= dir;
                    if (b < last - 0.01f) pb += dir;
                    pieces.Add((pa, pb));
                }
                start += length;
            }
            return pieces;
        }

        // ---------- Meshes from a grid (marching squares, flat at height y) ----------

        // `inside` is asked for cells -1..SolidSize, so a field that is true off the map covers the map to its edge.
        static void FieldMesh(MeshBuilder b, Func<int, int, bool> inside, float y)
        {
            var corner = new Vector3[8];
            Vector3 up = Vector3.up * y;
            for (int z = -1; z < SolidSize; z++)
            {
                int run = -1;
                void Flush(int end)
                {
                    if (run < 0) return;
                    Vector3 a = SolidCenter(run, z), c = SolidCenter(end, z + 1);
                    b.Polygon(new[] { a + up, new Vector3(c.x, y, a.z), c + up, new Vector3(a.x, y, c.z) }, Vector3.up);
                    run = -1;
                }
                for (int x = -1; x < SolidSize; x++)
                {
                    int index = (inside(x, z) ? 1 : 0) | (inside(x + 1, z) ? 2 : 0) | (inside(x + 1, z + 1) ? 4 : 0) | (inside(x, z + 1) ? 8 : 0);
                    if (index == 15)
                    {
                        if (run < 0) run = x;
                        continue;
                    }
                    Flush(x);
                    if (index == 0) continue;
                    corner[0] = SolidCenter(x, z);
                    corner[1] = SolidCenter(x + 1, z);
                    corner[2] = SolidCenter(x + 1, z + 1);
                    corner[3] = SolidCenter(x, z + 1);
                    corner[4] = (corner[0] + corner[1]) * 0.5f;
                    corner[5] = (corner[1] + corner[2]) * 0.5f;
                    corner[6] = (corner[2] + corner[3]) * 0.5f;
                    corner[7] = (corner[3] + corner[0]) * 0.5f;
                    b.Polygon(MarchingCases[index].Select(k => corner[k] + up).ToArray(), Vector3.up);
                }
                Flush(SolidSize);
            }
        }

        // A smooth flat ellipse (the deep water).
        static void EllipseMesh(MeshBuilder b, Vector3 center, Vector2 radii, float y, int segments = 96)
        {
            Vector3 c = center + Vector3.up * y;
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                b.Triangle(c, c + new Vector3(Mathf.Cos(a0) * radii.x, 0f, Mathf.Sin(a0) * radii.y),
                    c + new Vector3(Mathf.Cos(a1) * radii.x, 0f, Mathf.Sin(a1) * radii.y), Vector3.up);
            }
        }

        static GameObject MeshObject(string name, Transform parent, MeshBuilder b, Material mat, List<Mesh> meshes)
        {
            Mesh mesh = b.ToMesh(name);
            meshes.Add(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        // ---------- Building it ----------

        // The ground with the lagoon cut out (under Map, so it's what the NavMesh is baked from), the water, the
        // sandbars and their tide, the beach and the bridges. Runs inside BuildTerrain, so the meshes are saved with
        // the terrain's.
        static void BuildLagoon(LayoutSpec spec, Transform map, List<Mesh> meshes)
        {
            Lagoon l = spec.Lagoon;
            if (l == null) return;
            EnsureSandbarArea();

            // The ground: everywhere but the water (the sandbars have their own surface, below).
            var ground = new MeshBuilder();
            FieldMesh(ground, (x, z) => !l.IsWet(x, z), 0f);
            MeshObject("Ground", map, ground, Mat($"Ground_{spec.Id}", spec.Ground), meshes).isStatic = true;
            // Clicks on the map (HeroController raycasts colliders): a flat box outside Map, so it isn't baked.
            var click = new GameObject("GroundClick").AddComponent<BoxCollider>();
            click.center = new Vector3(0f, -0.05f, 0f);
            click.size = new Vector3(MapHalfSize * 2f, 0.1f, MapHalfSize * 2f);

            // The sandbars' walkable surface, under the water, baked as the Sandbar area.
            var barNav = new MeshBuilder();
            FieldMesh(barNav, l.IsBar, BarNavY);
            Material sandMat = Mat($"Sand_{spec.Id}", l.Sand);
            MeshObject("SandbarFloor", map, barNav, sandMat, meshes);

            var pieces = l.Bars.SelectMany(b => SandbarPieces(l, b)).ToList();
            var volumes = new GameObject("SandbarArea").transform;
            volumes.SetParent(map, false);
            float boxWidth = l.BarWidth + 1f;
            foreach ((Vector3 a, Vector3 b) in pieces)
            {
                var v = new GameObject("Sandbar").AddComponent<NavMeshModifierVolume>();
                v.transform.SetParent(volumes, false);
                v.transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.LookRotation(Flat(b - a)));
                v.center = Vector3.zero;
                v.size = new Vector3(boxWidth, 4f, Vector3.Distance(a, b));
                v.area = Tide.SandbarArea;
            }

            // The water (a cell wider than the hole, so the ground's edge always lies over it), the deep middle, the beach.
            var root = new GameObject("Lagoon").transform;
            Material water = Mat($"Water_{spec.Id}", l.Water);
            water.SetFloat("_Smoothness", 0.9f);
            Material deep = Mat($"WaterDeep_{spec.Id}", l.Deep);
            deep.SetFloat("_Smoothness", 0.9f);
            var waterMesh = new MeshBuilder();
            FieldMesh(waterMesh, (x, z) => l.IsWet(x, z) || l.IsWet(x - 1, z) || l.IsWet(x + 1, z) || l.IsWet(x, z - 1) || l.IsWet(x, z + 1), WaterY);
            MeshObject("Water", root, waterMesh, water, meshes);
            var deepMesh = new MeshBuilder();
            EllipseMesh(deepMesh, l.Center, l.DeepRadii, DeepY);
            MeshObject("Deep", root, deepMesh, deep, meshes);
            var beach = new MeshBuilder();
            FieldMesh(beach, (x, z) => x >= 0 && z >= 0 && x < SolidSize && z < SolidSize && OnBeach(l, x, z), 0.002f);
            MeshObject("Beach", root, beach, sandMat, meshes);

            // Bridges: driftwood planks a little wider than the bridge, cross boards, and posts where they cross water.
            Material plank = Mat($"Bridge_{spec.Id}", l.Wood);
            Material dark = Mat($"BridgeDark_{spec.Id}", l.WoodDark);
            foreach (Vector3[] bridge in l.Bridges)
                for (int i = 0; i < bridge.Length - 1; i++)
                {
                    Vector3 a = bridge[i], b = bridge[i + 1];
                    float length = Vector3.Distance(a, b);
                    Quaternion rot = Quaternion.LookRotation(Flat(b - a));
                    var deck = new GameObject("Bridge").transform;
                    deck.SetParent(root, false);
                    deck.SetPositionAndRotation((a + b) * 0.5f, rot);
                    Visual(PrimitiveType.Cube, deck, new Vector3(0f, 0.03f, 0f), new Vector3(l.BridgeWidth + 0.6f, 0.04f, length), plank);
                    for (float d = -length * 0.5f + 0.6f; d < length * 0.5f; d += 1.2f)
                        Visual(PrimitiveType.Cube, deck, new Vector3(0f, 0.052f, d), new Vector3(l.BridgeWidth + 0.6f, 0.006f, 0.12f), dark);
                    for (float d = -length * 0.5f; d <= length * 0.5f + 0.01f; d += 3.5f)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 local = new(s * (l.BridgeWidth * 0.5f + 0.25f), 0f, d);
                        if (!l.InEllipse(deck.TransformPoint(local), 0.5f)) continue;
                        Visual(PrimitiveType.Cylinder, deck, local + Vector3.up * 0.35f, new Vector3(0.24f, 0.35f, 0.24f), dark);
                    }
                }

            // The tide: the sand that rises, the shallows that hint at it, the obstacles that close it at high tide.
            var tide = new GameObject("Tide").AddComponent<Tide>();
            tide.firstLow = TideFirstLow;
            tide.period = TidePeriod;
            tide.lowSeconds = TideLowSeconds;
            tide.returnSeconds = TideReturnSeconds;
            tide.warnSeconds = TideWarnSeconds;
            tide.segments = pieces.Select(p => new Tide.Segment { a = p.A, b = p.B, halfWidth = l.BarWidth * 0.5f }).ToArray();
            tide.worldMin = new Vector2(-MapHalfSize, -MapHalfSize);
            tide.cellSize = SolidCell;
            tide.size = SolidSize;
            tide.wetBits = Bits(l.Wet);
            tide.barBits = Bits(l.Bar);

            var barLook = new MeshBuilder();
            FieldMesh(barLook, l.IsBar, 0f);
            GameObject sandbars = MeshObject("Sandbars", tide.transform, barLook, Mat($"SandbarSand_{spec.Id}", l.Sand * 0.97f), meshes);
            sandbars.transform.localPosition = new Vector3(0f, BarNavY, 0f);
            tide.sand = new[] { sandbars.transform };
            tide.sandDownY = BarNavY;
            tide.sandUpY = SandUpY;
            GameObject shallows = Object.Instantiate(sandbars, tide.transform);
            shallows.name = "Shallows";
            shallows.transform.localPosition = new Vector3(0f, ShallowsY, 0f);
            shallows.GetComponent<MeshRenderer>().sharedMaterial = Mat($"Shallows_{spec.Id}", l.Shallows);
            tide.shallows = new[] { shallows };

            var obstacles = new List<NavMeshObstacle>();
            foreach ((Vector3 a, Vector3 b) in pieces)
            {
                var go = new GameObject("SandbarClosed");
                go.transform.SetParent(tide.transform, false);
                go.transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.LookRotation(Flat(b - a)));
                var o = go.AddComponent<NavMeshObstacle>();
                o.shape = NavMeshObstacleShape.Box;
                o.center = new Vector3(0f, 1f, 0f);
                o.size = new Vector3(boxWidth, 2f, Vector3.Distance(a, b));
                o.carving = true;
                o.carveOnlyStationary = false;
                obstacles.Add(o);
            }
            tide.obstacles = obstacles.ToArray();
        }

        // Sand: the beach round the lagoon and the rim of each islet (not under the bridges' planks).
        static bool OnBeach(Lagoon l, int x, int z)
        {
            if (l.IsWet(x, z)) return false;
            Vector3 p = SolidCenter(x, z);
            if (l.OnBridge(p)) return false;
            if (l.InEllipse(p, l.Beach) && !l.InEllipse(p, 0f)) return true;
            return l.Islets.Any(i =>
            {
                float d = Vector3.Distance(Flat(p), Flat(i.Center));
                return d >= i.Radius - 0.5f && d <= i.Radius + 1.5f;
            });
        }

        static byte[] Bits(bool[] cells)
        {
            var bits = new byte[(cells.Length + 7) / 8];
            for (int i = 0; i < cells.Length; i++)
                if (cells[i]) bits[i >> 3] |= (byte)(1 << (i & 7));
            return bits;
        }

        // Names the NavMesh area the sandbars are baked as (areas are project-wide; the index is what counts).
        static void EnsureSandbarArea()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset");
            if (assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            SerializedProperty name = so.FindProperty("areas").GetArrayElementAtIndex(Tide.SandbarArea).FindPropertyRelative("name");
            if (name.stringValue == "Sandbar") return;
            name.stringValue = "Sandbar";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // The minimap picture's lagoon: water (darker in the middle), pale shallows where the sandbars rise, sand.
        static bool LagoonColor(LayoutSpec spec, Vector3 p, out Color color)
        {
            color = default;
            Lagoon l = spec.Lagoon;
            if (l == null) return false;
            int x = Mathf.Clamp(Mathf.FloorToInt((p.x + MapHalfSize) / SolidCell), 0, SolidSize - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt((p.z + MapHalfSize) / SolidCell), 0, SolidSize - 1);
            if (l.IsBar(x, z)) color = Color.Lerp(l.Water, l.Shallows, 0.45f);
            else if (l.IsWet(x, z)) color = l.InDeep(p) ? l.Deep : l.Water;
            else if (OnBeach(l, x, z)) color = l.Sand;
            else return false;
            return true;
        }
    }
}
