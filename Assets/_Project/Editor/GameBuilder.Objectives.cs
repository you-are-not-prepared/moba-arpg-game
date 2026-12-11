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
            ["reliquary"] = ("Reliquary", "Neutral_Reliquary", 300f, 360f),
            ["guardian"] = ("Guardian", "Neutral_Guardian", 480f, 360f),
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

            CreateGuardian(m, stone);
            CreateReliquary(m, stone);
        }

        // The Guardian: the map's boss. Cleave (a wound-up cone on its target), Shockwave (when 2+ heroes are near it:
        // damage and a push), and Enrage below 30% health.
        static void CreateGuardian(Mats m, Material stone)
        {
            var cleave = LoadOrCreate<MeleeSpell>($"{NeutralsDir}/Ability_GuardianCleave.asset");
            cleave.displayName = "Cleave";
            cleave.targeting = AbilityTargeting.Point;
            cleave.tags = SpellTags.Melee | SpellTags.AreaOfEffect;
            cleave.damageByRank = new[] { 200f };
            cleave.lunge = false;
            cleave.reach = 6f;
            cleave.coneAngle = 90f;
            cleave.windup = 1.2f;
            cleave.typeEffects = false;
            EditorUtility.SetDirty(cleave);

            var shockwave = LoadOrCreate<BurstSpell>($"{NeutralsDir}/Ability_GuardianShockwave.asset");
            shockwave.displayName = "Shockwave";
            shockwave.targeting = AbilityTargeting.Point;
            shockwave.tags = SpellTags.AreaOfEffect;
            shockwave.radius = 8f;
            shockwave.delay = 0.6f;
            shockwave.damageByRank = new[] { 120f };
            shockwave.count = 1;
            shockwave.typeEffects = false;
            EditorUtility.SetDirty(shockwave);

            Material gold = Mat("Neutral_Gold", new Color(0.85f, 0.68f, 0.3f));
            const float radius = 1.5f, height = 3.4f;
            GameObject go = UnitRoot("Neutral_Guardian", radius, height);
            Visual(PrimitiveType.Cylinder, go.transform, new Vector3(0f, height * 0.4f, 0f), new Vector3(2.6f, height * 0.4f, 2.6f), stone);
            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, height * 0.9f, 0f), new Vector3(1.6f, 1f, 1.4f), gold);
            Visual(PrimitiveType.Cube, go.transform, new Vector3(1.6f, height * 0.6f, 0.3f), new Vector3(0.5f, 1.8f, 0.5f), gold);
            Visual(PrimitiveType.Cube, go.transform, new Vector3(-1.6f, height * 0.6f, 0.3f), new Vector3(0.5f, 1.8f, 0.5f), gold);
            Unit unit = ConfigureUnit(go, Team.Neutral, UnitKind.Monster, health: 7000f, radius: radius, barHeight: height + 0.6f);
            unit.sightRadius = 9f;
            ConfigureAttacker(go, damage: 140f, range: 1f, aps: 0.8f, projectileSpeed: 0f, size: 0f,
                origin: Vector3.zero, mat: null, swing: m.MeleeSlash);
            ConfigureAgent(go, radius, height, speed: 3f);
            var ai = go.AddComponent<NeutralAI>();
            ai.leashRange = 12f;
            ai.enrageBelow = 0.3f;
            ai.enrageAttackSpeed = 0.25f;
            ai.abilities = new[]
            {
                new NeutralAI.Ability { spell = cleave, interval = 7f, triggerRange = 5f, minHeroes = 1, atSelf = false },
                new NeutralAI.Ability { spell = shockwave, interval = 10f, triggerRange = 8f, minHeroes = 2, atSelf = true, knockback = 2f },
            };
            go.AddComponent<Guardian>();
            MakeNetworked(go, moving: true);
            SavePrefab(go, "Neutral_Guardian");
        }

        // The Reliquary: a vault (no health) that spawns three Vault Keepers around it; once they are dead, a hero
        // opens it by standing at it for 3s.
        static void CreateReliquary(Mats m, Material stone)
        {
            Material keeperMat = Mat("Neutral_Keeper", new Color(0.42f, 0.4f, 0.5f));
            GameObject melee = CreateVaultKeeper(m, keeperMat, ranged: false);
            GameObject ranged = CreateVaultKeeper(m, keeperMat, ranged: true);

            Material sealedMat = Mat("Reliquary_Sealed", new Color(0.35f, 0.3f, 0.4f));
            Material readyMat = EmissiveMat("Reliquary_Ready", new Color(1f, 0.78f, 0.3f), 2f);
            Material barMat = EmissiveMat("Reliquary_Bar", new Color(1f, 0.85f, 0.4f), 1.5f);
            var go = new GameObject("Neutral_Reliquary");
            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.5f, 0f), new Vector3(1.8f, 1f, 1.4f), stone);
            GameObject lid = Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.15f, 0f), new Vector3(1.6f, 0.3f, 1.2f), sealedMat);
            GameObject bar = Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 2.2f, 0f), new Vector3(2f, 0.15f, 0.15f), barMat);
            bar.SetActive(false);
            foreach (Collider c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var obstacle = go.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            obstacle.size = new Vector3(1.8f, 1.2f, 1.4f);
            obstacle.center = new Vector3(0f, 0.6f, 0f);
            obstacle.carving = true;
            var reliquary = go.AddComponent<Reliquary>();
            reliquary.keeperPrefabs = new[] { melee, melee, ranged };
            reliquary.keeperDistance = 3.5f;
            reliquary.openSeconds = 3f;
            reliquary.openRange = 2f;
            reliquary.radius = 1f;
            reliquary.teamGold = 150;
            reliquary.glow = lid.GetComponent<Renderer>();
            reliquary.sealedMaterial = sealedMat;
            reliquary.readyMaterial = readyMat;
            reliquary.progressBar = bar.transform;
            go.AddComponent<Unity.Netcode.NetworkObject>();
            SavePrefab(go, "Neutral_Reliquary");
        }

        static GameObject CreateVaultKeeper(Mats m, Material mat, bool ranged)
        {
            string name = ranged ? "Neutral_VaultKeeper_Ranged" : "Neutral_VaultKeeper";
            const float radius = 0.6f, height = 1.9f;
            GameObject go = UnitRoot(name, radius, height);
            Visual(PrimitiveType.Capsule, go.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(1.1f, height * 0.5f, 1.1f), mat);
            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, height * 0.85f, 0.4f), new Vector3(0.5f, 0.25f, 0.3f), m.Explosion);
            Unit unit = ConfigureUnit(go, Team.Neutral, UnitKind.Monster, health: 900f, radius: radius, barHeight: height + 0.5f);
            unit.sightRadius = 8f;
            if (ranged)
                ConfigureAttacker(go, damage: 45f, range: 6f, aps: 0.8f, projectileSpeed: 18f, size: 0.3f,
                    origin: new Vector3(0f, height, 0.3f), mat: m.Explosion);
            else
                ConfigureAttacker(go, damage: 45f, range: 0.7f, aps: 1f, projectileSpeed: 0f, size: 0f,
                    origin: Vector3.zero, mat: null, swing: m.MeleeSlash);
            ConfigureAgent(go, radius, height, speed: 3.6f);
            var ai = go.AddComponent<NeutralAI>();
            ai.leashRange = 12f;
            MakeNetworked(go, moving: true);
            return SavePrefab(go, name);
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
