using Moba.Objectives;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Moba.EditorTools
{
    // Frontier (game#107; proposal in moba-arpg-ideas maps-and-layouts/three-more-maps): two lanes round an open steppe
    // with no mid lane, the Juggernaut in the middle, shards in the two far corners, and four outposts that shoot, see
    // and take heroes there from base (Scripts/Objectives/Outpost.cs, Waygate.cs).
    public static partial class GameBuilder
    {
        static LayoutSpec FrontierLayout()
        {
            var spec = new LayoutSpec
            {
                Id = "frontier", Name = "Frontier", Props = PropTheme.Steppe,
                Description = "Two lanes round an open steppe, with the Juggernaut in the middle. Capture the four outposts: " +
                              "one your team holds shoots enemies, watches the ground around it, and takes you there from base " +
                              "when you click it on the minimap.",
                BlueCore = P(-48, -48), RedCore = P(48, 48),
                Lanes =
                {
                    Lane("Top", P(-48, -48), P(-58, -30), P(-58, 50), P(-50, 58), P(30, 58), P(48, 48)),
                    Lane("Bottom", P(-48, -48), P(-30, -58), P(50, -58), P(58, -50), P(58, 30), P(48, 48)),
                },
                // Dry golden grass, grey-brown ridges, dusty lanes.
                Ground = new Color(0.56f, 0.5f, 0.28f), Lane = new Color(0.7f, 0.58f, 0.4f),
                WallTop = new Color(0.62f, 0.56f, 0.47f), WallSide = new Color(0.44f, 0.38f, 0.31f),
                BrushColor = new Color(0.66f, 0.58f, 0.24f),
                // Designed for one quarter, then mirrored across both diagonals.
                Walls = Walls4(MirrorDiagonal, PointFlip,
                    Line(P(-46, -14), P(-42, -2)), Line(P(-36, 14), P(-26, 18)), Line(P(-20, -2), P(-9, 4))),
                Brush = Brush4(MirrorDiagonal, PointFlip, (-44, 22, 3f), (-38, -24, 2.6f)),
                Camps = Points4(MirrorDiagonal, PointFlip, P(-30, -40)),
                Light = new MapLighting
                {
                    // Late afternoon: a low golden sun and long shadows.
                    Sun = new Color(1f, 0.84f, 0.6f), SunIntensity = 1.5f, SunAngles = new Vector3(36f, 115f, 0f),
                    Sky = new Color(0.62f, 0.66f, 0.76f), Equator = new Color(0.6f, 0.52f, 0.42f), GroundLight = new Color(0.34f, 0.28f, 0.2f),
                    Contrast = 10f, Saturation = 6f, Filter = new Color(1f, 0.97f, 0.91f), Bloom = 0.5f, Vignette = 0.16f,
                },
                Decor =
                {
                    Pit("Pit_Juggernaut", P(0, 0), 7f), Pit("Pit_ShardNorthWest", P(-42, 42), 3.5f), Pit("Pit_ShardSouthEast", P(42, -42), 3.5f),
                },
                Objectives =
                {
                    new ObjectiveSpot { Kind = "shard", Position = P(-42, 42) },
                    new ObjectiveSpot { Kind = "shard", Position = P(42, -42) },
                    new ObjectiveSpot { Kind = "juggernaut", Position = P(0, 0) },
                },
            };
            // Two on the line between the bases' far corners, one forward of each base.
            foreach (Vector3 p in new[] { P(-30, 30), P(30, -30), P(-18, -18), P(18, 18) })
            {
                spec.Decor.Add(Pit("Outpost_Ground", p, 4.6f));
                spec.Objectives.Add(new ObjectiveSpot { Kind = "outpost", Position = p });
            }
            return spec;
        }

        // Makes the outpost's prefab and puts it on the network list, without rebuilding the other prefabs.
        public static void BuildOutpostPrefab()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateOutpost();
            CreateNetworkPrefabs();
            AssetDatabase.SaveAssets();
        }

        // An outpost: a timber watchtower in a stub of palisade, with a pennant in the holder's colour. The capture ring,
        // bar and sight are a Shrine's (with no gold, XP or buff).
        static void CreateOutpost()
        {
            Material wood = Mat("Outpost_Wood", new Color(0.46f, 0.33f, 0.2f)), dark = Mat("Outpost_WoodDark", new Color(0.33f, 0.23f, 0.15f));
            Material neutral = Mat("Shrine_Neutral", new Color(0.55f, 0.52f, 0.45f));
            Material blue = EmissiveMat("Shrine_Blue", new Color(0.3f, 0.55f, 1f), 1.2f), red = EmissiveMat("Shrine_Red", new Color(1f, 0.32f, 0.3f), 1.2f);

            var go = new GameObject("Neutral_Outpost");
            GameObject ring = Visual(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.04f, 0f), new Vector3(8f, 0.03f, 8f), neutral);
            // A smaller disc on top, so only the ring's edge shows the colour strongly.
            Visual(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.05f, 0f), new Vector3(7.2f, 0.03f, 7.2f), Mat("Outpost_Ground", new Color(0.5f, 0.42f, 0.28f)));
            for (int i = 0; i < 4; i++)
            {
                float x = i < 2 ? -0.75f : 0.75f, z = i % 2 == 0 ? -0.75f : 0.75f;
                Visual(PrimitiveType.Cube, go.transform, new Vector3(x, 1.7f, z), new Vector3(0.2f, 3.4f, 0.2f), dark);
            }
            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.3f, 0f), new Vector3(1.6f, 0.14f, 1.6f), wood);
            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 3.2f, 0f), new Vector3(2.2f, 0.2f, 2.2f), wood);
            foreach ((Vector3 at, Vector3 size) in new[]
                     {
                         (new Vector3(0f, 3.6f, 1.05f), new Vector3(2.2f, 0.6f, 0.1f)), (new Vector3(0f, 3.6f, -1.05f), new Vector3(2.2f, 0.6f, 0.1f)),
                         (new Vector3(1.05f, 3.6f, 0f), new Vector3(0.1f, 0.6f, 2.2f)), (new Vector3(-1.05f, 3.6f, 0f), new Vector3(0.1f, 0.6f, 2.2f)),
                     })
                Visual(PrimitiveType.Cube, go.transform, at, size, dark);
            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 4.6f, 0f), new Vector3(0.1f, 2.8f, 0.1f), dark);
            GameObject flag = Visual(PrimitiveType.Cube, go.transform, new Vector3(0.6f, 5.6f, 0f), new Vector3(1.2f, 0.7f, 0.06f), neutral);
            GameObject bar = Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 6.6f, 0f), new Vector3(3f, 0.18f, 0.18f), neutral);
            bar.SetActive(false);
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

            var obstacle = go.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            obstacle.size = new Vector3(1.8f, 3f, 1.8f);
            obstacle.center = new Vector3(0f, 1.5f, 0f);
            obstacle.carving = true;

            var shrine = go.AddComponent<Shrine>();
            shrine.radius = 4f;
            shrine.captureSeconds = new[] { 8f, 6f, 5f };
            shrine.revealRadius = 12f;
            shrine.goldPerSecond = 0;
            shrine.xpPerSecond = 0f;
            shrine.ring = ring.GetComponent<Renderer>();
            shrine.neutralMaterial = neutral;
            shrine.blueMaterial = blue;
            shrine.redMaterial = red;
            shrine.captureBar = bar.transform;
            shrine.captureBarRenderer = bar.GetComponent<Renderer>();
            var outpost = go.AddComponent<Outpost>();
            outpost.flag = flag.GetComponent<Renderer>();
            go.AddComponent<Unity.Netcode.NetworkObject>();
            SavePrefab(go, "Neutral_Outpost");
        }
    }
}
