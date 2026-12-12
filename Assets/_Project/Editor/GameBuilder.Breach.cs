using System.Collections.Generic;
using System.Linq;
using Moba.Objectives;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Moba.EditorTools
{
    // Breach (game#82; proposal in moba-arpg-ideas maps-and-layouts/tidewater-and-breach): three lanes between bases in
    // the west and east; mid runs through a walled ruined city (the plaza, alleys between ruined houses, the Reliquary in
    // the vault, the Juggernaut in the armoury). The city is sealed at the start except for the mid street's gates; six
    // cracked walls (three in the north wall, three in the south) can be broken by heroes and stay open all match.
    public static partial class GameBuilder
    {
        const float CrackedWallHealth = 1200f;

        // A flat patch of ground colour that, unlike decor and strips, lets walls stand on it (the city's paving).
        class Floor
        {
            public string Name;
            public Vector3 Center;
            public Vector2 Size;
            public Color Color;
        }

        static LayoutSpec BreachLayout()
        {
            var spec = new LayoutSpec
            {
                Id = "breach", Name = "Breach", Props = PropTheme.Ruins,
                Description = "Three lanes; mid runs through a walled ruined city with the Reliquary in its vault and the " +
                              "Juggernaut in its armoury. The city is sealed but for the mid gates, and its six cracked walls " +
                              "can be broken by heroes for good.",
                BlueCore = P(-56, 0), RedCore = P(56, 0),
                Lanes =
                {
                    Lane("North", P(-56, 0), P(-50, 38), P(-36, 54), P(36, 54), P(50, 38), P(56, 0)),
                    Lane("Mid", P(-56, 0), P(56, 0)),
                    Lane("South", P(-56, 0), P(-50, -38), P(-36, -54), P(36, -54), P(50, -38), P(56, 0)),
                },
                // Dusty olive ground, pale sandstone walls, grey paving in the city: walls stand out by colour as well.
                Ground = new Color(0.4f, 0.38f, 0.27f), Lane = new Color(0.72f, 0.62f, 0.45f),
                WallTop = new Color(0.96f, 0.89f, 0.74f), WallSide = new Color(0.8f, 0.68f, 0.5f),
                BrushColor = new Color(0.4f, 0.47f, 0.2f),
                // Designed for Blue's north-west quarter, then mirrored north-south and Blue-Red.
                Brush = Brush4(MirrorZ, MirrorX, (-38, 16, 3.2f), (-20, 36, 2.8f)),
                Camps = Points4(MirrorZ, MirrorX, P(-22, 43)),
                Light = new MapLighting
                {
                    // A low, warm dusk sun from the west.
                    Sun = new Color(1f, 0.87f, 0.7f), SunIntensity = 1.35f, SunAngles = new Vector3(48f, 60f, 0f),
                    Sky = new Color(0.66f, 0.64f, 0.68f), Equator = new Color(0.55f, 0.5f, 0.45f), GroundLight = new Color(0.3f, 0.26f, 0.2f),
                    Contrast = 12f, Saturation = 4f, Filter = new Color(1f, 0.97f, 0.93f),
                    Lamps = BreachLamps(),
                },
                Decor =
                {
                    new Decor { Name = "Plaza", Center = P(0, 0), Radius = 9f, Color = new Color(0.52f, 0.5f, 0.47f) },
                    Pit("Pit_Reliquary", P(0, 19), 5f), Pit("Pit_Juggernaut", P(0, -19), 5f),
                    Pit("Pit_ShardNorth", P(0, 42), 3f), Pit("Pit_ShardSouth", P(0, -42), 3f),
                },
                Objectives =
                {
                    new ObjectiveSpot { Kind = "shard", Position = P(0, 42) },
                    new ObjectiveSpot { Kind = "shard", Position = P(0, -42) },
                    new ObjectiveSpot { Kind = "reliquary", Position = P(0, 19) },
                    new ObjectiveSpot { Kind = "juggernaut", Position = P(0, -19) },
                },
            };

            // The city wall, x and z from -30 to 30, 4.5m thick. Gates on the mid street (walls keep off lanes); the
            // solid pieces of the north and south walls stop short of the cracked walls by their round end (2.25m),
            // so the gap a broken wall leaves is as wide as the wall was.
            spec.Walls = Walls4(MirrorZ, MirrorX,
                Line(P(-30, 30), P(-30, 8)),
                Line(P(-30, 30), P(-24.25f, 30)),
                Line(P(-11.75f, 30), P(-7.25f, 30)));
            // Inside: the vault's and the armoury's side walls, and a ruined house in each quarter (thinner walls).
            spec.Walls.AddRange(Walls4(MirrorZ, MirrorX, Line(P(-8, 15), P(-8, 30))).Select(w => { w.Width = 3.5f; return w; }));
            spec.Walls.AddRange(Walls4(MirrorZ, MirrorX, Line(P(-22, 14), P(-16, 14), P(-16, 19)))
                .Select(w => { w.Width = 3.5f; w.House = true; return w; }));
            // Outside: rocks in the outskirts.
            spec.Walls.AddRange(Walls4(MirrorZ, MirrorX, Line(P(-41, 24), P(-36, 30)), Line(P(-13, 44), P(-7, 46))));

            // The cracked walls: two side ones in each of the north and south walls, and one in the middle of each
            // (into the vault and the armoury).
            spec.Cracked = Walls4(MirrorZ, MirrorX, Line(P(-22, 30), P(-14, 30)));
            spec.Cracked.Add(new WallLine { Points = Line(P(-5, 30), P(5, 30)) });
            spec.Cracked.Add(new WallLine { Points = Line(P(-5, -30), P(5, -30)) });

            spec.Floors.Add(new Floor { Name = "CityFloor", Center = P(0, 0), Size = new Vector2(60f, 60f), Color = new Color(0.44f, 0.43f, 0.41f) });
            return spec;
        }

        // Braziers by the gates, in the vault and in the armoury.
        static List<Lamp> BreachLamps()
        {
            var fire = new Color(1f, 0.62f, 0.32f);
            var lamps = new List<Lamp>();
            foreach (Vector3 p in new[] { P(-26, 9), P(-26, -9), P(26, 9), P(26, -9), P(-5, 26), P(5, -26), P(-12, 9), P(12, -9) })
                lamps.Add(new Lamp { Position = p, Color = fire, Range = 12f, Intensity = 2.2f, Prop = LampProp.Brazier });
            return lamps;
        }

        // The cracked walls: in the scene but outside Map, so the NavMesh is baked through their gaps and each wall's
        // own carving obstacle closes the gap while it stands. Rubble waits, hidden, for the wall to break.
        static void CreateCrackedWalls(LayoutSpec spec, Transform fogRoot)
        {
            if (spec.Cracked.Count == 0) return;
            float height = WallHeight(spec);
            Material stone = Mat($"Cracked_{spec.Id}", spec.WallSide * 1.05f);
            Material top = Mat($"CrackedTop_{spec.Id}", spec.WallTop);
            Material glow = EmissiveMat("Cracked_Glow", new Color(1f, 0.45f, 0.15f), 1.6f);
            Material rubbleMat = Mat($"Rubble_{spec.Id}", spec.WallSide * 0.9f);
            var rng = new System.Random(5);
            float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            for (int i = 0; i < spec.Cracked.Count; i++)
            {
                WallLine line = spec.Cracked[i];
                Vector3 a = line.Points[0], b = line.Points[^1];
                Vector3 center = (a + b) * 0.5f;
                float length = Vector3.Distance(a, b);
                Quaternion rotation = Quaternion.FromToRotation(Vector3.right, Flat(b - a).normalized);

                var go = new GameObject($"CrackedWall_{i}");
                go.transform.SetParent(fogRoot, false);
                go.transform.SetPositionAndRotation(center, rotation);
                // Half a metre longer each end, into the round ends of the solid wall beside it.
                Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(length + 1f, height, line.Width), stone);
                Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, height + 0.01f, 0f), new Vector3(length + 1f, 0.02f, line.Width), top);
                // Glowing cracks down both faces, so it reads as breakable.
                for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < 3; k++)
                {
                    float x = (k - 1) * length * 0.3f + Range(-0.6f, 0.6f);
                    float h = Range(1.6f, 2.6f);
                    GameObject crack = Visual(PrimitiveType.Cube, go.transform,
                        new Vector3(x, h * 0.5f + 0.2f, side * (line.Width * 0.5f + 0.01f)), new Vector3(0.14f, h, 0.04f), glow);
                    crack.transform.localRotation = Quaternion.Euler(0f, 0f, Range(-25f, 25f));
                }
                var box = go.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, height * 0.5f, 0f);
                box.size = new Vector3(length, height, line.Width);
                var obstacle = go.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = box.center;
                obstacle.size = box.size;
                obstacle.carving = true;
                obstacle.carveOnlyStationary = false;

                Unit unit = ConfigureUnit(go, Team.Neutral, UnitKind.Wall, health: CrackedWallHealth,
                    radius: Mathf.Min(length * 0.5f, 3.5f), barHeight: height + 0.8f);
                unit.sightRadius = 0f;
                var wall = go.AddComponent<CrackedWall>();
                wall.halfSize = new Vector2(length * 0.5f, line.Width * 0.5f);

                // Rubble: low broken blocks spread through the gap, too low to stop anyone.
                var rubble = new GameObject($"CrackedWall_{i}_Rubble");
                rubble.transform.SetParent(fogRoot, false);
                rubble.transform.SetPositionAndRotation(center, rotation);
                for (int k = 0; k < 9; k++)
                {
                    float x = Range(-0.5f, 0.5f) * (length + 1f);
                    float z = (k % 2 == 0 ? 1f : -1f) * Range(line.Width * 0.3f, line.Width * 0.9f);
                    float s = Range(0.5f, 1.1f);
                    GameObject block = Visual(PrimitiveType.Cube, rubble.transform, new Vector3(x, s * 0.2f, z), new Vector3(s, s * 0.4f, s * 0.8f), rubbleMat);
                    block.transform.localRotation = Quaternion.Euler(Range(-15f, 15f), Range(0f, 180f), Range(-15f, 15f));
                }
                rubble.SetActive(false);
                wall.rubble = rubble;

                MakeNetworked(go, moving: false);
            }
        }

        static void BuildFloors(LayoutSpec spec, Transform map)
        {
            foreach (Floor f in spec.Floors)
                Visual(PrimitiveType.Cube, map, f.Center + Vector3.up * 0.002f, new Vector3(f.Size.x, 0.002f, f.Size.y),
                    Mat($"Floor_{spec.Id}_{f.Name}", f.Color)).name = f.Name;
        }

        static bool InFloor(LayoutSpec spec, Vector3 p, out Color color)
        {
            color = default;
            foreach (Floor f in spec.Floors)
                if (Mathf.Abs(p.x - f.Center.x) <= f.Size.x * 0.5f && Mathf.Abs(p.z - f.Center.z) <= f.Size.y * 0.5f)
                {
                    color = f.Color;
                    return true;
                }
            return false;
        }

        // Cracked walls block sight from the start: their cells are added to the sight grid (not to the walls you see
        // or the NavMesh, which the wall objects themselves stand in for).
        static bool[] WithCrackedWalls(LayoutSpec spec, bool[] solid)
        {
            if (spec.Cracked.Count == 0) return solid;
            var sight = (bool[])solid.Clone();
            for (int z = 0; z < SolidSize; z++)
            for (int x = 0; x < SolidSize; x++)
            {
                Vector3 p = SolidCenter(x, z);
                foreach (WallLine c in spec.Cracked)
                {
                    Vector3 a = c.Points[0], b = c.Points[^1];
                    Vector3 dir = Flat(b - a).normalized;
                    Vector3 d = Flat(p - (a + b) * 0.5f);
                    if (Mathf.Abs(Vector3.Dot(d, dir)) <= Vector3.Distance(a, b) * 0.5f
                        && Mathf.Abs(Vector3.Dot(d, new Vector3(-dir.z, 0f, dir.x))) <= c.Width * 0.5f)
                        sight[z * SolidSize + x] = true;
                }
            }
            return sight;
        }
    }
}
