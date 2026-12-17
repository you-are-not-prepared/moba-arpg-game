using System.Collections.Generic;
using System.Linq;
using Moba.Objectives;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Moba.EditorTools
{
    // Clockwork: one lane through the great hall of a brass machine, a chamber on each side of it (the Guardian's and the
    // Reliquary's), and a gallery from each base behind them. Two sets of gates, one always open and one always shut, decide
    // whether the chambers open to the lane or to the galleries (Scripts/Objectives/Gates.cs, Lever.cs).
    public static partial class GameBuilder
    {
        class GateSpec
        {
            public Vector3 Center;
            // Across the x axis, or turned a quarter to stand across z.
            public bool AcrossZ;
            public bool Hall;
        }

        const float GateLength = 9f, GateThickness = 1.2f;

        static LayoutSpec ClockworkLayout()
        {
            var spec = new LayoutSpec
            {
                Id = "clockwork", Name = "Clockwork", Props = PropTheme.Machine,
                Description = "One lane through the great hall of a brass machine, with the Guardian's and the Reliquary's chambers " +
                              "beside it. Pull a lever at mid to swap the gates: the chambers open either to the lane, or to the " +
                              "back galleries that lead round it.",
                BlueCore = P(0, -56), RedCore = P(0, 56),
                // Straight, with points along it: a bot that comes back from the side rejoins at the last safe one.
                Lanes = { Lane("Great Hall", P(0, -56), P(0, -28), P(0, 0), P(0, 28), P(0, 56)) },
                // Dark steel plates, a worn copper lane, brass walls.
                Ground = new Color(0.25f, 0.31f, 0.32f), Lane = new Color(0.47f, 0.37f, 0.28f),
                Cave = true,
                WallTop = new Color(0.27f, 0.21f, 0.14f), WallSide = new Color(0.56f, 0.42f, 0.22f),
                BrushColor = new Color(0.93f, 0.96f, 1f),
                Brush = Brush4(MirrorX, MirrorZ, (-9, -8, 2.4f), (-25, -30.5f, 2.3f), (-43, -37, 2.8f), (-41, -4.5f, 2.2f)),
                Camps = Points4(MirrorX, MirrorZ, P(-21, -27), P(-54, -49)),
                Light = new MapLighting
                {
                    // Warm lamplight under a dim skylight.
                    Sun = new Color(1f, 0.88f, 0.7f), SunIntensity = 0.75f, SunAngles = new Vector3(62f, -30f, 0f),
                    Sky = new Color(0.42f, 0.43f, 0.46f), Equator = new Color(0.38f, 0.34f, 0.29f), GroundLight = new Color(0.22f, 0.18f, 0.14f),
                    Contrast = 10f, Saturation = 6f, Exposure = 0.5f, Bloom = 0.5f, Vignette = 0.24f,
                    Lamps = ClockworkLamps(),
                },
                Decor =
                {
                    new Decor { Name = "Rotunda", Center = P(0, 0), Radius = 12f, Color = new Color(0.36f, 0.34f, 0.31f) },
                    Pit("Pit_GuardianChamber", P(-35, 0), 7.5f), Pit("Pit_ReliquaryChamber", P(35, 0), 7f),
                    Pit("Pit_ShardHallWest", P(-16.5f, 0), 2.6f), Pit("Pit_ShardHallEast", P(16.5f, 0), 2.6f),
                },
                Objectives =
                {
                    new ObjectiveSpot { Kind = "shard", Position = P(-16.5f, 0) },
                    new ObjectiveSpot { Kind = "shard", Position = P(16.5f, 0) },
                    new ObjectiveSpot { Kind = "reliquary", Position = P(35, 0) },
                    new ObjectiveSpot { Kind = "guardian", Position = P(-35, 0) },
                    new ObjectiveSpot { Kind = Lever.ObjectiveId, Position = P(-9.5f, 0) },
                    new ObjectiveSpot { Kind = Lever.ObjectiveId, Position = P(9.5f, 0) },
                },
                Gates =
                {
                    new GateSpec { Center = P(-21.5f, 0), AcrossZ = true, Hall = true },
                    new GateSpec { Center = P(21.5f, 0), AcrossZ = true, Hall = true },
                },
            };
            spec.Gates.AddRange(Points4(MirrorX, MirrorZ, P(-38, -14.5f)).Select(p => new GateSpec { Center = p }));

            // Designed for Blue's west side, then mirrored west-east and Blue-Red.
            foreach ((float width, Vector3[] line) in new[]
                     {
                         (8f, Line(P(-10, -56), P(-30, -53), P(-42, -42), P(-38, -24), P(-38, -6))), // the gallery
                         (6f, Line(P(-42, -42), P(-54, -49))), (12f, Line(P(-54, -49))), // the boiler room off its bend
                         (6f, Line(P(-5, -28), P(-40, -29))), (13f, Line(P(-22, -28))), // the workshop between lane and gallery
                         (8f, Line(P(-8, 0), P(-30, 0))), (20f, Line(P(-35, 0))), // the hall passage and the chamber
                     })
                spec.Carve.AddRange(Walls4(MirrorX, MirrorZ, line).Select(w => { w.Width = width; return w; }));
            spec.Carve.Add(new WallLine { Points = Line(P(0, 0)), Width = 26f }); // the rotunda
            return spec;
        }

        static List<Lamp> ClockworkLamps()
        {
            var warm = new Color(1f, 0.72f, 0.4f);
            var lamps = new List<Lamp>();
            foreach (Vector3 p in Points4(MirrorX, MirrorZ, P(-9, -9), P(-7, -36), P(-25, -24), P(-40, -33), P(-54, -45), P(-31, -8)))
                lamps.Add(new Lamp { Position = p, Color = warm, Range = 13f, Intensity = 2.4f, Prop = LampProp.Brazier });
            return lamps;
        }

        // Makes the lever's prefab and puts it on the network list, without rebuilding the other prefabs.
        public static void BuildLeverPrefab()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateLever();
            CreateNetworkPrefabs();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(FrontendScenePath);
        }

        // A lever: a handle on an iron box, in a ring that glows while it can be pulled, with a bar that fills as it is.
        static void CreateLever()
        {
            Material iron = Mat("Cart_Iron", new Color(0.2f, 0.21f, 0.24f)), brass = Mat("Cart_Brass", new Color(0.72f, 0.54f, 0.26f));
            Material ready = EmissiveMat("Lever_Ready", new Color(1f, 0.76f, 0.3f), 1.8f), locked = Mat("Lever_Locked", new Color(0.3f, 0.29f, 0.28f));

            var go = new GameObject("Neutral_Lever");
            GameObject ring = Visual(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.04f, 0f), new Vector3(4f, 0.02f, 4f), ready);
            Visual(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.05f, 0f), new Vector3(3.6f, 0.02f, 3.6f), Mat("Lever_Plate", new Color(0.33f, 0.3f, 0.27f)));
            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.35f, 0f), new Vector3(1f, 0.7f, 0.6f), iron);
            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.72f, 0f), new Vector3(1.1f, 0.08f, 0.7f), brass);
            var handle = new GameObject("Handle").transform;
            handle.SetParent(go.transform, false);
            handle.localPosition = new Vector3(0f, 0.65f, 0f);
            Visual(PrimitiveType.Cube, handle, new Vector3(0f, 0.85f, 0f), new Vector3(0.16f, 1.7f, 0.16f), iron);
            GameObject knob = Visual(PrimitiveType.Sphere, handle, new Vector3(0f, 1.75f, 0f), Vector3.one * 0.5f, ready);
            GameObject bar = Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 3.2f, 0f), new Vector3(2f, 0.16f, 0.16f), ready);
            bar.SetActive(false);
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

            var obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = new Vector3(1f, 1.5f, 0.6f);
            obstacle.center = new Vector3(0f, 0.75f, 0f);
            obstacle.carving = true;

            var lever = go.AddComponent<Lever>();
            lever.handle = handle;
            lever.knob = knob.GetComponent<Renderer>();
            lever.ring = ring.GetComponent<Renderer>();
            lever.readyMaterial = ready;
            lever.lockedMaterial = locked;
            lever.bar = bar.transform;
            go.AddComponent<Unity.Netcode.NetworkObject>();
            SavePrefab(go, "Neutral_Lever");
        }

        // The gates: in the scene but outside Map, so the NavMesh is baked through them; a shut gate's obstacle closes its
        // gap at runtime. The two sets have their own glow (and colour on the minimap): amber for the hall, teal for the
        // galleries. A gear lies on the wall at each end of a gate.
        static void CreateGates(LayoutSpec spec, Transform root)
        {
            if (spec.Gates.Count == 0) return;
            float height = WallHeight(spec) - 0.3f;
            Material brass = Mat("Gate_Brass", new Color(0.66f, 0.49f, 0.24f)), iron = Mat("Cart_Iron", new Color(0.2f, 0.21f, 0.24f));
            Material hall = EmissiveMat("Gate_Hall", new Color(1f, 0.55f, 0.12f), 0.9f), gallery = EmissiveMat("Gate_Gallery", new Color(0.12f, 0.78f, 0.72f), 0.9f);

            var gates = new GameObject("GateMachine").AddComponent<Gates>();
            gates.transform.SetParent(root, false);
            gates.openDepth = height + 0.1f;
            gates.chambers = new[] { P(-35, 0), P(35, 0) };
            gates.chamberRadius = 12f;
            var all = new List<Gates.Gate>();
            var gears = new List<Transform>();
            for (int i = 0; i < spec.Gates.Count; i++)
            {
                GateSpec g = spec.Gates[i];
                var go = new GameObject($"Gate_{(g.Hall ? "Hall" : "Gallery")}_{i}");
                go.transform.SetParent(root, false);
                go.transform.SetPositionAndRotation(g.Center, Quaternion.Euler(0f, g.AcrossZ ? 90f : 0f, 0f));
                var door = new GameObject("Door").transform;
                door.SetParent(go.transform, false);
                Visual(PrimitiveType.Cube, door, new Vector3(0f, height * 0.5f, 0f), new Vector3(GateLength, height, GateThickness * 0.6f), brass);
                Material glow = g.Hall ? hall : gallery;
                // An iron slot in the floor shows where the gate is while it's open.
                Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.006f, 0f), new Vector3(GateLength, 0.012f, GateThickness), iron);
                Visual(PrimitiveType.Cube, door, new Vector3(0f, height, 0f), new Vector3(GateLength, 0.08f, GateThickness * 0.35f), glow);
                for (int k = 0; k < 5; k++)
                    Visual(PrimitiveType.Cube, door, new Vector3((k - 2) * GateLength / 5f, height * 0.5f - 0.05f, 0f), new Vector3(0.35f, height - 0.1f, GateThickness), iron);
                foreach (float side in new[] { -1f, 1f })
                    Visual(PrimitiveType.Cube, door, new Vector3(0f, height * 0.62f, side * GateThickness * 0.32f), new Vector3(GateLength, 0.18f, 0.05f), glow);

                var obstacle = go.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = new Vector3(0f, height * 0.5f, 0f);
                obstacle.size = new Vector3(GateLength, height, GateThickness);
                obstacle.carving = true;
                obstacle.carveOnlyStationary = false;
                all.Add(new Gates.Gate { door = door, obstacle = obstacle, halfSize = new Vector2(GateLength, GateThickness) * 0.5f, hall = g.Hall });
                foreach (float end in new[] { -1f, 1f })
                    gears.Add(Gear(go.transform, new Vector3(end * (GateLength * 0.5f + 1.5f), WallHeight(spec) + 0.15f, 0f), 1.5f, brass, iron));
            }
            gates.gates = all.ToArray();
            gates.gears = gears.ToArray();
        }

        // A gear lying flat, as a scene object (the ones that turn).
        static Transform Gear(Transform parent, Vector3 at, float radius, Material body, Material hub)
        {
            var gear = new GameObject("Gear").transform;
            gear.SetParent(parent, false);
            gear.localPosition = at;
            Visual(PrimitiveType.Cylinder, gear, Vector3.zero, new Vector3(radius * 1.7f, 0.12f, radius * 1.7f), body);
            Visual(PrimitiveType.Cylinder, gear, Vector3.up * 0.1f, new Vector3(radius * 0.6f, 0.14f, radius * 0.6f), hub);
            for (int i = 0; i < 4; i++)
                Visual(PrimitiveType.Cube, gear, Vector3.zero, new Vector3(radius * 2.1f, 0.22f, radius * 0.32f), body)
                    .transform.localRotation = Quaternion.Euler(0f, i * 45f, 0f);
            return gear;
        }
    }
}
