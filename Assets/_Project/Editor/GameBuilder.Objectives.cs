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
        const bool TestObjectiveTimers = false;

        const string NeutralsDir = Root + "/Neutrals";

        class ObjectiveSpot
        {
            public string Kind;
            public Vector3 Position;
        }

        class ObjectiveKind
        {
            public string Name, Prefab;
            // Seconds of match time.
            public float First, Respawn;
            public string Group, SpawnBanner;
            public float WarnSeconds;
            public bool Marker, FixedWaves;
        }

        static readonly Dictionary<string, ObjectiveKind> ObjectiveKinds = new()
        {
            ["shard"] = new ObjectiveKind
            {
                Name = "Essence Shard", Prefab = "Neutral_EssenceShard", First = 60f, Respawn = 90f, Group = "Essence Shards",
                SpawnBanner = "Essence Shards have appeared", WarnSeconds = 10f, Marker = true, FixedWaves = true,
            },
            ["shrine"] = ShrineKind("Shrine", "Neutral_Shrine"),
            ["shrine_ember"] = ShrineKind("Ember Shrine", "Neutral_Shrine_Ember"),
            ["shrine_grove"] = ShrineKind("Grove Shrine", "Neutral_Shrine_Grove"),
            ["shrine_frost"] = ShrineKind("Frost Shrine", "Neutral_Shrine_Frost"),
            ["shrine_storm"] = ShrineKind("Storm Shrine", "Neutral_Shrine_Storm"),
            // Frontier's forts: like Shrines they open at 2:00 and only change hands.
            ["outpost"] = new ObjectiveKind
            {
                Name = "Outpost", Prefab = "Neutral_Outpost", First = 120f, Respawn = 300f, Group = "Outposts",
                SpawnBanner = "The Outposts are open", Marker = true,
            },
            // Ironpass's siege mortar: pushed along the railway, and back 3:00 after it was delivered.
            [WarCart.ObjectiveId] = new ObjectiveKind
            {
                Name = "War Cart", Prefab = "Neutral_WarCart", First = 180f, Respawn = 180f,
                SpawnBanner = "The War Cart is on the rails", WarnSeconds = 10f, Marker = true,
            },
            // Clockwork's levers: there from 1:30 for the rest of the match.
            [Lever.ObjectiveId] = new ObjectiveKind
            {
                Name = "Lever", Prefab = "Neutral_Lever", First = 90f, Respawn = 300f, Group = "Levers",
                SpawnBanner = "The levers can be pulled", Marker = true,
            },
            ["juggernaut"] = new ObjectiveKind { Name = "Juggernaut", Prefab = "Neutral_Juggernaut", First = 240f, Respawn = 300f },
            ["reliquary"] = new ObjectiveKind { Name = "Reliquary", Prefab = "Neutral_Reliquary", First = 300f, Respawn = 360f, Marker = true },
            ["guardian"] = new ObjectiveKind { Name = "Guardian", Prefab = "Neutral_Guardian", First = 480f, Respawn = 360f },
        };

        // Shrines open at 2:00 and never go away (they change hands), so their respawn never comes up.
        static ObjectiveKind ShrineKind(string name, string prefab) => new()
        {
            Name = name, Prefab = prefab, First = 120f, Respawn = 300f, Group = "Shrines",
            SpawnBanner = "The Shrines are open", Marker = true,
        };

        // The zone shrines on Zones: the zone's buff instead of gold and XP.
        static readonly (string Id, Color Color, TimedBuff.Stats Buff)[] ZoneShrines =
        {
            ("Ember", new Color(1f, 0.5f, 0.2f), new TimedBuff.Stats { Damage = 0.08f }),
            ("Grove", new Color(0.35f, 0.85f, 0.35f), new TimedBuff.Stats { HealthPerSecond = 4f }),
            ("Frost", new Color(0.6f, 0.85f, 1f), new TimedBuff.Stats { DamageReduction = 0.08f }),
            ("Storm", new Color(0.7f, 0.55f, 1f), new TimedBuff.Stats { MoveSpeed = 0.08f }),
        };

        static float ObjectiveTime(float real, bool first) => TestObjectiveTimers ? (first ? 20f : 30f) : real;

        // A clearing for an objective (walls keep out of decor circles).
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
            CreateShrine(m, stone, "Neutral_Shrine", new Color(0.95f, 0.76f, 0.3f), null);
            foreach ((string id, Color color, TimedBuff.Stats buff) in ZoneShrines)
                CreateShrine(m, stone, $"Neutral_Shrine_{id}", color, buff);
            CreateOutpost();
            CreateWarCart();
            CreateLever();
            CreateEssenceShard();
            CreateCampMonster(m);
        }

        // A Shrine: a stone circle (4m) with an obelisk. The circle takes the holder's colour; a bar above the
        // obelisk shows a capture in the capturing team's colour.
        static void CreateShrine(Mats m, Material stone, string name, Color crystalColor, TimedBuff.Stats? zoneBuff)
        {
            Material neutral = Mat("Shrine_Neutral", new Color(0.55f, 0.52f, 0.45f));
            Material blue = EmissiveMat("Shrine_Blue", new Color(0.3f, 0.55f, 1f), 1.2f);
            Material red = EmissiveMat("Shrine_Red", new Color(1f, 0.32f, 0.3f), 1.2f);
            Material crystal = EmissiveMat($"{name}_Crystal", crystalColor, 2f);

            var go = new GameObject(name);
            GameObject ring = Visual(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.04f, 0f), new Vector3(8f, 0.03f, 8f), neutral);
            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.1f, 0f), new Vector3(0.8f, 2.2f, 0.8f), stone);
            GameObject top = Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 2.5f, 0f), new Vector3(0.45f, 0.45f, 0.45f), crystal);
            top.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            GameObject bar = Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 3.3f, 0f), new Vector3(3f, 0.18f, 0.18f), neutral);
            bar.SetActive(false);
            var obstacle = go.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            obstacle.size = new Vector3(0.8f, 2.2f, 0.8f);
            obstacle.center = new Vector3(0f, 1.1f, 0f);
            obstacle.carving = true;

            var shrine = go.AddComponent<Shrine>();
            shrine.radius = 4f;
            shrine.captureSeconds = new[] { 8f, 6f, 5f };
            shrine.revealRadius = 12f;
            shrine.goldPerSecond = 1;
            shrine.xpPerSecond = 2f;
            shrine.zoneBuff = zoneBuff.HasValue;
            shrine.buff = zoneBuff ?? default;
            shrine.ring = ring.GetComponent<Renderer>();
            shrine.neutralMaterial = neutral;
            shrine.blueMaterial = blue;
            shrine.redMaterial = red;
            shrine.captureBar = bar.transform;
            shrine.captureBarRenderer = bar.GetComponent<Renderer>();
            go.AddComponent<Unity.Netcode.NetworkObject>();
            SavePrefab(go, name);
        }

        // An Essence Shard: a spinning crystal over a small base, coloured by its kind.
        static void CreateEssenceShard()
        {
            Material[] kinds =
            {
                EmissiveMat("Shard_Haste", new Color(0.35f, 0.95f, 0.9f), 2.5f),
                EmissiveMat("Shard_Might", new Color(1f, 0.35f, 0.2f), 2.5f),
                EmissiveMat("Shard_Renewal", new Color(0.4f, 1f, 0.4f), 2.5f),
                EmissiveMat("Shard_Aegis", new Color(0.9f, 0.92f, 1f), 2.5f),
            };
            var go = new GameObject("Neutral_EssenceShard");
            Visual(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.05f, 0f), new Vector3(1.2f, 0.05f, 1.2f),
                Mat("Shard_Base", new Color(0.35f, 0.33f, 0.38f)));
            var crystal = new GameObject("Crystal");
            crystal.transform.SetParent(go.transform, false);
            crystal.transform.localPosition = new Vector3(0f, 1f, 0f);
            GameObject gem = Visual(PrimitiveType.Cube, crystal.transform, Vector3.zero, new Vector3(0.45f, 0.75f, 0.45f), kinds[0]);
            gem.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            var shard = go.AddComponent<EssenceShard>();
            shard.crystal = crystal.transform;
            shard.kindMaterials = kinds;
            go.AddComponent<Unity.Netcode.NetworkObject>();
            SavePrefab(go, "Neutral_EssenceShard");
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
                ObjectiveKind kind = ObjectiveKinds[o.Kind];
                // Tidewater: shards wash up with each low tide and are gone when the water is back (the tide warns).
                if (o.Kind == "shard" && spec.Lagoon != null)
                    return new ObjectiveSpawner.Spot
                    {
                        id = o.Kind, displayName = kind.Name,
                        prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/{kind.Prefab}.prefab"),
                        position = o.Position,
                        firstSpawn = TideFirstLow, respawn = TidePeriod, lifetime = TideLowSeconds + TideReturnSeconds,
                        group = kind.Group, spawnBanner = "Low tide: Essence Shards have washed up", warnSeconds = 0f,
                        marker = kind.Marker, fixedWaves = true,
                    };
                // Gloamwood: shards at each nightfall (the night has its own warning), there until the next one.
                if (o.Kind == "shard" && spec.Night != null)
                    return new ObjectiveSpawner.Spot
                    {
                        id = o.Kind, displayName = kind.Name,
                        prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/{kind.Prefab}.prefab"),
                        position = o.Position,
                        firstSpawn = DaySeconds, respawn = DaySeconds + NightSeconds,
                        group = kind.Group, spawnBanner = "Night falls: Essence Shards have appeared", warnSeconds = 0f,
                        marker = kind.Marker, fixedWaves = true,
                    };
                return new ObjectiveSpawner.Spot
                {
                    id = o.Kind,
                    displayName = kind.Name,
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/{kind.Prefab}.prefab"),
                    position = o.Position,
                    yaw = Flat(o.Position).sqrMagnitude > 0.01f ? Quaternion.LookRotation(-Flat(o.Position)).eulerAngles.y : 0f,
                    firstSpawn = ObjectiveTime(kind.First, first: true),
                    respawn = ObjectiveTime(kind.Respawn, first: false),
                    group = kind.Group,
                    spawnBanner = kind.SpawnBanner,
                    warnSeconds = kind.WarnSeconds,
                    marker = kind.Marker,
                    fixedWaves = kind.FixedWaves,
                };
            }).ToArray();
        }
    }
}
