using System.Collections.Generic;
using System.Linq;
using Moba.Objectives;
using UnityEngine;

namespace Moba.EditorTools
{
    // Gloamwood (game#107; proposal in moba-arpg-ideas maps-and-layouts/three-more-maps): three lanes through a dark
    // forest, with day and night. At night sight shrinks, except toward what stands in the light of the lanterns along
    // the lanes (Scripts/Objectives/DayNight.cs, Lantern.cs); Essence Shards appear at each nightfall.
    public static partial class GameBuilder
    {
        const float DaySeconds = 150f, NightSeconds = 90f;
        const int LanternHits = 3;

        class NightSpec
        {
            // Where the lanterns stand, and where wisps drift among the trees.
            public List<Vector3> Lanterns = new(), Wisps = new();
            public DayNight.Look Look;
        }

        static LayoutSpec GloamwoodLayout()
        {
            Vector3[] west = { P(0, -56), P(-30, -52), P(-52, -34), P(-57, 0), P(-52, 34), P(-30, 52), P(0, 56) };
            Vector3[] east = west.Select(MirrorX).ToArray();
            // Mid winds through the trees; the bend is the same for both teams (turned round the centre).
            Vector3[] mid = { P(0, -56), P(0, -40), P(9, -26), P(9, -10), P(0, 0), P(-9, 10), P(-9, 26), P(0, 40), P(0, 56) };

            var night = new NightSpec
            {
                // Blue moonlight; the lanterns do the rest.
                Look = new DayNight.Look
                {
                    sun = new Color(0.55f, 0.68f, 1f), sunIntensity = 0.5f,
                    sky = new Color(0.2f, 0.26f, 0.42f), equator = new Color(0.15f, 0.19f, 0.28f), ground = new Color(0.08f, 0.1f, 0.13f),
                },
                Wisps = Points4(MirrorX, PointFlip, P(-42, -20), P(-24, -20), P(-25, -42)),
            };
            // Six along each lane, 3.5m off its middle: on the outside of the side lanes, and on opposite sides of mid's
            // two halves, so both teams have the same ones.
            foreach (float f in new[] { 0.12f, 0.27f, 0.42f, 0.58f, 0.73f, 0.88f })
            {
                night.Lanterns.Add(Beside(west, f, 3.5f));
                night.Lanterns.Add(Beside(east, f, -3.5f));
                night.Lanterns.Add(Beside(mid, f, f < 0.5f ? 3.5f : -3.5f));
            }

            return new LayoutSpec
            {
                Id = "gloamwood", Name = "Gloamwood", Props = PropTheme.Gloam,
                Description = "Three lanes through a dark forest, with day and night. At night everyone sees less far, except toward " +
                              "what stands in lantern light along the lanes; three attacks put a lantern out for a minute. Essence " +
                              "Shards appear at nightfall, and the jungle pays more in the dark.",
                BlueCore = P(0, -56), RedCore = P(0, 56),
                Lanes = { Lane("West", west), Lane("Mid", mid), Lane("East", east) },
                Ground = new Color(0.22f, 0.35f, 0.21f), Lane = new Color(0.54f, 0.46f, 0.33f),
                WallTop = new Color(0.2f, 0.27f, 0.17f), WallSide = new Color(0.3f, 0.24f, 0.18f),
                BrushColor = new Color(0.2f, 0.45f, 0.2f),
                // Designed for Blue's west side, then mirrored west-east and Blue-Red.
                Walls = Walls4(MirrorX, PointFlip,
                    Line(P(-46, -24), P(-38, -16)), Line(P(-30, -44), P(-20, -40)), Line(P(-26, -26), P(-22, -14)), Line(P(-44, -4), P(-38, 0))),
                Brush = Brush4(MirrorX, PointFlip, (-36, -28, 3f), (-16, -34, 2.6f), (-30, -12, 3f), (-20, 2, 2.6f)),
                Camps = Points4(MirrorX, PointFlip, P(-28, -34)),
                Light = new MapLighting
                {
                    // Day: soft green light through the leaves. Night is in NightSpec.Look.
                    Sun = new Color(0.98f, 1f, 0.85f), SunIntensity = 1.25f, SunAngles = new Vector3(56f, -40f, 0f),
                    Sky = new Color(0.5f, 0.62f, 0.56f), Equator = new Color(0.4f, 0.48f, 0.38f), GroundLight = new Color(0.22f, 0.27f, 0.18f),
                    Contrast = 8f, Saturation = 8f, Bloom = 0.7f, Vignette = 0.22f,
                },
                Decor =
                {
                    Pit("Pit_ShrineWest", P(-32, 8), 6f), Pit("Pit_ShrineEast", P(32, -8), 6f),
                    Pit("Pit_ShardWest", P(-44, -12), 3.5f), Pit("Pit_ShardEast", P(44, 12), 3.5f),
                },
                Objectives =
                {
                    new ObjectiveSpot { Kind = "shrine", Position = P(-32, 8) },
                    new ObjectiveSpot { Kind = "shrine", Position = P(32, -8) },
                    new ObjectiveSpot { Kind = "shard", Position = P(-44, -12) },
                    new ObjectiveSpot { Kind = "shard", Position = P(44, 12) },
                },
                Night = night,
            };
        }

        // A point `t` of the way along a lane, `left` metres to the left of it.
        static Vector3 Beside(Vector3[] lane, float t, float left)
        {
            Vector3 along = (PointAlong(lane, t + 0.01f) - PointAlong(lane, t - 0.01f)).normalized;
            return PointAlong(lane, t) + new Vector3(-along.z, 0f, along.x) * left;
        }

        static void CreateNight(LayoutSpec spec)
        {
            if (spec.Night == null) return;
            MapLighting l = spec.Light;
            var dayNight = new GameObject("DayNight").AddComponent<DayNight>();
            dayNight.daySeconds = DaySeconds;
            dayNight.nightSeconds = NightSeconds;
            dayNight.sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(x => x.type == LightType.Directional);
            dayNight.day = new DayNight.Look { sun = l.Sun, sunIntensity = l.SunIntensity, sky = l.Sky, equator = l.Equator, ground = l.GroundLight };
            dayNight.night = spec.Night.Look;

            Material wispMat = EmissiveMat($"Wisp_{spec.Id}", new Color(0.55f, 0.5f, 1f), 3f);
            dayNight.wisps = spec.Night.Wisps.Select(p =>
            {
                GameObject wisp = Visual(PrimitiveType.Sphere, dayNight.transform, p + Vector3.up * 2.2f, Vector3.one * 0.28f, wispMat);
                wisp.name = "Wisp";
                wisp.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                wisp.SetActive(false);
                return wisp.transform;
            }).ToArray();

            Material wood = Mat("Lantern_Post", new Color(0.26f, 0.19f, 0.13f));
            Material lit = EmissiveMat("Lantern_Lit", new Color(1f, 0.74f, 0.36f), 3f);
            Material dark = Mat("Lantern_Dark", new Color(0.42f, 0.38f, 0.3f));
            var root = new GameObject("Lanterns").transform;
            for (int i = 0; i < spec.Night.Lanterns.Count; i++)
            {
                // A post with a hook and a glass lamp. Nothing walks into it: it has no obstacle.
                const float height = 2.6f;
                GameObject go = UnitRoot($"Lantern_{i}", 0.4f, height);
                go.transform.SetParent(root, false);
                go.transform.position = spec.Night.Lanterns[i];
                Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(0.16f, height, 0.16f), wood);
                Visual(PrimitiveType.Cube, go.transform, new Vector3(0.25f, height, 0f), new Vector3(0.7f, 0.12f, 0.12f), wood);
                GameObject flame = Visual(PrimitiveType.Cube, go.transform, new Vector3(0.5f, height - 0.4f, 0f), new Vector3(0.34f, 0.5f, 0.34f), dark);
                Visual(PrimitiveType.Cube, go.transform, new Vector3(0.5f, height - 0.1f, 0f), new Vector3(0.44f, 0.08f, 0.44f), wood);

                var lamp = new GameObject("Light").AddComponent<Light>();
                lamp.transform.SetParent(go.transform, false);
                lamp.transform.localPosition = new Vector3(0.5f, height + 0.6f, 0f);
                lamp.type = LightType.Point;
                lamp.color = new Color(1f, 0.76f, 0.42f);
                lamp.range = 11f;
                lamp.shadows = LightShadows.None;
                lamp.enabled = false;

                // The unit first: Lantern would add a plain one of its own.
                Unit unit = ConfigureUnit(go, Team.Neutral, UnitKind.Wall, health: LanternHits + 1, radius: 0.4f, barHeight: height + 0.6f);
                unit.sightRadius = 0f;
                unit.ignoredByAutoTarget = true;
                var lantern = go.AddComponent<Lantern>();
                lantern.hits = LanternHits;
                lantern.lamp = lamp;
                lantern.lampIntensity = 16f;
                lantern.flame = flame.GetComponent<Renderer>();
                lantern.litMaterial = lit;
                lantern.darkMaterial = dark;
                MakeNetworked(go, moving: false);
            }
        }
    }
}
