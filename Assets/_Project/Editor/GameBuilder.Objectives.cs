using System.Collections.Generic;
using System.Linq;
using Moba.Abilities;
using Moba.Objectives;
using UnityEditor;
using UnityEngine;

namespace Moba.EditorTools
{
    // Map objectives (game#51; proposal in moba-arpg-ideas maps-and-layouts/mvp-objectives): the neutral prefabs,
    // their spell assets, and each layout's ObjectiveSpawner. Numbers are first versions, set for ~25-minute matches.
    public static partial class GameBuilder
    {
        // Testing: every objective appears within the first minute and comes back quickly. Set to false for the
        // real timers.
        const bool TestObjectiveTimers = true;

        const string NeutralsDir = Root + "/Neutrals";

        class ObjectiveSpot
        {
            public string Kind;
            public Vector3 Position;
        }

        // Objective kind -> (display name, prefab, first spawn, respawn) in seconds of match time.
        static readonly Dictionary<string, (string Name, string Prefab, float First, float Respawn)> ObjectiveKinds = new()
        {
            ["juggernaut"] = ("Juggernaut", "Neutral_Juggernaut", 240f, 300f),
        };

        static float ObjectiveTime(float real, bool first) => TestObjectiveTimers ? (first ? 20f : 30f) : real;

        // A clearing for an objective (rocks keep out of decor circles).
        static Decor Pit(string name, Vector3 center, float radius) =>
            new() { Name = name, Center = center, Radius = radius, Color = new Color(0.3f, 0.27f, 0.22f) };

        static void CreateObjectivePrefabs(Mats m)
        {
            EnsureFolder(NeutralsDir);
            Material stone = Mat("Neutral_Stone", new Color(0.5f, 0.45f, 0.38f));

            // ---------- Juggernaut ----------
            var slam = LoadOrCreate<BurstSpell>($"{NeutralsDir}/Ability_JuggernautSlam.asset");
            slam.displayName = "Slam";
            slam.targeting = AbilityTargeting.Point;
            slam.tags = SpellTags.AreaOfEffect;
            slam.radius = 3f;
            slam.delay = 1f;
            slam.damageByRank = new[] { 120f };
            slam.stunSeconds = 0.75f;
            slam.count = 1;
            slam.typeEffects = false;
            EditorUtility.SetDirty(slam);

            CreepAI ally = CreateJuggernautAlly(m);

            const float radius = 1.1f, height = 2.6f;
            GameObject go = UnitRoot("Neutral_Juggernaut", radius, height);
            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, height * 0.45f, 0f), new Vector3(2f, height * 0.9f, 1.6f), stone);
            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, height * 0.95f, 0.2f), new Vector3(1f, 0.7f, 1f), stone);
            Unit unit = ConfigureUnit(go, Team.Neutral, UnitKind.Monster, health: 3500f, radius: radius, barHeight: height + 0.6f);
            unit.sightRadius = 8f;
            ConfigureAttacker(go, damage: 90f, range: 0.8f, aps: 1f, projectileSpeed: 0f, size: 0f,
                origin: Vector3.zero, mat: null, swing: m.MeleeSlash);
            ConfigureAgent(go, radius, height, speed: 3.2f);
            var ai = go.AddComponent<NeutralAI>();
            ai.leashRange = 12f;
            ai.abilities = new[] { new NeutralAI.Ability { spell = slam, interval = 6f, triggerRange = 3f, minHeroes = 1, atSelf = true } };
            var juggernaut = go.AddComponent<Juggernaut>();
            juggernaut.allyPrefab = ally;
            juggernaut.teamGold = 100;
            juggernaut.teamXp = 100f;
            MakeNetworked(go, moving: true);
            SavePrefab(go, "Neutral_Juggernaut");
        }

        // The Juggernaut on a team's side: a slow siege unit that walks a lane, hits towers three times as hard and
        // leaves heroes alone unless they hit it.
        static CreepAI CreateJuggernautAlly(Mats m)
        {
            const float radius = 1.1f, height = 2.6f;
            GameObject go = UnitRoot("Juggernaut_Ally", radius, height);
            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, height * 0.45f, 0f), new Vector3(2f, height * 0.9f, 1.6f), m.Blue);
            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, height * 0.95f, 0.2f), new Vector3(1f, 0.7f, 1f), m.Blue);
            Unit unit = ConfigureUnit(go, Team.Blue, UnitKind.Creep, health: 3000f, radius: radius, barHeight: height + 0.6f);
            unit.sightRadius = CreepSight;
            unit.goldBounty = 60;
            unit.xpBounty = 60f;
            ConfigureAttacker(go, damage: 60f, range: 0.8f, aps: 0.8f, projectileSpeed: 0f, size: 0f,
                origin: Vector3.zero, mat: null, swing: m.MeleeSlash);
            ConfigureAgent(go, radius, height, speed: 2.8f);
            go.AddComponent<StructureDamage>().multiplier = 3f;
            var ai = go.AddComponent<CreepAI>();
            ai.aggroRange = 6f;
            ai.ignoresHeroes = true;
            var colors = go.AddComponent<TeamColors>();
            colors.blue = m.Blue;
            colors.red = m.Red;
            MakeNetworked(go, moving: true);
            return SavePrefab(go, "Juggernaut_Ally").GetComponent<CreepAI>();
        }

        static void CreateObjectiveSpawner(LayoutSpec spec)
        {
            if (spec.Objectives.Count == 0) return;
            var spawner = new GameObject("Objectives").AddComponent<ObjectiveSpawner>();
            spawner.spots = spec.Objectives.Select(o =>
            {
                var kind = ObjectiveKinds[o.Kind];
                return new ObjectiveSpawner.Spot
                {
                    displayName = kind.Name,
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/{kind.Prefab}.prefab"),
                    position = o.Position,
                    yaw = Flat(o.Position).sqrMagnitude > 0.01f ? Quaternion.LookRotation(-Flat(o.Position)).eulerAngles.y : 0f,
                    firstSpawn = ObjectiveTime(kind.First, first: true),
                    respawn = ObjectiveTime(kind.Respawn, first: false),
                };
            }).ToArray();
        }
    }
}
