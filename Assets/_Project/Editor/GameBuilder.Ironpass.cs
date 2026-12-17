using System.Collections.Generic;
using System.Linq;
using Moba.Objectives;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Moba.EditorTools
{
    // Ironpass: two lanes round a snowed-in mountain pass, with a railway through the middle. The War Cart on it
    // (Scripts/Objectives/WarCart.cs) is pushed to the enemy's end, where it shells their towers.
    public static partial class GameBuilder
    {
        // Where the rails end, in front of each base.
        const float RailEnd = 34f;

        static LayoutSpec IronpassLayout()
        {
            var spec = new LayoutSpec
            {
                Id = "ironpass", Name = "Ironpass", Props = PropTheme.Snow,
                Description = "Two lanes round a snowed-in mountain pass, with a railway between the bases. Stand by the War Cart " +
                              "to push it along the rails: at the enemy's end it shells the first tower of each of their lanes.",
                BlueCore = P(-56, 0), RedCore = P(56, 0),
                Lanes =
                {
                    Lane("North", P(-56, 0), P(-47, 27), P(-27, 41), P(0, 34), P(27, 41), P(47, 27), P(56, 0)),
                    Lane("South", P(-56, 0), P(-47, -27), P(-27, -41), P(0, -34), P(27, -41), P(47, -27), P(56, 0)),
                },
                // Snow, trodden lanes, dark slate.
                Ground = new Color(0.7f, 0.76f, 0.83f), Lane = new Color(0.5f, 0.45f, 0.41f),
                WallTop = new Color(0.4f, 0.44f, 0.52f), WallSide = new Color(0.27f, 0.3f, 0.36f),
                BrushColor = new Color(0.3f, 0.46f, 0.4f),
                // Designed for Blue's north quarter, then mirrored north-south and Blue-Red. The first two are the cutting the
                // railway runs through, open on each side of the middle and in it.
                Walls = Walls4(MirrorZ, MirrorX,
                    Line(P(-35, 9.5f), P(-22, 11)), Line(P(-11, 11), P(-5, 9.5f)),
                    Line(P(-36, 20), P(-28, 29)), Line(P(-16, 27), P(-10, 24)),
                    Line(P(-46, 46), P(-34, 55)), Line(P(-20, 56), P(-9, 60)), Line(P(-64, 26), P(-60, 36))),
                Strips =
                {
                    new Strip { Name = "Trackbed", Points = Line(P(-RailEnd - 4, 0), P(RailEnd + 4, 0)), Width = 4.5f, Color = new Color(0.4f, 0.39f, 0.4f) },
                },
                Brush = Brush4(MirrorZ, MirrorX, (-17, 17, 2.8f), (-41, 14, 2.6f), (-22, 52, 2.8f)),
                Camps = Points4(MirrorZ, MirrorX, P(-27, 19)),
                Light = new MapLighting
                {
                    // A clear, cold morning: a low pale sun and blue shadows.
                    Sun = new Color(1f, 0.95f, 0.88f), SunIntensity = 1.05f, SunAngles = new Vector3(40f, -50f, 0f),
                    Sky = new Color(0.56f, 0.66f, 0.82f), Equator = new Color(0.46f, 0.52f, 0.62f), GroundLight = new Color(0.34f, 0.38f, 0.45f),
                    Contrast = 10f, Saturation = 4f, Filter = new Color(0.97f, 0.99f, 1f), Bloom = 0.3f, Vignette = 0.16f,
                    Lamps =
                    {
                        new Lamp { Position = P(-RailEnd, 7), Color = new Color(1f, 0.66f, 0.34f), Range = 11f, Intensity = 2f, Prop = LampProp.Brazier },
                        new Lamp { Position = P(RailEnd, 7), Color = new Color(1f, 0.66f, 0.34f), Range = 11f, Intensity = 2f, Prop = LampProp.Brazier },
                        new Lamp { Position = P(-RailEnd, -7), Color = new Color(1f, 0.66f, 0.34f), Range = 11f, Intensity = 2f, Prop = LampProp.Brazier },
                        new Lamp { Position = P(RailEnd, -7), Color = new Color(1f, 0.66f, 0.34f), Range = 11f, Intensity = 2f, Prop = LampProp.Brazier },
                    },
                },
                Decor =
                {
                    Pit("Pit_ShrineNorth", P(0, 21), 5.5f), Pit("Pit_ShrineSouth", P(0, -21), 5.5f),
                    Pit("Pit_ShardOuterNorth", P(0, 51), 3.5f), Pit("Pit_ShardOuterSouth", P(0, -51), 3.5f),
                },
                Objectives =
                {
                    new ObjectiveSpot { Kind = "shard", Position = P(0, 51) },
                    new ObjectiveSpot { Kind = "shard", Position = P(0, -51) },
                    new ObjectiveSpot { Kind = "shrine", Position = P(0, 21) },
                    new ObjectiveSpot { Kind = "shrine", Position = P(0, -21) },
                    new ObjectiveSpot { Kind = WarCart.ObjectiveId, Position = P(0, 0) },
                },
                Rails = Line(P(-RailEnd, 0), P(RailEnd, 0)),
            };
            // The mountains: a massif in each corner, and a ridge along the north and south edges.
            foreach ((float width, Vector3[] line) in new[]
                     {
                         (22f, Line(P(-66, 60), P(-58, 66))), (12f, Line(P(-58, 66), P(-38, 69))), (7f, Line(P(-38, 69), P(0, 69))),
                         (9f, Line(P(-69, 54), P(-69, 40))),
                     })
                spec.Walls.AddRange(Walls4(MirrorZ, MirrorX, line).Select(w => { w.Width = width; return w; }));
            return spec;
        }

        // Makes the War Cart's prefab and puts it on the network list, without rebuilding the other prefabs.
        public static void BuildWarCartPrefab()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateWarCart();
            CreateNetworkPrefabs();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(FrontendScenePath);
        }

        // The War Cart: an iron-bound wagon with a mortar, in a ring that shows who pushes it. Its z runs along the rails.
        static void CreateWarCart()
        {
            Material wood = Mat("Cart_Wood", new Color(0.4f, 0.28f, 0.18f)), iron = Mat("Cart_Iron", new Color(0.2f, 0.21f, 0.24f));
            Material brass = Mat("Cart_Brass", new Color(0.72f, 0.54f, 0.26f));
            Material neutral = Mat("Shrine_Neutral", new Color(0.55f, 0.52f, 0.45f));
            Material blue = EmissiveMat("Shrine_Blue", new Color(0.3f, 0.55f, 1f), 1.2f), red = EmissiveMat("Shrine_Red", new Color(1f, 0.32f, 0.3f), 1.2f);

            var go = new GameObject("Neutral_WarCart");
            // The push ring: a thin band, so the ground and the rails show inside it.
            var ring = new GameObject("Ring");
            ring.transform.SetParent(go.transform, false);
            ring.AddComponent<MeshFilter>().sharedMesh = CartRingMesh(5f, 0.22f);
            ring.AddComponent<MeshRenderer>().sharedMaterial = neutral;

            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.75f, 0f), new Vector3(1.7f, 0.35f, 3f), wood);
            foreach (float z in new[] { -1.5f, 1.5f })
                Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.8f, z), new Vector3(1.9f, 0.5f, 0.16f), iron);
            foreach (float x in new[] { -0.85f, 0.85f })
                Visual(PrimitiveType.Cube, go.transform, new Vector3(x, 1.05f, 0f), new Vector3(0.12f, 0.35f, 3f), iron);

            const float wheel = 0.45f;
            var wheels = new List<Transform>();
            foreach (float x in new[] { -0.85f, 0.85f })
            foreach (float z in new[] { -1f, 1f })
            {
                // The holder turns round the axle; the cylinder in it lies on its side.
                var axle = new GameObject("Wheel").transform;
                axle.SetParent(go.transform, false);
                axle.localPosition = new Vector3(x, wheel, z);
                GameObject disc = Visual(PrimitiveType.Cylinder, axle, Vector3.zero, new Vector3(wheel * 2f, 0.09f, wheel * 2f), iron);
                disc.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Visual(PrimitiveType.Cube, axle, new Vector3(Mathf.Sign(x) * 0.1f, 0f, 0f), new Vector3(0.05f, 0.7f, 0.12f), brass);
                wheels.Add(axle);
            }

            var mortar = new GameObject("Mortar").transform;
            mortar.SetParent(go.transform, false);
            mortar.localPosition = new Vector3(0f, 1.1f, 0f);
            Visual(PrimitiveType.Cylinder, mortar, new Vector3(0f, 0.1f, 0f), new Vector3(1.3f, 0.12f, 1.3f), iron);
            GameObject barrel = Visual(PrimitiveType.Cylinder, mortar, new Vector3(0f, 0.75f, 0.3f), new Vector3(0.85f, 0.75f, 0.85f), iron);
            barrel.transform.localRotation = Quaternion.Euler(38f, 0f, 0f);
            GameObject band = Visual(PrimitiveType.Cylinder, mortar, new Vector3(0f, 1.2f, 0.65f), new Vector3(0.98f, 0.1f, 0.98f), brass);
            band.transform.localRotation = Quaternion.Euler(38f, 0f, 0f);

            Visual(PrimitiveType.Cube, go.transform, new Vector3(0.7f, 2f, -1.35f), new Vector3(0.08f, 2.2f, 0.08f), wood);
            GameObject flag = Visual(PrimitiveType.Cube, go.transform, new Vector3(0.7f, 2.8f, -0.95f), new Vector3(0.06f, 0.6f, 0.8f), neutral);
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

            // No NavMeshObstacle: one that moves shoves heroes along in front of it, and a hero standing still (or one whose
            // player left) would push the cart all the way. Heroes walk through it instead.

            var cart = go.AddComponent<WarCart>();
            cart.ring = ring.GetComponent<Renderer>();
            cart.flag = flag.GetComponent<Renderer>();
            cart.neutralMaterial = neutral;
            cart.blueMaterial = blue;
            cart.redMaterial = red;
            cart.mortar = mortar;
            cart.wheels = wheels.ToArray();
            cart.wheelRadius = wheel;
            go.AddComponent<Unity.Netcode.NetworkObject>();
            SavePrefab(go, "Neutral_WarCart");
        }

        // A flat band on the ground, saved as an asset (a prefab can't hold a mesh of its own).
        static Mesh CartRingMesh(float radius, float width)
        {
            var b = new MeshBuilder();
            const int sides = 48;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * 2f * Mathf.PI / sides, a1 = (i + 1) * 2f * Mathf.PI / sides;
                var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 up = Vector3.up * 0.05f;
                b.Polygon(new[] { d0 * (radius - width) + up, d0 * radius + up, d1 * radius + up, d1 * (radius - width) + up }, Vector3.up);
            }
            EnsureFolder(NeutralsDir);
            string path = $"{NeutralsDir}/WarCart_Ring.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(b.ToMesh("WarCart_Ring"), path);
            return AssetDatabase.LoadAssetAtPath<Mesh>(path);
        }

        static void CreateRailway(LayoutSpec spec)
        {
            if (spec.Rails == null) return;
            new GameObject("Railway").AddComponent<Railway>().points = spec.Rails;
        }

        // Sleepers, two rails, and a buffer at each end. Props: low enough to walk over, and never in the NavMesh.
        static void RailProps(LayoutSpec spec, PropBatches batches, PropMats m)
        {
            // On past where the cart stops, to the buffers.
            const float overrun = 1.9f;
            for (int i = 1; i < spec.Rails.Length; i++)
            {
                Vector3 a = spec.Rails[i - 1], b = spec.Rails[i];
                Vector3 along = (b - a).normalized * overrun;
                if (i == 1) a -= along;
                if (i == spec.Rails.Length - 1) b += along;
                Quaternion turn = Quaternion.LookRotation(b - a);
                float length = Vector3.Distance(a, b);
                for (float d = 0.5f; d < length; d += 1f)
                    Box(batches.For(m.Trunk, Vector3.Lerp(a, b, d / length)), Vector3.Lerp(a, b, d / length) + Vector3.up * 0.05f, new Vector3(2.6f, 0.08f, 0.36f), turn);
                for (float d = 0f; d < length; d += 2f)
                {
                    Vector3 at = Vector3.Lerp(a, b, (d + 1f) / length);
                    foreach (float side in new[] { -0.85f, 0.85f })
                        Box(batches.For(m.Iron, at), at + turn * new Vector3(side, 0.12f, 0f), new Vector3(0.12f, 0.1f, 2f), turn);
                }
            }
            foreach ((Vector3 end, Vector3 inward) in new[]
                     {
                         (spec.Rails[0], (spec.Rails[1] - spec.Rails[0]).normalized),
                         (spec.Rails[^1], (spec.Rails[^2] - spec.Rails[^1]).normalized),
                     })
            {
                Quaternion turn = Quaternion.LookRotation(inward);
                Vector3 at = end - inward * 2.2f;
                foreach (float side in new[] { -0.85f, 0.85f })
                    Box(batches.For(m.Trunk, at), at + turn * new Vector3(side, 0.35f, 0f), new Vector3(0.3f, 0.7f, 0.3f), turn);
                Box(batches.For(m.EmberRock, at), at + turn * new Vector3(0f, 0.55f, 0.2f), new Vector3(2.6f, 0.28f, 0.2f), turn);
            }
        }

        static void Box(MeshBuilder b, Vector3 center, Vector3 size, Quaternion turn)
        {
            Vector3 h = size * 0.5f;
            Vector3 C(float x, float y, float z) => center + turn * new Vector3(x * h.x, y * h.y, z * h.z);
            b.Polygon(new[] { C(-1, 1, -1), C(1, 1, -1), C(1, 1, 1), C(-1, 1, 1) }, turn * Vector3.up);
            b.Polygon(new[] { C(-1, -1, -1), C(1, -1, -1), C(1, 1, -1), C(-1, 1, -1) }, turn * Vector3.back);
            b.Polygon(new[] { C(-1, -1, 1), C(1, -1, 1), C(1, 1, 1), C(-1, 1, 1) }, turn * Vector3.forward);
            b.Polygon(new[] { C(-1, -1, -1), C(-1, -1, 1), C(-1, 1, 1), C(-1, 1, -1) }, turn * Vector3.left);
            b.Polygon(new[] { C(1, -1, -1), C(1, -1, 1), C(1, 1, 1), C(1, 1, -1) }, turn * Vector3.right);
        }

        // Light snow over the whole map.
        static void CreateSnowfall(LayoutSpec spec)
        {
            if (spec.Props != PropTheme.Snow) return;
            var go = new GameObject("Snowfall");
            go.transform.position = Vector3.up * 12f;
            var snow = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = snow.main;
            main.startLifetime = 8f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.13f);
            main.startColor = new Color(1f, 1f, 1f, 0.85f);
            main.maxParticles = 3000;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = snow.emission;
            emission.rateOverTime = 330f;
            ParticleSystem.ShapeModule shape = snow.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(MapHalfSize * 2f, 0.1f, MapHalfSize * 2f);
            ParticleSystem.VelocityOverLifetimeModule fall = snow.velocityOverLifetime;
            fall.enabled = true;
            fall.space = ParticleSystemSimulationSpace.World;
            fall.x = new ParticleSystem.MinMaxCurve(-0.7f, 0.2f);
            fall.y = new ParticleSystem.MinMaxCurve(-1.7f, -1.3f);
            fall.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            var look = go.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = UnlitVertexColorMat("Snowflake");
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            look.receiveShadows = false;
        }
    }
}
