using System.Collections.Generic;
using System.Linq;
using Moba.Objectives;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace Moba.EditorTools
{
    // Skyreach (game#107; proposal in moba-arpg-ideas maps-and-layouts/three-more-maps): one lane of bridges and small
    // islands between two floating bases, two jungle islands per team joined to their base by a walkway, and the
    // Guardian's and the Reliquary's islands, joined to nothing. Open sky blocks walking but not sight, spells or
    // attacks; wind currents carry heroes between the islands (Scripts/Objectives/WindCurrents.cs).
    //
    // The islands are the only ground in the scene (a mesh, like Tidewater's shore), so no NavMesh is baked over the
    // sky and forced movement stops at an island's edge. Gaps off the walkways are at least 13.5m, more than any leap.
    public static partial class GameBuilder
    {
        class SkyIslands
        {
            public List<(Vector3 Center, float Radius)> Islands = new();
            public List<Vector3[]> Walkways = new();
            public float WalkwayWidth = 5f;
            public List<(Vector3 A, Vector3 B)> Currents = new();
            public Color Sky, Cloud, Stone, Rock, Wind;

            // Built from the shapes above and the lane (solid-grid cells): where there is ground.
            public bool[] Land;

            public bool IsLand(int x, int z) => x >= 0 && z >= 0 && x < SolidSize && z < SolidSize && Land[z * SolidSize + x];
            public bool OnLand(Vector3 p)
            {
                int i = SolidIndex(p);
                return i >= 0 && Land[i];
            }

            // Within `cells` of the edge of an island (the white stone rim).
            public bool NearEdge(int x, int z, int cells)
            {
                for (int dz = -cells; dz <= cells; dz++)
                for (int dx = -cells; dx <= cells; dx++)
                    if (!IsLand(x + dx, z + dz)) return true;
                return false;
            }
        }

        static LayoutSpec SkyreachLayout()
        {
            var stone = new Color(0.85f, 0.82f, 0.74f);
            var sky = new SkyIslands
            {
                Sky = new Color(0.44f, 0.63f, 0.82f), Cloud = new Color(0.93f, 0.95f, 0.98f), Stone = stone,
                Rock = new Color(0.5f, 0.47f, 0.44f), Wind = new Color(0.85f, 0.96f, 1f),
            };
            // Designed for Blue (west), then mirrored west-east. The lane's islands:
            foreach ((Vector3 c, float r) in new[] { (P(-56, 0), 16f), (P(-38, 5), 8f), (P(-20, -5), 8f), (P(-36, 36), 8.5f), (P(-36, -36), 8.5f) })
            {
                sky.Islands.Add((c, r));
                sky.Islands.Add((MirrorX(c), r));
            }
            sky.Islands.Add((P(0, 0), 11f));
            sky.Islands.Add((P(0, 40), 12f));
            sky.Islands.Add((P(0, -40), 12f));
            foreach (Vector3[] w in new[] { Line(P(-50, 12), P(-38.5f, 32)), Line(P(-50, -12), P(-38.5f, -32)) })
            {
                sky.Walkways.Add(w);
                sky.Walkways.Add(w.Select(MirrorX).ToArray());
            }
            sky.Currents.Add((P(0, 9), P(0, 30)));
            sky.Currents.Add((P(0, -9), P(0, -30)));
            foreach ((Vector3 a, Vector3 b) in new[]
                     {
                         (P(-37.5f, 11), P(-36.3f, 29.5f)), (P(-29.6f, 37), P(-10, 40)),
                         (P(-29.6f, -37), P(-10, -40)), (P(-22.5f, -10.5f), P(-33, -30.2f)),
                     })
            {
                sky.Currents.Add((a, b));
                sky.Currents.Add((MirrorX(a), MirrorX(b)));
            }

            var spec = new LayoutSpec
            {
                Id = "skyreach", Name = "Skyreach", Props = PropTheme.Sky,
                Description = "One lane across floating islands. The open sky blocks walking but not sight or spells; step into a " +
                              "wind current and it carries you to the next island, where the jungle, the Guardian and the " +
                              "Reliquary are. Landing rings glow before you arrive.",
                BlueCore = P(-56, 0), RedCore = P(56, 0),
                Lanes = { Lane("Bridge", P(-56, 0), P(-38, 5), P(-20, -5), P(0, 0), P(20, -5), P(38, 5), P(56, 0)) },
                Ground = new Color(0.42f, 0.58f, 0.33f), Lane = new Color(0.78f, 0.74f, 0.65f),
                WallTop = new Color(0.88f, 0.86f, 0.8f), WallSide = new Color(0.72f, 0.69f, 0.62f),
                BrushColor = sky.Cloud,
                // Cloud banks: at the back of both objective islands, and south of mid on either side of the current.
                Brush = new[] { (-7f, 46f, 2.6f), (7f, 46f, 2.6f), (-7f, -46f, 2.6f), (7f, -46f, 2.6f), (-6.3f, -6.3f, 2f), (6.3f, -6.3f, 2f) }
                    .Select(b => new BrushSpot { Center = P(b.Item1, b.Item2), Radius = b.Item3 }).ToList(),
                Camps = Points4(MirrorX, MirrorZ, P(-38, 38.5f)),
                Light = new MapLighting
                {
                    // A high bright sun and a pale blue sky all round.
                    Sun = new Color(1f, 0.97f, 0.9f), SunIntensity = 1.5f, SunAngles = new Vector3(62f, -30f, 0f),
                    Sky = new Color(0.66f, 0.78f, 0.95f), Equator = new Color(0.6f, 0.68f, 0.76f), GroundLight = new Color(0.5f, 0.56f, 0.62f),
                    Contrast = 6f, Saturation = 10f, Bloom = 0.6f, Vignette = 0.12f,
                },
                Objectives =
                {
                    new ObjectiveSpot { Kind = "guardian", Position = P(0, 40) },
                    new ObjectiveSpot { Kind = "reliquary", Position = P(0, -40) },
                },
                Sky = sky,
            };
            // The walkways are strips too: the base rims open toward them.
            for (int i = 0; i < sky.Walkways.Count; i++)
                spec.Strips.Add(new Strip { Name = $"Walkway{i}", Points = sky.Walkways[i], Width = sky.WalkwayWidth, Color = stone * 0.9f });
            return spec;
        }

        static void BuildSkyGrid(LayoutSpec spec)
        {
            SkyIslands s = spec.Sky;
            s.Land = new bool[SolidSize * SolidSize];
            for (int z = 0; z < SolidSize; z++)
            for (int x = 0; x < SolidSize; x++)
            {
                Vector3 p = SolidCenter(x, z);
                s.Land[z * SolidSize + x] = DistanceToLanes(spec, p) <= LaneHalfWidth
                    || s.Walkways.Any(w => DistanceToPolyline(w, p) <= s.WalkwayWidth * 0.5f)
                    || s.Islands.Any(i => Vector3.Distance(p, i.Center) <= i.Radius);
            }
        }

        // The side of a grid's shape, from y0 down to y1 (the islands' edge).
        static void FieldSides(MeshBuilder b, System.Func<int, int, bool> inside, float y0, float y1)
        {
            var corner = new Vector3[8];
            for (int z = -1; z < SolidSize; z++)
            for (int x = -1; x < SolidSize; x++)
            {
                int index = (inside(x, z) ? 1 : 0) | (inside(x + 1, z) ? 2 : 0) | (inside(x + 1, z + 1) ? 4 : 0) | (inside(x, z + 1) ? 8 : 0);
                if (index is 0 or 15) continue;
                corner[0] = SolidCenter(x, z);
                corner[1] = SolidCenter(x + 1, z);
                corner[2] = SolidCenter(x + 1, z + 1);
                corner[3] = SolidCenter(x, z + 1);
                corner[4] = (corner[0] + corner[1]) * 0.5f;
                corner[5] = (corner[1] + corner[2]) * 0.5f;
                corner[6] = (corner[2] + corner[3]) * 0.5f;
                corner[7] = (corner[3] + corner[0]) * 0.5f;
                int[] poly = MarchingCases[index];
                for (int k = 0; k < poly.Length; k++)
                {
                    int i = poly[k], j = poly[(k + 1) % poly.Length];
                    if (i < 4 || j < 4) continue;
                    Vector3 p = corner[i], q = corner[j], d = q - p;
                    var outward = new Vector3(d.z, 0f, -d.x);
                    Vector3 top = Vector3.up * y0, bottom = Vector3.up * y1;
                    b.Triangle(p + bottom, q + bottom, q + top, outward);
                    b.Triangle(p + bottom, q + top, p + top, outward);
                }
            }
        }

        // The islands (under Map, so they're what the NavMesh is baked from), the sky and clouds below them, and the
        // currents. Runs inside BuildTerrain, so the meshes are saved with the terrain's.
        static void BuildSky(LayoutSpec spec, Transform map, List<Mesh> meshes)
        {
            SkyIslands s = spec.Sky;
            if (s == null) return;
            EnsureNavMeshArea(WindCurrents.WindArea, "Wind");

            var ground = new MeshBuilder();
            FieldMesh(ground, s.IsLand, 0f);
            MeshObject("Ground", map, ground, Mat($"Ground_{spec.Id}", spec.Ground), meshes).isStatic = true;
            // Clicks on the map (HeroController raycasts colliders): a flat box outside Map, so it isn't baked.
            var click = new GameObject("GroundClick").AddComponent<BoxCollider>();
            click.center = new Vector3(0f, -0.05f, 0f);
            click.size = new Vector3(MapHalfSize * 2f, 0.1f, MapHalfSize * 2f);

            var root = new GameObject("Sky").transform;
            Material stoneMat = Mat($"Edge_{spec.Id}", s.Stone);
            Material rockMat = Mat($"Underside_{spec.Id}", s.Rock);

            // A white stone rim on top, a band of it down the side, and bare rock hanging below each island.
            var rim = new MeshBuilder();
            FieldMesh(rim, (x, z) => s.IsLand(x, z) && s.NearEdge(x, z, 2), 0.002f);
            MeshObject("Rim", root, rim, stoneMat, meshes);
            var sides = new MeshBuilder();
            FieldSides(sides, s.IsLand, 0f, -1.1f);
            MeshObject("Sides", root, sides, stoneMat, meshes);
            var under = new MeshBuilder();
            foreach ((Vector3 c, float r) in s.Islands)
            {
                const int segments = 20;
                float depth = r * 0.8f;
                Vector3 tip = c + Vector3.down * (1.1f + depth);
                for (int i = 0; i < segments; i++)
                {
                    float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                    Vector3 d0 = new(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                    Vector3 p0 = c + d0 * (r - 0.1f) + Vector3.down * 1.1f, p1 = c + d1 * (r - 0.1f) + Vector3.down * 1.1f;
                    Vector3 q0 = c + d0 * r * 0.55f + Vector3.down * (1.1f + depth * 0.6f), q1 = c + d1 * r * 0.55f + Vector3.down * (1.1f + depth * 0.6f);
                    under.Triangle(p0, p1, q1, d0 + d1);
                    under.Triangle(p0, q1, q0, d0 + d1);
                    under.Triangle(q0, q1, tip, d0 + d1);
                }
            }
            MeshObject("Underside", root, under, rockMat, meshes);

            // The sky: far below and well past the map's edge, with clouds drifting in between.
            Visual(PrimitiveType.Plane, root, new Vector3(0f, -34f, 0f), new Vector3(60f, 1f, 60f), Mat($"Sky_{spec.Id}", s.Sky)).name = "SkyFloor";
            var rng = new System.Random(107);
            float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var puffs = new MeshBuilder();
            for (int i = 0; i < 46; i++)
            {
                var at = new Vector3(Range(-100f, 100f), Range(-26f, -14f), Range(-100f, 100f));
                for (int k = 0, n = rng.Next(3, 6); k < n; k++)
                    Blob(puffs, at + new Vector3(Range(-5f, 5f), Range(-0.6f, 0.6f), Range(-3f, 3f)),
                        new Vector3(Range(3f, 6f), Range(0.8f, 1.5f), Range(2.5f, 4.5f)), Range(0f, Mathf.PI), 0.12f, rng);
            }
            GameObject clouds = MeshObject("Clouds", root, puffs, Mat($"Cloud_{spec.Id}", s.Cloud), meshes);
            clouds.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // The currents: a ring at each end, a thin arc, wisps that drift along it, and a NavMesh link for bots.
            var winds = new GameObject("WindCurrents").AddComponent<WindCurrents>();
            winds.clouds = clouds.transform;
            Material windMat = EmissiveMat($"Wind_{spec.Id}", s.Wind, 1.1f);
            winds.currents = s.Currents.Select(c =>
            {
                var current = new WindCurrents.Current { a = c.A, b = c.B };
                var go = new GameObject("Current").transform;
                go.SetParent(winds.transform, false);
                foreach (Vector3 end in new[] { c.A, c.B })
                {
                    var ring = new MeshBuilder();
                    RingMesh(ring, winds.ringRadius - 0.25f, winds.ringRadius, 0.02f);
                    RingMesh(ring, winds.ringRadius * 0.4f, winds.ringRadius * 0.5f, 0.02f);
                    MeshObject("Ring", go, ring, windMat, meshes).transform.position = end;
                }
                var line = new GameObject("Arc").AddComponent<LineRenderer>();
                line.transform.SetParent(go, false);
                line.sharedMaterial = windMat;
                line.widthMultiplier = 0.07f;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.positionCount = 17;
                for (int i = 0; i <= 16; i++) line.SetPosition(i, winds.PointOn(current, i / 16f) + Vector3.up * 0.4f);
                current.wisps = Enumerable.Range(0, 6).Select(_ =>
                {
                    GameObject wisp = Visual(PrimitiveType.Cube, go, c.A, new Vector3(0.16f, 0.06f, 1.5f), windMat);
                    wisp.name = "Wisp";
                    wisp.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    return wisp.transform;
                }).ToArray();

                var link = go.gameObject.AddComponent<NavMeshLink>();
                link.startPoint = c.A;
                link.endPoint = c.B;
                link.width = 0f;
                link.bidirectional = true;
                link.area = WindCurrents.WindArea;
                return current;
            }).ToArray();
        }

        // A flat ring, facing up.
        static void RingMesh(MeshBuilder b, float inner, float outer, float y, int segments = 40)
        {
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 d0 = new(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 up = Vector3.up * y;
                b.Polygon(new[] { d0 * inner + up, d0 * outer + up, d1 * outer + up, d1 * inner + up }, Vector3.up);
            }
        }

        // Names a NavMesh area (areas are project-wide; the index is what counts).
        static void EnsureNavMeshArea(int index, string areaName)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset");
            if (assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            SerializedProperty name = so.FindProperty("areas").GetArrayElementAtIndex(index).FindPropertyRelative("name");
            if (name.stringValue == areaName) return;
            name.stringValue = areaName;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // The minimap picture: sky where there is no ground, the islands' stone rim, and the currents as dotted lines.
        static bool SkyColor(LayoutSpec spec, Vector3 p, out Color color)
        {
            color = default;
            SkyIslands s = spec.Sky;
            if (s == null) return false;
            int x = Mathf.Clamp(Mathf.FloorToInt((p.x + MapHalfSize) / SolidCell), 0, SolidSize - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt((p.z + MapHalfSize) / SolidCell), 0, SolidSize - 1);
            if (!s.IsLand(x, z)) color = s.Sky * 0.8f;
            else if (s.NearEdge(x, z, 2)) color = s.Stone;
            else return false;
            return true;
        }

        static bool CurrentColor(LayoutSpec spec, Vector3 p, out Color color)
        {
            color = default;
            if (spec.Sky == null) return false;
            color = spec.Sky.Wind;
            foreach ((Vector3 a, Vector3 b) in spec.Sky.Currents)
            {
                float da = Vector3.Distance(p, a), db = Vector3.Distance(p, b);
                if (da is >= 1.2f and <= 2.2f || db is >= 1.2f and <= 2.2f) return true;
                if (da > 2.2f && db > 2.2f && DistanceToSegment(p, a, b) <= 0.5f && Mathf.Repeat(da, 3f) < 1.7f) return true;
            }
            return false;
        }
    }
}
