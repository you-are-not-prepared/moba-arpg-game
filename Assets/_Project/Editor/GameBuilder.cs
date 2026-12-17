using System.Collections.Generic;
using System.IO;
using System.Linq;
using Moba.Abilities;
using Moba.Items;
using Moba.Net;
using Moba.UI;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

namespace Moba.EditorTools
{
    // Generates the whole game from code: shared assets (materials, items, creeps, heroes), one scene per map
    // layout (each with a baked NavMesh), the frontend scene (start screen + champion select) and the build list.
    // Re-running overwrites the generated assets, so tweak layouts and heroes here rather than by hand.
    public static partial class GameBuilder
    {
        const string Root = "Assets/_Project";
        const string MaterialsDir = Root + "/Materials";
        const string PrefabsDir = Root + "/Prefabs";
        const string ScenesDir = Root + "/Scenes";
        const string UiDir = Root + "/UI";
        const string ItemsDir = Root + "/Items";
        const string HeroesDir = Root + "/Heroes";
        const string PanelSettingsPath = UiDir + "/HudPanelSettings.asset";
        const string FrontendScenePath = ScenesDir + "/" + MatchSettings.FrontendScene + ".unity";
        const string LayoutCatalogPath = ScenesDir + "/MapLayoutCatalog.asset";
        const string ItemCatalogPath = ItemsDir + "/ItemCatalog.asset";
        const string RosterPath = HeroesDir + "/HeroRoster.asset";

        const float LaneHalfWidth = 5f;
        const float BaseRadius = 13f;
        const float MapHalfSize = 70f;

        // Vision radii (fog of war), already including the +20% bump over the original 12 / 7.5 / 10 / 12.
        const float HeroSight = 14.4f;
        const float CreepSight = 9f;
        const float TowerSight = 12f;
        const float CoreSight = 14.4f;

        // TEMPORARY for testing: every item, spell and mod costs 1g. Set to false to restore the real prices below.
        const bool TestPrices = true;
        static int Price(int realCost) => TestPrices ? 1 : realCost;

        // TEMPORARY for testing: colour inventory tiles by kind (items orange, spells blue, mods green).
        // Set to false to restore each asset's own colour below.
        const bool TestKindColors = true;
        static readonly Color TestItemColor = new(1f, 0.55f, 0.1f);
        static readonly Color TestSpellColor = new(0.2f, 0.45f, 0.95f);
        static readonly Color TestModColor = new(0.25f, 0.75f, 0.3f);

        class Mats
        {
            public Material Stone, Blue, Red, BluePad, RedPad, Marker, AttackMarker, RangeIndicator, Fire, Explosion, Arrow,
                ShieldWall, ShieldFlash, HasteAura, StormAura, MeleeSlash, FrostWarning, FrostField, Grove,
                Lightning, StormCloud;
        }

        // ---------- Map layouts ----------

        class Decor
        {
            public string Name;
            public Vector3 Center;
            public float Radius;
            public Color Color;
        }

        class LayoutSpec
        {
            public string Id, Name, Description;
            public Vector3 BlueCore, RedCore;
            public List<LanePath> Lanes = new();
            public Color Ground, Lane;
            public List<Decor> Decor = new();
            // Terrain (GameBuilder.Terrain.cs): walls from data, or a cave (solid rock with the lanes, Carve lines and
            // bases carved out); river and path strips; brush; jungle camps; lighting.
            public List<WallLine> Walls = new();
            public bool Cave;
            public List<WallLine> Carve = new();
            // Cracked walls (Breach): neutral units heroes can break, each standing in a gap of the walls.
            public List<WallLine> Cracked = new();
            // Ground colour patches walls may stand on (Breach's city paving).
            public List<Floor> Floors = new();
            // Tidewater's lagoon: water cut out of the ground, islets, bridges and sandbars (GameBuilder.Tidewater.cs).
            public Lagoon Lagoon;
            // Skyreach's floating islands and wind currents (GameBuilder.Skyreach.cs): the only ground there is.
            public SkyIslands Sky;
            // Gloamwood's night and lanterns (GameBuilder.Gloamwood.cs).
            public NightSpec Night;
            // Ironpass's railway, from Blue's end to Red's (GameBuilder.Ironpass.cs).
            public Vector3[] Rails;
            // Clockwork's gates (GameBuilder.Clockwork.cs).
            public List<GateSpec> Gates = new();
            public Color WallTop = new(0.5f, 0.48f, 0.43f), WallSide = new(0.38f, 0.36f, 0.33f);
            public List<Strip> Strips = new();
            public List<BrushSpot> Brush = new();
            public Color BrushColor = new(0.3f, 0.56f, 0.22f);
            public List<Vector3> Camps = new();
            public MapLighting Light = new();
            public PropTheme Props; // trees, rocks, crystals... made in code (GameBuilder.Props.cs)
            // Map objectives (GameBuilder.Objectives.cs), each in a clearing added to Decor.
            public List<ObjectiveSpot> Objectives = new();
            public string SceneName => $"Map_{char.ToUpperInvariant(Id[0])}{Id.Substring(1)}";
        }

        static LanePath Lane(string name, params Vector3[] points) => new() { name = name, points = points };

        static Vector3 P(float x, float z) => new(x, 0f, z);

        static List<LayoutSpec> Layouts() => new()
        {
            new LayoutSpec
            {
                Id = "classic", Name = "Classic", Props = PropTheme.Forest,
                Description = "Three lanes, a river running corner to corner through every objective, and walled jungle " +
                              "rooms between the lanes. Two towers per lane per team; losing any lane's inner tower exposes the core.",
                BlueCore = P(-48, -48), RedCore = P(48, 48),
                Lanes =
                {
                    Lane("Top", P(-48, -48), P(-58, -30), P(-58, 50), P(-50, 58), P(30, 58), P(48, 48)),
                    Lane("Mid", P(-48, -48), P(48, 48)),
                    Lane("Bot", P(-48, -48), P(-30, -58), P(50, -58), P(58, -50), P(58, 30), P(48, 48)),
                },
                Ground = new Color(0.22f, 0.36f, 0.2f), Lane = new Color(0.62f, 0.52f, 0.36f),
                // Designed for one team's top jungle, then mirrored across mid and through the centre.
                Walls = Walls4(MirrorDiagonal, PointFlip,
                    Line(P(-40, -24), P(-26, -10)), Line(P(-53, 4), P(-40, 2)), Line(P(-29, 0), P(-21, -5)),
                    Line(P(-47, 27), P(-40, 20)), Line(P(-17, 8), P(-11, 1))),
                Strips = { new Strip { Name = "River", Points = Line(P(-66, 66), P(66, -66)), Width = 8f, Color = new Color(0.22f, 0.43f, 0.55f) } },
                Brush = Brush4(MirrorDiagonal, PointFlip, (-48, -20, 3.5f), (-34, 2, 3f), (-16, 17, 3.5f), (-31, 33, 3.5f)),
                Camps = Points4(MirrorDiagonal, PointFlip, P(-42, -9), P(-34, 15)),
                Light = new MapLighting
                {
                    Sun = new Color(1f, 0.94f, 0.84f), SunIntensity = 1.3f, SunAngles = new Vector3(50f, -40f, 0f),
                    Sky = new Color(0.55f, 0.62f, 0.75f), Equator = new Color(0.46f, 0.48f, 0.44f), GroundLight = new Color(0.3f, 0.28f, 0.22f),
                    Contrast = 10f, Saturation = 12f,
                },
                Decor =
                {
                    Pit("Pit_Juggernaut", P(24, -24), 7f), Pit("Pit_Guardian", P(-24, 24), 8f),
                    Pit("Pit_ShrineTop", P(-40, 40), 6f), Pit("Pit_ShrineBot", P(40, -40), 6f),
                    Pit("Pit_ShardTop", P(-10, 10), 3f), Pit("Pit_ShardBot", P(10, -10), 3f),
                },
                Objectives =
                {
                    new ObjectiveSpot { Kind = "shard", Position = P(-10, 10) },
                    new ObjectiveSpot { Kind = "shard", Position = P(10, -10) },
                    new ObjectiveSpot { Kind = "shrine", Position = P(-40, 40) },
                    new ObjectiveSpot { Kind = "shrine", Position = P(40, -40) },
                    new ObjectiveSpot { Kind = "juggernaut", Position = P(24, -24) },
                    new ObjectiveSpot { Kind = "guardian", Position = P(-24, 24) },
                },
            },
            new LayoutSpec
            {
                Id = "zones", Name = "Zones", Props = PropTheme.Zones,
                Description = "Two lanes bending through four zones (Ember, Grove, Frost, Storm), and a middle path from each " +
                              "base to the Guardian. Each zone's shrine gives the team holding it the zone's buff.",
                BlueCore = P(-55, 0), RedCore = P(55, 0),
                Lanes =
                {
                    Lane("North", P(-55, 0), P(-40, 22), P(-18, 30), P(0, 16), P(18, 30), P(40, 22), P(55, 0)),
                    Lane("South", P(-55, 0), P(-40, -22), P(-18, -30), P(0, -16), P(18, -30), P(40, -22), P(55, 0)),
                },
                Ground = new Color(0.24f, 0.33f, 0.24f), Lane = new Color(0.6f, 0.53f, 0.4f),
                // Designed for Blue's north quarter, then mirrored north-south and Blue-Red.
                Walls = Walls4(MirrorZ, MirrorX,
                    Line(P(-40, 8), P(-27, 6)), Line(P(-21, 12), P(-14, 7)), Line(P(-62, 34), P(-50, 44)),
                    Line(P(-44, 56), P(-30, 52), P(-20, 56)), Line(P(-14, 46), P(-8, 54))),
                Strips = ZonesPaths(),
                Brush = Brush4(MirrorZ, MirrorX, (-31, 15, 3.5f), (-14, 22, 3f), (-38, 46, 3.5f), (-10, 62, 3f)),
                Camps = Points4(MirrorZ, MirrorX, P(-43, 41)),
                WallTop = new Color(0.47f, 0.46f, 0.44f), WallSide = new Color(0.36f, 0.35f, 0.34f),
                Light = new MapLighting
                {
                    Sun = new Color(1f, 0.97f, 0.92f), SunIntensity = 1.15f,
                    Lamps =
                    {
                        new Lamp { Position = P(-28, -32), Color = new Color(1f, 0.5f, 0.25f), Range = 20f, Intensity = 1.5f },
                        new Lamp { Position = P(-28, 32), Color = new Color(0.45f, 1f, 0.5f), Range = 20f, Intensity = 1.2f },
                        new Lamp { Position = P(28, -32), Color = new Color(0.6f, 0.85f, 1f), Range = 20f, Intensity = 1.5f },
                        new Lamp { Position = P(28, 32), Color = new Color(0.7f, 0.5f, 1f), Range = 20f, Intensity = 1.5f },
                    },
                },
                Decor =
                {
                    new Decor { Name = "Zone_Grove", Center = P(-28, 32), Radius = 13f, Color = new Color(0.22f, 0.42f, 0.36f) },
                    new Decor { Name = "Zone_Storm", Center = P(28, 32), Radius = 13f, Color = new Color(0.3f, 0.3f, 0.48f) },
                    new Decor { Name = "Zone_Ember", Center = P(-28, -32), Radius = 13f, Color = new Color(0.46f, 0.3f, 0.2f) },
                    new Decor { Name = "Zone_Frost", Center = P(28, -32), Radius = 13f, Color = new Color(0.36f, 0.44f, 0.5f) },
                    new Decor { Name = "Centre", Center = P(0, 0), Radius = 11f, Color = new Color(0.42f, 0.4f, 0.36f) },
                },
                Objectives =
                {
                    new ObjectiveSpot { Kind = "shard", Position = P(0, 42) },
                    new ObjectiveSpot { Kind = "shard", Position = P(0, -42) },
                    new ObjectiveSpot { Kind = "shrine_ember", Position = P(-28, -32) },
                    new ObjectiveSpot { Kind = "shrine_grove", Position = P(-28, 32) },
                    new ObjectiveSpot { Kind = "shrine_frost", Position = P(28, -32) },
                    new ObjectiveSpot { Kind = "shrine_storm", Position = P(28, 32) },
                    new ObjectiveSpot { Kind = "guardian", Position = P(0, 0) },
                },
            },
            new LayoutSpec
            {
                Id = "delve", Name = "Delve", Props = PropTheme.Cave,
                Description = "One lane down a mine shaft to the deep core and back up the other side, carved out of solid " +
                              "rock. Side chambers hold the shards and the Reliquary; back tunnels lead from each base to it.",
                BlueCore = P(-50, 50), RedCore = P(50, 50),
                Lanes =
                {
                    Lane("Shaft", P(-50, 50), P(-32, 26), P(-44, -4), P(-14, -44), P(0, -52),
                        P(14, -44), P(44, -4), P(32, 26), P(50, 50)),
                },
                // A lit floor between dark rock.
                Ground = new Color(0.27f, 0.25f, 0.24f), Lane = new Color(0.46f, 0.39f, 0.32f),
                Cave = true,
                Carve =
                {
                    // Tunnels: to the shard alcoves, from the shaft to the Reliquary, and a back way from each base to it.
                    new WallLine { Points = Line(P(-32, -20), P(-24, -14)), Width = 6f },
                    new WallLine { Points = Line(P(32, -20), P(24, -14)), Width = 6f },
                    new WallLine { Points = Line(P(-36, 14), P(-7, 9)), Width = 6f },
                    new WallLine { Points = Line(P(36, 14), P(7, 9)), Width = 6f },
                    new WallLine { Points = Line(P(-40, 36), P(-22, 44), P(-6, 36), P(-2, 15)), Width = 6f },
                    new WallLine { Points = Line(P(40, 36), P(22, 44), P(6, 36), P(2, 15)), Width = 6f },
                    // Chambers: the deep core, the Juggernaut's den, the shard alcoves, the Reliquary.
                    new WallLine { Points = Line(P(0, -52)), Width = 24f },
                    new WallLine { Points = Line(P(0, -63)), Width = 13f },
                    new WallLine { Points = Line(P(-24, -14)), Width = 9f },
                    new WallLine { Points = Line(P(24, -14)), Width = 9f },
                    new WallLine { Points = Line(P(0, 8)), Width = 16f },
                },
                WallTop = new Color(0.13f, 0.12f, 0.13f), WallSide = new Color(0.3f, 0.26f, 0.23f),
                Light = new MapLighting
                {
                    Sun = new Color(0.55f, 0.62f, 0.85f), SunIntensity = 0.3f,
                    Sky = new Color(0.27f, 0.27f, 0.34f), Equator = new Color(0.21f, 0.2f, 0.23f), GroundLight = new Color(0.12f, 0.11f, 0.1f),
                    Exposure = 0.5f, Bloom = 0.8f, Vignette = 0.25f,
                    Lamps = DelveLamps(),
                },
                Decor =
                {
                    new Decor { Name = "DeepCore", Center = P(0, -52), Radius = 12f, Color = new Color(0.3f, 0.26f, 0.34f) },
                    Pit("Pit_Juggernaut", P(0, -63), 6f),
                    Pit("Pit_Reliquary", P(0, 8), 7f),
                    Pit("Pit_ShardLeft", P(-24, -14), 3.5f), Pit("Pit_ShardRight", P(24, -14), 3.5f),
                },
                Objectives =
                {
                    new ObjectiveSpot { Kind = "shard", Position = P(-24, -14) },
                    new ObjectiveSpot { Kind = "shard", Position = P(24, -14) },
                    new ObjectiveSpot { Kind = "shrine", Position = P(0, -52) },
                    new ObjectiveSpot { Kind = "juggernaut", Position = P(0, -63) },
                    new ObjectiveSpot { Kind = "reliquary", Position = P(0, 8) },
                },
            },
            BreachLayout(),
            TidewaterLayout(),
            SkyreachLayout(),
            FrontierLayout(),
            GloamwoodLayout(),
            IronpassLayout(),
            ClockworkLayout(),
        };

        // ---------- Heroes ----------

        class HeroSpec
        {
            public string Id, Name, Title, Glyph, Description;
            public Color Color;
            public float Health, Damage, Range, AttacksPerSecond, Speed, Mana;
            public string PassiveName, PassiveDescription;
            public int ExtraProjectiles;
            public float CooldownMultiplier = 1f, ItemStatMultiplier = 1f;
            public float HealthPerLevelBonus, MoveSpeedMultiplier = 1f, IsolationDamageBonus, IsolationRadius = 7f;
            public float TailwindSpeed, TailwindDuration = 2f;
            public int HeatMaxStacks;
            public float HeatAttackSpeed = 0.04f, HeatBurstDamage = 50f;
            public System.Func<Mats, Material> PassiveMaterial;
            public float SpellSlow, SpellSlowSeconds = 1.5f, SlowedDamageBonus, AllyHealFraction;
            public int ChargeEvery, ChargeJumps = 1;
            // Permafrost: Chill stacks to freeze (0 = none).
            public int ChillFreezeAt;
            // Bulwark (share of allies' damage taken), Ambush (seconds unseen), Hunter's Mark (attacks per mark), Echo
            // (share of spell damage repeated). 0 = none.
            public float BulwarkShare, AmbushUnseenSeconds, EchoFraction;
            // Cauterize: share of the hero's burn damage healed back (Oren). 0 = none.
            public float CauterizeFraction;
            public int MarkAttacks;
            // Round-2 heroes' passives (components with their own numbers).
            public HeroPassiveKind Passive;
            public bool Melee;
            // Fire, Frost, Nature, Lightning, Physical, Air (see Aff); the highest is the base damage type.
            public float[] Resistances = new float[DamageTypes.Count];
            // Main, secondary, highlight.
            public Color[] SpellColors;
            // Starts in Q (GameBuilder.Kits).
            public System.Func<Mats, AbilityDefinition> Signature;
            // Three paths, one per ultimate (GameBuilder.Ascension).
            public System.Func<Mats, AscensionTree> Ascension;
        }

        // Resistances in DamageTypes.All order, as percentages: Res(25, -20, 0, 10, -10, 5) = Fire +25%, Frost -20%...
        static float[] Res(float fire, float frost, float nature, float lightning, float physical, float air) =>
            new[] { fire / 100f, frost / 100f, nature / 100f, lightning / 100f, physical / 100f, air / 100f };

        static Color[] Colors(Color main, Color secondary, Color highlight) => new[] { main, secondary, highlight };

        static Color Rgb(float r, float g, float b) => new(r, g, b);

        // The first ten (game#47), then the heroes of content round 2 (game#104, GameBuilder.HeroesRound2).
        static List<HeroSpec> Heroes()
        {
            List<HeroSpec> heroes = FirstHeroes();
            heroes.AddRange(RoundTwoHeroes());
            heroes.AddRange(RoundTwoWallHeroes());
            heroes.AddRange(RoundTwoShapeHeroes());
            return heroes;
        }

        static List<HeroSpec> FirstHeroes() => new()
        {
            new HeroSpec
            {
                Id = "kael", Name = "Kael", Ascension = KaelAscension, Title = "Ranger", Glyph = "K", Color = new Color(0.35f, 0.78f, 0.45f),
                Description = "A marksman who marks his prey from long range, showing it to his team and hitting it harder.",
                Health = 560f, Damage = 32f, Range = 6.5f, AttacksPerSecond = 1.25f, Speed = 6.6f, Mana = 300f,
                PassiveName = "Hunter's Mark", PassiveDescription = "Every 3rd attack and every spell hit on a hero marks it for 4s: your team sees it through fog and brush, and it takes 12% more damage from you.",
                MarkAttacks = 3,
                Resistances = Res(-5, -5, 15, -10, 25, 5), SpellColors = Colors(Rgb(0.33f, 0.6f, 0.22f), Rgb(0.62f, 0.85f, 0.4f), Rgb(0.66f, 0.68f, 0.72f)),
                Signature = m => PiercingShot(m),
            },
            new HeroSpec
            {
                Id = "vesh", Name = "Vesh", Ascension = VeshAscension, Title = "Chronomancer", Glyph = "V", Color = new Color(0.65f, 0.45f, 0.95f),
                Description = "A mage whose spells strike twice: every hit echoes a moment later.",
                Health = 570f, Damage = 27f, Range = 5.5f, AttacksPerSecond = 1.1f, Speed = 6.5f, Mana = 400f,
                PassiveName = "Echo", PassiveDescription = "1.5s after one of your spells hits, an echo hits the same target again for 30% of the damage (without its slows or stuns).",
                EchoFraction = 0.3f,
                Resistances = Res(5, 5, -10, 25, -5, 10), SpellColors = Colors(Rgb(0.55f, 0.35f, 0.95f), Rgb(0.8f, 0.65f, 1f), Rgb(0.88f, 0.92f, 1f)),
                Signature = m => ChronoBolt(m),
            },
            new HeroSpec
            {
                Id = "brann", Name = "Brann", Ascension = BrannAscension, Title = "Artificer", Glyph = "B", Color = new Color(0.85f, 0.55f, 0.25f),
                Description = "Artillery who gets more out of every item and every mod, and holds ground with turrets.",
                Health = 600f, Damage = 30f, Range = 5.5f, AttacksPerSecond = 1.1f, Speed = 6.4f, Mana = 320f,
                PassiveName = "Masterwork Gear", PassiveDescription = "Items give 10% more stats.",
                ItemStatMultiplier = 1.1f,
                Resistances = Res(25, -20, 0, 10, 5, -10), SpellColors = Colors(Rgb(1f, 0.55f, 0.15f), Rgb(0.85f, 0.65f, 0.3f), Rgb(0.7f, 0.2f, 0.1f)),
                Signature = m => DeployTurret(m),
            },
            new HeroSpec
            {
                Id = "torvald", Name = "Torvald", Ascension = TorvaldAscension, Title = "Bulwark", Glyph = "T", Color = new Color(0.55f, 0.68f, 0.85f),
                Description = "A melee tank who shields his team: he takes part of every hit his allies take, and walls off enemy projectiles.",
                Health = 740f, Damage = 30f, Range = 1f, AttacksPerSecond = 0.95f, Speed = 6.3f, Mana = 300f, Melee = true,
                PassiveName = "Bulwark", PassiveDescription = "Allied heroes within 5m of you take 15% less damage; you take that 15% instead (through your own resistances).",
                BulwarkShare = 0.15f,
                Resistances = Res(-10, 10, 5, -10, 25, -5), SpellColors = Colors(Rgb(0.55f, 0.68f, 0.85f), Rgb(0.82f, 0.85f, 0.9f), Rgb(0.95f, 0.8f, 0.35f)),
                Signature = m => ShieldBash(m),
            },
            new HeroSpec
            {
                Id = "nyx", Name = "Nyx", Ascension = NyxAscension, Title = "Stalker", Glyph = "N", Color = new Color(0.85f, 0.25f, 0.4f),
                Description = "A melee assassin who waits unseen, then strikes out of the fog with a silencing ambush.",
                Health = 590f, Damage = 36f, Range = 1f, AttacksPerSecond = 1.2f, Speed = 6.8f, Mana = 300f, Melee = true,
                PassiveName = "Ambush", PassiveDescription = "When no enemy has seen you for 2s (fog, brush, stealth), your next attack or spell hit deals 35% more and silences the target for 1s.",
                AmbushUnseenSeconds = 2f,
                Resistances = Res(0, -5, 10, -10, 25, 10), SpellColors = Colors(Rgb(0.85f, 0.2f, 0.35f), Rgb(0.32f, 0.1f, 0.2f), Rgb(1f, 0.55f, 0.65f)),
                Signature = m => Pounce(m),
            },
            new HeroSpec
            {
                Id = "thessa", Name = "Thessa", Ascension = ThessaAscension, Title = "Windrunner", Glyph = "Th", Color = new Color(0.4f, 0.85f, 0.8f),
                Description = "A melee skirmisher who dashes through fights, faster with every spell she casts; her ultimate turns a fight into a spell storm.",
                Health = 610f, Damage = 34f, Range = 1f, AttacksPerSecond = 1.25f, Speed = 6.8f, Mana = 320f, Melee = true,
                PassiveName = "Tailwind", PassiveDescription = "Each spell you cast gives 25% movement speed for 2s (casting again refreshes it).",
                TailwindSpeed = 0.25f, TailwindDuration = 2f,
                Resistances = Res(-10, 5, 5, 15, -10, 25), SpellColors = Colors(Rgb(0.4f, 0.85f, 0.8f), Rgb(0.8f, 0.97f, 0.95f), Rgb(0.7f, 0.75f, 0.78f)),
                Signature = m => GaleStep(m),
            },
            new HeroSpec
            {
                Id = "oren", Name = "Oren", Ascension = OrenAscension, Title = "Ember Duelist", Glyph = "O", Color = new Color(1f, 0.45f, 0.2f),
                Description = "A melee bruiser who dives onto a target, sticks to it, and burns hotter the longer the fight lasts.",
                Health = 640f, Damage = 33f, Range = 1f, AttacksPerSecond = 1.05f, Speed = 6.6f, Mana = 300f, Melee = true,
                PassiveName = "Kindled Blade", PassiveDescription = "Each attack builds Heat (up to 5, +3% attack speed each). At 5, your next attack bursts for 50 fire damage around the target and burns. Cauterize: your burns heal you for 40% of their damage.",
                HeatMaxStacks = 5, HeatAttackSpeed = 0.03f, HeatBurstDamage = 50f, PassiveMaterial = m => m.Explosion,
                CauterizeFraction = 0.4f,
                Resistances = Res(25, -20, -5, 5, 10, -10), SpellColors = Colors(Rgb(0.9f, 0.25f, 0.15f), Rgb(1f, 0.55f, 0.15f), Rgb(1f, 0.82f, 0.3f)),
                Signature = m => SearingStrike(m),
            },
            new HeroSpec
            {
                Id = "ilsa", Name = "Ilsa", Ascension = IlsaAscension, Title = "Frostwarden", Glyph = "I", Color = new Color(0.55f, 0.8f, 1f),
                Description = "A melee tank who chills everything she hits until it freezes solid, holding enemies in place for her team.",
                Health = 700f, Damage = 30f, Range = 1f, AttacksPerSecond = 1f, Speed = 6.4f, Mana = 320f, Melee = true,
                PassiveName = "Permafrost", PassiveDescription = "Your attacks and spell hits add Chill: each stack slows by 6% for 3s. At 5 Chill the enemy freezes for 1s, then can't be chilled for 4s.",
                ChillFreezeAt = 5,
                Resistances = Res(-20, 25, 5, 0, -5, 10), SpellColors = Colors(Rgb(0.15f, 0.45f, 0.95f), Rgb(0.45f, 0.8f, 1f), Rgb(0.95f, 0.98f, 1f)),
                Signature = m => FrozenStrike(m),
            },
            new HeroSpec
            {
                Id = "maela", Name = "Maela", Ascension = MaelaAscension, Title = "Grovekeeper", Glyph = "M", Color = new Color(0.45f, 0.8f, 0.35f),
                Description = "A support who heals her allies with every spell she lands, and can save one from death.",
                Health = 600f, Damage = 27f, Range = 5.5f, AttacksPerSecond = 1.1f, Speed = 6.5f, Mana = 420f,
                PassiveName = "Verdant Bond", PassiveDescription = "Your spell hits heal the nearest allied hero (within 8m) for 15% of the damage dealt.",
                AllyHealFraction = 0.15f,
                Resistances = Res(-15, -5, 25, -10, 0, 10), SpellColors = Colors(Rgb(0.35f, 0.75f, 0.25f), Rgb(0.65f, 0.9f, 0.4f), Rgb(1f, 0.8f, 0.9f)),
                Signature = m => MendingSeed(m),
            },
            new HeroSpec
            {
                Id = "corvin", Name = "Corvin", Ascension = CorvinAscension, Title = "Stormcaller", Glyph = "C", Color = new Color(0.65f, 0.45f, 1f),
                Description = "A ranged caster wrapped in storm orbs, whose spells crackle with lightning: the more he casts, the more it strikes.",
                Health = 550f, Damage = 27f, Range = 6f, AttacksPerSecond = 1.1f, Speed = 6.5f, Mana = 380f,
                PassiveName = "Static Charge", PassiveDescription = "Every 4th spell you cast is charged: its first hit jumps to 1 more enemy within 5m for 50% damage.",
                ChargeEvery = 4, ChargeJumps = 1, PassiveMaterial = m => m.Lightning,
                Resistances = Res(0, -5, -15, 25, -10, 15), SpellColors = Colors(Rgb(0.6f, 0.35f, 1f), Rgb(0.65f, 0.85f, 1f), Rgb(0.95f, 0.95f, 1f)),
                Signature = m => StormOrbs(m),
            },
        };

        static AbilityDefinition SkybreakerArrow(Mats m)
        {
            var spell = LoadOrCreate<ProjectileSpell>($"{HeroesDir}/Ult_SkybreakerArrow.asset");
            spell.displayName = "Skybreaker Arrow";
            spell.damageType = DamageType.Physical;
            spell.description = "Looses a huge arrow that flies across the map, piercing and stunning every enemy it passes (longer on a marked hero).";
            spell.cost = 0;
            spell.glyph = "SA";
            spell.color = new Color(0.35f, 0.78f, 0.45f);
            spell.tags = SpellTags.Projectile;
            spell.targeting = AbilityTargeting.Point;
            spell.range = 0f;
            spell.cooldownByRank = new[] { 60f, 50f, 40f };
            spell.manaCostByRank = new[] { 100f };
            spell.baseDamage = 200f;
            spell.damagePerRank = 100f;
            spell.explosionRadius = 0f;
            spell.pierce = true;
            spell.stunDuration = 1.5f;
            spell.markedStunBonus = 0.5f;
            spell.projectileSpeed = 26f;
            spell.maxDistance = 32f;
            spell.projectileSize = 1.4f;
            spell.spreadAngle = 8f;
            spell.projectileMaterial = m.Arrow;
            spell.explosionMaterial = m.Explosion;
            EditorUtility.SetDirty(spell);
            return spell;
        }

        static AbilityDefinition Rewind()
        {
            var spell = LoadOrCreate<CooldownResetSpell>($"{HeroesDir}/Ult_Rewind.asset");
            spell.displayName = "Rewind";
            spell.damageType = DamageType.None;
            spell.description = "Instantly resets the cooldowns of your Q, W and E spells.";
            spell.cost = 0;
            spell.glyph = "RW";
            spell.color = new Color(0.65f, 0.45f, 0.95f);
            spell.targeting = AbilityTargeting.Instant;
            spell.range = 0f;
            spell.cooldownByRank = new[] { 70f, 60f, 50f };
            spell.manaCostByRank = new[] { 80f };
            EditorUtility.SetDirty(spell);
            return spell;
        }

        static AbilityDefinition AegisWall(Mats m)
        {
            var spell = LoadOrCreate<ShieldWallSpell>($"{HeroesDir}/Ult_AegisWall.asset");
            spell.displayName = "Aegis Wall";
            spell.damageType = DamageType.None;
            spell.description = "Raises a shield wall in front of you for 5 seconds that destroys every enemy projectile " +
                                "flying into it. You can move and turn; the wall stays with you. Tower shots pass through.";
            spell.cost = 0;
            spell.glyph = "AW";
            spell.color = new Color(0.55f, 0.68f, 0.85f);
            spell.targeting = AbilityTargeting.Instant;
            spell.range = 0f;
            spell.cooldownByRank = new[] { 60f, 50f, 40f };
            spell.manaCostByRank = new[] { 100f };
            spell.duration = 5f;
            spell.radius = 2.4f;
            spell.arcDegrees = 150f;
            spell.height = 2.6f;
            spell.wallMaterial = m.ShieldWall;
            spell.blockFlashMaterial = m.ShieldFlash;
            EditorUtility.SetDirty(spell);
            return spell;
        }

        static AbilityDefinition Bloodrush(Mats m)
        {
            var spell = LoadOrCreate<HasteSpell>($"{HeroesDir}/Ult_Bloodrush.asset");
            spell.displayName = "Bloodrush";
            spell.damageType = DamageType.None;
            spell.description = "For 7 seconds: 60% more movement speed and 20% more attack speed. " +
                                "Killing an enemy hero refreshes the duration.";
            spell.cost = 0;
            spell.glyph = "BR";
            spell.color = new Color(0.85f, 0.25f, 0.4f);
            spell.targeting = AbilityTargeting.Instant;
            spell.range = 0f;
            spell.cooldownByRank = new[] { 80f, 70f, 60f };
            spell.manaCostByRank = new[] { 75f };
            spell.duration = 7f;
            spell.moveSpeedBonus = 0.6f;
            spell.attackSpeedBonus = 0.2f;
            spell.refreshOnHeroKill = true;
            spell.auraMaterial = m.HasteAura;
            EditorUtility.SetDirty(spell);
            return spell;
        }

        static AbilityDefinition BlazingLeap(Mats m)
        {
            var spell = LoadOrCreate<LeapSpell>($"{HeroesDir}/Ult_BlazingLeap.asset");
            spell.displayName = "Blazing Leap";
            spell.damageType = DamageType.Fire;
            spell.description = "Leap to a point, burning enemies where you land. Your attacks burn for 5s afterwards.";
            spell.cost = 0;
            spell.glyph = "BL";
            spell.color = new Color(1f, 0.45f, 0.2f);
            spell.targeting = AbilityTargeting.Point;
            spell.range = 6f;
            spell.areaRadius = 3f;
            spell.cooldownByRank = new[] { 70f, 60f, 50f };
            spell.manaCostByRank = new[] { 100f };
            spell.damageByRank = new[] { 150f, 225f, 300f };
            spell.landingRadius = 3f;
            spell.burnFraction = 0.3f;
            spell.burnSeconds = 3f;
            spell.bladesSeconds = 5f;
            spell.bladesBurnPerSecond = 15f;
            spell.landingMaterial = m.Explosion;
            EditorUtility.SetDirty(spell);
            return spell;
        }

        static AbilityDefinition GlacialPrison(Mats m)
        {
            var spell = LoadOrCreate<ZoneSpell>($"{HeroesDir}/Ult_GlacialPrison.asset");
            spell.displayName = "Glacial Prison";
            spell.damageType = DamageType.Frost;
            spell.description = "Mark an area: after a moment, enemies inside are frozen, and the ice slows anyone in it for 3s.";
            spell.cost = 0;
            spell.glyph = "GP";
            spell.color = new Color(0.55f, 0.8f, 1f);
            spell.targeting = AbilityTargeting.Point;
            spell.range = 9f;
            spell.radius = 3.5f;
            spell.areaRadius = 3.5f;
            spell.delay = 0.75f;
            spell.durationByRank = new[] { 3f };
            spell.freezeByRank = new[] { 1.5f, 1.75f, 2f };
            spell.enemySlow = 0.3f;
            spell.enemyDamagePerSecond = 0f;
            spell.allyHealByRank = new[] { 0f };
            spell.allyMoveSpeed = 0f;
            spell.cooldownByRank = new[] { 90f, 80f, 70f };
            spell.manaCostByRank = new[] { 100f };
            spell.warningMaterial = m.FrostWarning;
            spell.zoneMaterial = m.FrostField;
            EditorUtility.SetDirty(spell);
            return spell;
        }

        static AbilityDefinition Sanctuary(Mats m)
        {
            var spell = LoadOrCreate<ZoneSpell>($"{HeroesDir}/Ult_Sanctuary.asset");
            spell.displayName = "Sanctuary";
            spell.damageType = DamageType.Nature;
            spell.description = "Grow a grove for 6s: allies inside heal and move faster, enemies inside are slowed.";
            spell.cost = 0;
            spell.glyph = "SN";
            spell.color = new Color(0.45f, 0.8f, 0.35f);
            spell.targeting = AbilityTargeting.Point;
            spell.range = 8f;
            spell.radius = 5f;
            spell.areaRadius = 5f;
            spell.delay = 0f;
            spell.durationByRank = new[] { 6f };
            spell.freezeByRank = new[] { 0f };
            spell.enemySlow = 0.2f;
            spell.enemyDamagePerSecond = 0f;
            spell.allyHealByRank = new[] { 0.04f, 0.05f, 0.06f };
            spell.allyMoveSpeed = 0.2f;
            spell.cooldownByRank = new[] { 100f, 90f, 80f };
            spell.manaCostByRank = new[] { 120f };
            spell.warningMaterial = null;
            spell.zoneMaterial = m.Grove;
            EditorUtility.SetDirty(spell);
            return spell;
        }

        static AbilityDefinition Thunderhead(Mats m)
        {
            var spell = LoadOrCreate<StormCloudSpell>($"{HeroesDir}/Ult_Thunderhead.asset");
            spell.displayName = "Thunderhead";
            spell.damageType = DamageType.Lightning;
            spell.description = "A storm cloud follows you for 6s, striking a nearby enemy every half second (heroes first).";
            spell.cost = 0;
            spell.glyph = "TH";
            spell.color = new Color(0.65f, 0.45f, 1f);
            spell.targeting = AbilityTargeting.Instant;
            spell.range = 0f;
            spell.cooldownByRank = new[] { 80f, 70f, 60f };
            spell.manaCostByRank = new[] { 100f };
            spell.durationByRank = new[] { 6f };
            spell.interval = 0.5f;
            spell.radius = 6f;
            spell.damageByRank = new[] { 60f, 90f, 120f };
            spell.cloudMaterial = m.StormCloud;
            spell.boltMaterial = m.Lightning;
            EditorUtility.SetDirty(spell);
            return spell;
        }

        static AbilityDefinition EyeOfTheStorm(Mats m)
        {
            var spell = LoadOrCreate<SpellStormSpell>($"{HeroesDir}/Ult_EyeOfTheStorm.asset");
            spell.displayName = "Eye of the Storm";
            spell.damageType = DamageType.None;
            spell.description = "For a few seconds your spells cost no mana and their cooldowns are 50% shorter.";
            spell.cost = 0;
            spell.glyph = "ES";
            spell.color = new Color(0.4f, 0.85f, 0.8f);
            spell.targeting = AbilityTargeting.Instant;
            spell.range = 0f;
            spell.cooldownByRank = new[] { 80f, 70f, 60f };
            spell.manaCostByRank = new[] { 0f };
            spell.durationByRank = new[] { 6f, 7f, 8f };
            spell.cooldownReduction = 0.5f;
            spell.manaCostReduction = 1f;
            spell.auraMaterial = m.StormAura;
            EditorUtility.SetDirty(spell);
            return spell;
        }

        static AbilityDefinition OverchargedSockets()
        {
            var spell = LoadOrCreate<ExtraSocketUltimate>($"{HeroesDir}/Ult_OverchargedSockets.asset");
            spell.displayName = "Overcharged Sockets";
            spell.damageType = DamageType.None;
            spell.description = "Passive once learned: Q, W and E each get a 4th mod socket.";
            spell.cost = 0;
            spell.glyph = "OS";
            spell.color = new Color(0.85f, 0.55f, 0.25f);
            spell.targeting = AbilityTargeting.Instant;
            spell.bonusSockets = 1;
            spell.cooldownByRank = new[] { 0f };
            spell.manaCostByRank = new[] { 0f };
            EditorUtility.SetDirty(spell);
            return spell;
        }

        // ---------- Entry points ----------

        [MenuItem("MOBA/Rebuild All Scenes")]
        public static void BuildAllFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildAll();
        }

        public static void BuildAll()
        {
            foreach (string dir in new[] { MaterialsDir, PrefabsDir, ScenesDir, ItemsDir, HeroesDir })
                EnsureFolder(dir);

            // Shared assets, saved to disk first. A throwaway scene hosts the temporary objects prefab building creates.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Mats m = CreateMaterials();
            CreateSpellLooks(m);
            // Before the items: Sentry needs its ward.
            s_WardPrefab = CreateWardPrefab(m);
            CreateItems(m);
            CreateCreepPrefab("Creep_Melee", m, ranged: false);
            CreateCreepPrefab("Creep_Ranged", m, ranged: true);
            CreateObjectivePrefabs(m);
            s_TurretPrefab = CreateTurretPrefab(m);
            CreateHeroes(m);
            CreateNetworkPrefabs();
            CreatePanelSettings();

            List<LayoutSpec> specs = Layouts();
            var layoutCatalog = LoadOrCreate<MapLayoutCatalog>(LayoutCatalogPath);
            layoutCatalog.layouts = specs.Select(Info).ToList();
            EditorUtility.SetDirty(layoutCatalog);
            AssetDatabase.SaveAssets();

            // Each scene loads its assets fresh: opening a new scene unloads assets the previous one held,
            // which turns references kept from before into nulls.
            var scenePaths = new List<string> { FrontendScenePath };
            foreach (LayoutSpec spec in specs) scenePaths.Add(BuildMapScene(spec));

            // The minimap pictures exist once their scenes are built (the Codex shows them). Loaded fresh, as above.
            layoutCatalog = AssetDatabase.LoadAssetAtPath<MapLayoutCatalog>(LayoutCatalogPath);
            foreach (MapLayoutInfo info in layoutCatalog.layouts)
                info.minimap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ScenesDir}/{info.sceneName}_Minimap.png");
            EditorUtility.SetDirty(layoutCatalog);
            AssetDatabase.SaveAssets();
            BuildFrontendScene();

            // The single-lane slice scene this replaces.
            AssetDatabase.DeleteAsset($"{ScenesDir}/Lane.unity");
            AssetDatabase.DeleteAsset($"{ScenesDir}/Lane_NavMesh.asset");

            EditorBuildSettings.scenes = scenePaths.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(FrontendScenePath);
            Debug.Log($"[GameBuilder] Built {scenePaths.Count} scenes: {string.Join(", ", scenePaths.Select(Path.GetFileNameWithoutExtension))}");
        }

        // Builds one map's scene (a new map, or a change to only that one), and refreshes the catalog and the build
        // settings. The other scenes and the prefabs stay as they are, so a pull request for a map has no other scene in it.
        public static void BuildMap(string id)
        {
            List<LayoutSpec> specs = Layouts();
            LayoutSpec spec = specs.First(s => s.Id == id);
            BuildMapScene(spec);

            var catalog = LoadOrCreate<MapLayoutCatalog>(LayoutCatalogPath);
            catalog.layouts = specs.Select(Info).ToList();
            foreach (MapLayoutInfo info in catalog.layouts)
                info.minimap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ScenesDir}/{info.sceneName}_Minimap.png");
            EditorUtility.SetDirty(catalog);
            EditorBuildSettings.scenes = new[] { FrontendScenePath }.Concat(specs.Select(s => $"{ScenesDir}/{s.SceneName}.unity"))
                .Where(File.Exists).Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(FrontendScenePath);
            Debug.Log($"[GameBuilder] Built {spec.SceneName}");
        }

        static MapLayoutInfo Info(LayoutSpec spec) => new()
        {
            id = spec.Id,
            displayName = spec.Name,
            description = spec.Description,
            sceneName = spec.SceneName,
            blueCore = spec.BlueCore,
            redCore = spec.RedCore,
            lanes = spec.Lanes.Select(l => new LanePath { name = l.name, points = l.points.ToArray() }).ToArray(),
            objectives = spec.Objectives.Select(o => new MapObjectiveSpot { kind = o.Kind, position = o.Position }).ToArray(),
            jungleCamps = spec.Camps.ToArray(),
            hasBrush = spec.Brush.Count > 0,
            crackedWalls = spec.Cracked.Count,
            hasTide = spec.Lagoon != null,
            windCurrents = spec.Sky?.Currents.Count ?? 0,
            lanterns = spec.Night?.Lanterns.Count ?? 0,
            gates = spec.Gates.Count,
        };

        // ---------- Map scenes ----------

        static string BuildMapScene(LayoutSpec spec)
        {
            string scenePath = $"{ScenesDir}/{spec.SceneName}.unity";
            string navMeshPath = $"{ScenesDir}/{spec.SceneName}_NavMesh.asset";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Mats m = CreateMaterials();
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(ItemCatalogPath);
            var roster = AssetDatabase.LoadAssetAtPath<HeroRoster>(RosterPath);
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            var melee = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/Creep_Melee.prefab").GetComponent<CreepAI>();
            var ranged = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/Creep_Ranged.prefab").GetComponent<CreepAI>();
            if (catalog == null || roster == null || panel == null || melee == null || ranged == null)
                Debug.LogError($"[GameBuilder] {spec.SceneName}: a shared asset failed to load; the scene will have missing references.");

            // --- Map geometry (everything under Map is baked into the NavMesh) ---
            var map = new GameObject("Map");
            // Tidewater's ground is a mesh with the lagoon cut out, Skyreach's only its islands (BuildLagoon and BuildSky,
            // inside BuildTerrain).
            if (spec.Lagoon == null && spec.Sky == null)
                Primitive(PrimitiveType.Plane, "Ground", map.transform, Vector3.zero, new Vector3(MapHalfSize / 5f, 1f, MapHalfSize / 5f),
                    Mat($"Ground_{spec.Id}", spec.Ground)).isStatic = true;
            BuildFloors(spec, map.transform);
            BuildLanes(spec, map.transform, Mat($"Lane_{spec.Id}", spec.Lane));
            foreach (Decor d in spec.Decor)
                // Ground layers, bottom to top: strips (river, paths) 3mm, decor (zones, pits) 6mm, lanes 10mm, base pads.
                Visual(PrimitiveType.Cylinder, map.transform, d.Center + Vector3.up * 0.003f,
                    new Vector3(d.Radius * 2f, 0.003f, d.Radius * 2f), Mat($"Decor_{d.Name}", d.Color)).name = d.Name;
            Visual(PrimitiveType.Cylinder, map.transform, spec.BlueCore + Vector3.up * 0.01f,
                new Vector3(BaseRadius * 2f, 0.01f, BaseRadius * 2f), m.BluePad).name = "BluePad";
            Visual(PrimitiveType.Cylinder, map.transform, spec.RedCore + Vector3.up * 0.01f,
                new Vector3(BaseRadius * 2f, 0.01f, BaseRadius * 2f), m.RedPad).name = "RedPad";
            Transform[] terrain = BuildTerrain(spec, map.transform, Camera.main);

            var surface = map.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.RenderMeshes;

            // --- Structures: two towers per lane per team; any lane's inner tower falling exposes the core ---
            var structures = new GameObject("Structures").transform;
            Unit blueCore = CreateCore("Core_Blue", Team.Blue, spec.BlueCore, structures, m);
            Unit redCore = CreateCore("Core_Red", Team.Red, spec.RedCore, structures, m);
            var blueInners = new List<Unit>();
            var redInners = new List<Unit>();
            foreach (LanePath lane in spec.Lanes)
            {
                Unit blueOuter = CreateTower($"Tower_Blue_{lane.name}_Outer", Team.Blue, PointAlong(lane.points, 0.33f), structures, m);
                Unit blueInner = CreateTower($"Tower_Blue_{lane.name}_Inner", Team.Blue, PointAlong(lane.points, 0.17f), structures, m);
                blueInner.protectedBy = new[] { blueOuter };
                blueInners.Add(blueInner);
                Unit redOuter = CreateTower($"Tower_Red_{lane.name}_Outer", Team.Red, PointAlong(lane.points, 0.67f), structures, m);
                Unit redInner = CreateTower($"Tower_Red_{lane.name}_Inner", Team.Red, PointAlong(lane.points, 0.83f), structures, m);
                redInner.protectedBy = new[] { redOuter };
                redInners.Add(redInner);
            }
            blueCore.protectedBy = blueInners.ToArray();
            redCore.protectedBy = redInners.ToArray();
            var cracked = new GameObject("CrackedWalls").transform;
            CreateCrackedWalls(spec, cracked);
            CreateNight(spec);
            CreateRailway(spec);
            var gates = new GameObject("Gates").transform;
            CreateGates(spec, gates);
            CreateSnowfall(spec);

            // --- Creep spawners: one per lane per team ---
            CreepSpawner playerSpawner = null;
            foreach (LanePath lane in spec.Lanes)
            {
                Vector3[] forward = lane.points;
                Vector3[] backward = lane.points.Reverse().ToArray();
                CreepSpawner blue = CreateSpawner($"Spawner_Blue_{lane.name}", Team.Blue, forward, m.Blue, melee, ranged);
                CreateSpawner($"Spawner_Red_{lane.name}", Team.Red, backward, m.Red, melee, ranged);
                if (playerSpawner == null || lane.name == "Mid") playerSpawner = blue;
            }

            // --- Hero spawn (the hero itself is spawned at runtime by MatchBootstrap) ---
            Vector3 outward = Flat(spec.BlueCore).normalized;
            var heroSpawn = new GameObject("HeroSpawn").transform;
            heroSpawn.SetPositionAndRotation(spec.BlueCore + outward * 6f, Quaternion.LookRotation(-outward));

            // --- Shops (buy/sell only inside the base) ---
            Shop blueShop = CreateShop("Shop_Blue", Team.Blue, spec.BlueCore, catalog, m.Blue, m);
            Shop redShop = CreateShop("Shop_Red", Team.Red, spec.RedCore, catalog, m.Red, m);

            // --- Game, layout, fog, HUD ---
            var game = new GameObject("Game").AddComponent<GameManager>();
            game.gameObject.AddComponent<NetworkObject>();
            game.gameObject.AddComponent<NetworkMatch>();
            game.playerSpawner = playerSpawner;
            game.playerShop = blueShop;
            game.gameObject.AddComponent<MapLayout>().info = Info(spec);

            CreateObjectiveSpawner(spec);
            CreateFogOfWar(terrain.Concat(new[] { structures, cracked, gates, blueShop.transform, redShop.transform }).ToArray());

            var hudGo = new GameObject("HUD");
            var document = hudGo.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UiDir + "/Hud.uxml");
            hudGo.AddComponent<Hud>();

            var optionsGo = new GameObject("OptionsMenu");
            var optionsDocument = optionsGo.AddComponent<UIDocument>();
            optionsDocument.panelSettings = panel;
            optionsDocument.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UiDir + "/OptionsMenu.uxml");
            optionsDocument.sortingOrder = 10f;
            optionsGo.AddComponent<OptionsMenu>();

            // --- Camera ---
            Camera mainCam = Camera.main;
            mainCam.gameObject.AddComponent<CinemachineBrain>();
            mainCam.farClipPlane = 300f;

            var rig = new GameObject("CameraRig").AddComponent<MobaCamera>();
            rig.transform.position = heroSpawn.position;
            rig.boundsMin = new Vector2(-MapHalfSize + 5f, -MapHalfSize + 5f);
            rig.boundsMax = new Vector2(MapHalfSize - 5f, MapHalfSize - 5f);

            var vcam = new GameObject("CM MobaCamera").AddComponent<CinemachineCamera>();
            Vector3 offset = new(0f, 22f, -13f);
            vcam.transform.SetPositionAndRotation(rig.transform.position + offset, Quaternion.LookRotation(-offset));
            vcam.Follow = rig.transform;
            LensSettings lens = LensSettings.Default;
            lens.FieldOfView = 40f;
            lens.FarClipPlane = 300f;
            vcam.Lens = lens;
            var follow = vcam.gameObject.AddComponent<CinemachineFollow>();
            follow.FollowOffset = offset;
            follow.TrackerSettings.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace;
            follow.TrackerSettings.PositionDamping = Vector3.zero;
            rig.follow = follow;
            game.cameraRig = rig;

            var bootstrap = new GameObject("MatchBootstrap").AddComponent<MatchBootstrap>();
            bootstrap.roster = roster;
            bootstrap.heroSpawn = heroSpawn;
            bootstrap.game = game;
            bootstrap.cameraRig = rig;

            // --- Save, bake, save again ---
            EditorSceneManager.SaveScene(scene, scenePath);
            surface.BuildNavMesh();
            AssetDatabase.DeleteAsset(navMeshPath);
            AssetDatabase.CreateAsset(surface.navMeshData, navMeshPath);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            FixSceneNetworkIds(scenePath);
            return scenePath;
        }

        static void BuildLanes(LayoutSpec spec, Transform parent, Material mat)
        {
            var lanes = new GameObject("Lanes").transform;
            lanes.SetParent(parent, false);
            foreach (LanePath lane in spec.Lanes)
            {
                Vector3[] pts = lane.points;
                for (int i = 0; i < pts.Length - 1; i++)
                {
                    Vector3 a = pts[i], b = pts[i + 1];
                    GameObject strip = Primitive(PrimitiveType.Cube, $"{lane.name}_{i}", lanes, (a + b) * 0.5f + Vector3.up * 0.005f,
                        new Vector3(LaneHalfWidth * 2f, 0.01f, Vector3.Distance(a, b)), mat);
                    strip.transform.rotation = Quaternion.LookRotation(b - a);
                    strip.isStatic = true;
                }
                // Round joints so bends don't show gaps.
                for (int i = 1; i < pts.Length - 1; i++)
                    Visual(PrimitiveType.Cylinder, lanes, pts[i] + Vector3.up * 0.005f,
                        new Vector3(LaneHalfWidth * 2f, 0.005f, LaneHalfWidth * 2f), mat).name = $"{lane.name}_joint_{i}";
            }
        }

        static float DistanceToLanes(LayoutSpec spec, Vector3 p)
        {
            float best = float.MaxValue;
            foreach (LanePath lane in spec.Lanes)
                for (int i = 0; i < lane.points.Length - 1; i++)
                    best = Mathf.Min(best, DistanceToSegment(p, lane.points[i], lane.points[i + 1]));
            return best;
        }

        static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = Flat(b - a), ap = Flat(p - a);
            float t = Mathf.Clamp01(Vector3.Dot(ap, ab) / Mathf.Max(ab.sqrMagnitude, 0.0001f));
            return (ap - ab * t).magnitude;
        }

        // Point at fraction t (0..1) of a polyline's length.
        static Vector3 PointAlong(Vector3[] pts, float t)
        {
            float total = 0f;
            for (int i = 0; i < pts.Length - 1; i++) total += Vector3.Distance(pts[i], pts[i + 1]);
            return PointAtDistance(pts, total * t, out _);
        }

        static Vector3 PointAtDistance(Vector3[] pts, float distance, out int segment)
        {
            for (int i = 0; i < pts.Length - 1; i++)
            {
                float len = Vector3.Distance(pts[i], pts[i + 1]);
                if (distance <= len)
                {
                    segment = i;
                    return Vector3.Lerp(pts[i], pts[i + 1], len > 0f ? distance / len : 0f);
                }
                distance -= len;
            }
            segment = pts.Length - 2;
            return pts[^1];
        }

        static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        // ---------- Frontend ----------

        static void BuildFrontendScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var roster = AssetDatabase.LoadAssetAtPath<HeroRoster>(RosterPath);
            var layouts = AssetDatabase.LoadAssetAtPath<MapLayoutCatalog>(LayoutCatalogPath);
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (roster == null || layouts == null || panel == null)
                Debug.LogError("[GameBuilder] Frontend: a shared asset failed to load; the scene will have missing references.");

            Camera cam = Camera.main;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.047f, 0.059f, 0.086f);

            var go = new GameObject("Frontend");
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UiDir + "/Frontend.uxml");
            var frontend = go.AddComponent<FrontendController>();
            frontend.roster = roster;
            frontend.layouts = layouts;
            frontend.items = AssetDatabase.LoadAssetAtPath<ItemCatalog>(ItemCatalogPath);

            EditorSceneManager.SaveScene(scene, FrontendScenePath);
        }

        // ---------- Prefabs ----------

        static HeroRoster CreateHeroes(Mats m)
        {
            RemoveOldKitSpells();
            var roster = LoadOrCreate<HeroRoster>(RosterPath);
            roster.heroes = new List<HeroDefinition>();
            foreach (HeroSpec spec in Heroes())
            {
                var def = LoadOrCreate<HeroDefinition>($"{HeroesDir}/Hero_{spec.Name}.asset");
                def.id = spec.Id;
                def.displayName = spec.Name;
                def.title = spec.Title;
                def.description = spec.Description;
                def.color = spec.Color;
                def.glyph = spec.Glyph;
                def.passiveName = spec.PassiveName;
                def.passiveDescription = spec.PassiveDescription;
                def.extraProjectiles = spec.ExtraProjectiles;
                def.cooldownMultiplier = spec.CooldownMultiplier;
                def.itemStatMultiplier = spec.ItemStatMultiplier;
                def.healthPerLevelBonus = spec.HealthPerLevelBonus;
                def.moveSpeedMultiplier = spec.MoveSpeedMultiplier;
                def.isolationDamageBonus = spec.IsolationDamageBonus;
                def.isolationRadius = spec.IsolationRadius;
                def.tailwindSpeed = spec.TailwindSpeed;
                def.tailwindDuration = spec.TailwindDuration;
                def.heatMaxStacks = spec.HeatMaxStacks;
                def.heatAttackSpeed = spec.HeatAttackSpeed;
                def.heatBurstDamage = spec.HeatBurstDamage;
                def.passiveEffectMaterial = spec.PassiveMaterial?.Invoke(m);
                def.spellSlow = spec.SpellSlow;
                def.spellSlowSeconds = spec.SpellSlowSeconds;
                def.slowedDamageBonus = spec.SlowedDamageBonus;
                def.allyHealFraction = spec.AllyHealFraction;
                def.chargeEvery = spec.ChargeEvery;
                def.chargeJumps = spec.ChargeJumps;
                def.chillFreezeAt = spec.ChillFreezeAt;
                def.bulwarkShare = spec.BulwarkShare;
                def.ambushUnseenSeconds = spec.AmbushUnseenSeconds;
                def.markAttacks = spec.MarkAttacks;
                def.echoFraction = spec.EchoFraction;
                def.cauterizeFraction = spec.CauterizeFraction;
                def.passiveKind = spec.Passive;
                def.resistances = spec.Resistances;
                def.spellColors = spec.SpellColors ?? Colors(spec.Color, spec.Color, Color.white);
                def.signature = spec.Signature?.Invoke(m);
                def.ascension = spec.Ascension?.Invoke(m) ?? new AscensionTree();
                def.prefab = CreateHeroPrefab(spec, m);
                EditorUtility.SetDirty(def);
                roster.heroes.Add(def);
            }
            EditorUtility.SetDirty(roster);
            return roster;
        }

        static HeroController CreateHeroPrefab(HeroSpec spec, Mats m)
        {
            Material body = Mat($"Hero_{spec.Name}", spec.Color);
            GameObject go = UnitRoot($"Hero_{spec.Name}", radius: 0.5f, height: 2f);
            Visual(PrimitiveType.Capsule, go.transform, new Vector3(0f, 1f, 0f), new Vector3(1f, 1f, 1f), body);
            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.4f, 0.45f), new Vector3(0.3f, 0.2f, 0.3f), m.Stone);

            Unit unit = ConfigureUnit(go, Team.Blue, UnitKind.Hero, health: spec.Health, radius: 0.5f, barHeight: 2.6f);
            unit.sightRadius = HeroSight;
            unit.goldBounty = 300;
            unit.xpBounty = 200f;
            ConfigureAttacker(go, damage: spec.Damage, range: spec.Range, aps: spec.AttacksPerSecond,
                projectileSpeed: spec.Melee ? 0f : 28f, size: 0.35f, origin: new Vector3(0f, 1.4f, 0.5f), mat: body, swing: m.MeleeSlash);
            ConfigureAgent(go, radius: 0.5f, height: 2f, speed: spec.Speed);
            // No turn rate: instant facing plus near-instant velocity changes.
            go.GetComponent<NavMeshAgent>().acceleration = 1000f;
            go.AddComponent<InstantTurn>();
            go.AddComponent<Inventory>();
            var abilities = go.AddComponent<AbilityCaster>();
            abilities.maxMana = spec.Mana;
            abilities.manaRegenPerSecond = 2f;
            go.AddComponent<HeroProgression>();
            var hero = go.AddComponent<HeroController>();
            hero.moveMarkerMaterial = m.Marker;
            hero.attackMoveMarkerMaterial = m.AttackMarker;
            hero.rangeIndicatorMaterial = m.RangeIndicator;

            MakeNetworked(go, moving: true);
            go.AddComponent<NetworkHero>();

            return SavePrefab(go, $"Hero_{spec.Name}").GetComponent<HeroController>();
        }

        static CreepAI CreateCreepPrefab(string name, Mats m, bool ranged)
        {
            float radius = ranged ? 0.35f : 0.4f;
            float height = ranged ? 1f : 1.2f;
            GameObject go = UnitRoot(name, radius, height);
            Visual(ranged ? PrimitiveType.Cylinder : PrimitiveType.Capsule, go.transform,
                new Vector3(0f, height * 0.5f, 0f), new Vector3(radius * 2f, height * 0.5f, radius * 2f), m.Blue);

            Unit unit = ConfigureUnit(go, Team.Blue, UnitKind.Creep, health: ranged ? 80f : 130f, radius: radius, barHeight: height + 0.5f);
            unit.sightRadius = CreepSight;
            unit.goldBounty = ranged ? 14 : 21;
            unit.xpBounty = ranged ? 30f : 60f;
            if (ranged)
                ConfigureAttacker(go, damage: 16f, range: 5f, aps: 0.8f, projectileSpeed: 18f, size: 0.2f,
                    origin: new Vector3(0f, height, 0.3f), mat: m.Blue);
            else
                ConfigureAttacker(go, damage: 12f, range: 0.6f, aps: 1f, projectileSpeed: 0f, size: 0f,
                    origin: Vector3.zero, mat: null, swing: m.MeleeSlash);
            ConfigureAgent(go, radius, height, speed: 3.5f);
            var ai = go.AddComponent<CreepAI>();
            ai.aggroRange = 6f;
            var colors = go.AddComponent<TeamColors>();
            colors.blue = m.Blue;
            colors.red = m.Red;
            MakeNetworked(go, moving: true);

            return SavePrefab(go, name).GetComponent<CreepAI>();
        }

        // Brann's turret (Deploy Turret): a summon the server spawns at runtime, so a network prefab.
        static Turret s_TurretPrefab;
        static SentryWard s_WardPrefab;

        // Sentry's ward: a small post with an eye, 2 hits of health, sight 7 m, never auto-targeted.
        static SentryWard CreateWardPrefab(Mats m)
        {
            const float radius = 0.3f, height = 0.9f;
            GameObject go = UnitRoot("Summon_Ward", radius, height);
            GameObject post = Visual(PrimitiveType.Cylinder, go.transform, new Vector3(0f, height * 0.4f, 0f),
                new Vector3(0.18f, height * 0.4f, 0.18f), m.Blue);
            Visual(PrimitiveType.Sphere, go.transform, new Vector3(0f, height * 0.9f, 0f), Vector3.one * 0.32f, m.Lightning);
            Unit unit = ConfigureUnit(go, Team.Blue, UnitKind.Summon, health: 2f, radius: radius, barHeight: height + 0.3f);
            unit.sightRadius = 7f;
            unit.goldBounty = 10;
            unit.xpBounty = 0f;
            unit.ignoredByAutoTarget = true;
            var colors = go.AddComponent<TeamColors>();
            colors.blue = m.Blue;
            colors.red = m.Red;
            colors.only = new[] { post.GetComponent<Renderer>() };
            go.AddComponent<SentryWard>().hits = 2;
            MakeNetworked(go, moving: false);
            return SavePrefab(go, "Summon_Ward").GetComponent<SentryWard>();
        }

        static Turret CreateTurretPrefab(Mats m)
        {
            const float radius = 0.45f, height = 1.1f;
            GameObject go = UnitRoot("Summon_Turret", radius, height);
            GameObject body = Visual(PrimitiveType.Capsule, go.transform, new Vector3(0f, height * 0.5f, 0f),
                new Vector3(radius * 2f, height * 0.5f, radius * 2f), m.Blue);
            GameObject barrel = Visual(PrimitiveType.Cylinder, go.transform, new Vector3(0f, height * 0.8f, 0.4f),
                new Vector3(0.2f, 0.3f, 0.2f), m.Fire);
            barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            Unit unit = ConfigureUnit(go, Team.Blue, UnitKind.Summon, health: 300f, radius: radius, barHeight: height + 0.5f);
            unit.sightRadius = 6f;
            unit.goldBounty = 15;
            unit.xpBounty = 20f;
            ConfigureAttacker(go, damage: 25f, range: 6f, aps: 1f, projectileSpeed: 20f, size: 0.25f,
                origin: new Vector3(0f, height * 0.8f, 0.7f), mat: m.Fire);
            var colors = go.AddComponent<TeamColors>();
            colors.blue = m.Blue;
            colors.red = m.Red;
            colors.only = new[] { body.GetComponent<Renderer>() };
            go.AddComponent<Turret>();
            MakeNetworked(go, moving: false);
            return SavePrefab(go, "Summon_Turret").GetComponent<Turret>();
        }

        // ---------- Scene objects ----------

        static Unit CreateTower(string name, Team team, Vector3 pos, Transform parent, Mats m)
        {
            const float radius = 1.2f, height = 5f;
            GameObject go = UnitRoot(name, radius, height);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            Visual(PrimitiveType.Cylinder, go.transform, new Vector3(0f, height * 0.5f, 0f),
                new Vector3(radius * 2f, height * 0.5f, radius * 2f), m.Stone);
            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, height + 0.4f, 0f), new Vector3(1.6f, 0.8f, 1.6f),
                team == Team.Blue ? m.Blue : m.Red);

            Unit unit = ConfigureUnit(go, team, UnitKind.Tower, health: 1500f, radius: radius, barHeight: height + 1.6f);
            unit.sightRadius = TowerSight;
            unit.goldBounty = 150;
            unit.xpBounty = 100f;
            Attacker attacker = ConfigureAttacker(go, damage: 85f, range: 7.5f, aps: 0.9f, projectileSpeed: 22f, size: 0.45f,
                origin: new Vector3(0f, height + 0.4f, 0f), mat: team == Team.Blue ? m.Blue : m.Red);
            attacker.faceTarget = false;
            go.AddComponent<TowerAI>();
            AddObstacle(go, radius, height);
            MakeNetworked(go, moving: false);
            return unit;
        }

        static Unit CreateCore(string name, Team team, Vector3 pos, Transform parent, Mats m)
        {
            const float radius = 2.5f, height = 4f;
            GameObject go = UnitRoot(name, radius, height);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.2f, 0f), new Vector3(3.4f, 2.4f, 3.4f), m.Stone)
                .transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            Visual(PrimitiveType.Sphere, go.transform, new Vector3(0f, 3.2f, 0f), Vector3.one * 2f,
                team == Team.Blue ? m.Blue : m.Red);

            Unit unit = ConfigureUnit(go, team, UnitKind.Core, health: 2500f, radius: radius, barHeight: height + 1f);
            unit.sightRadius = CoreSight;
            AddObstacle(go, radius, height);
            MakeNetworked(go, moving: false);
            return unit;
        }

        // Creeps spawn a few metres down the lane from their core and follow it to the enemy core.
        static CreepSpawner CreateSpawner(string name, Team team, Vector3[] lane, Material teamMat, CreepAI melee, CreepAI ranged)
        {
            Vector3 start = PointAtDistance(lane, 6f, out int segment);
            Vector3[] waypoints = lane.Skip(segment + 1).ToArray();
            var spawner = new GameObject(name).AddComponent<CreepSpawner>();
            spawner.transform.SetPositionAndRotation(start, Quaternion.LookRotation(Flat(waypoints[0] - start)));
            spawner.team = team;
            spawner.teamMaterial = teamMat;
            spawner.meleePrefab = melee;
            spawner.rangedPrefab = ranged;
            spawner.lane = waypoints;
            return spawner;
        }

        // Ground overlay just above the lane/pads; tall props (rocks, structures, shops) are dimmed instead.
        static FogOfWar CreateFogOfWar(Transform[] tintRoots)
        {
            var fog = new GameObject("FogOfWar").AddComponent<FogOfWar>();
            fog.worldMin = new Vector2(-MapHalfSize, -MapHalfSize);
            fog.worldMax = new Vector2(MapHalfSize, MapHalfSize);
            // One texel per metre, like the sight grid (MapTerrain), so fog stops where walls are.
            fog.resolution = (int)(MapHalfSize * 2f);
            fog.tintRoots = tintRoots;

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "FogOverlay";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(fog.transform, false);
            quad.transform.SetPositionAndRotation(new Vector3(0f, 0.12f, 0f), Quaternion.Euler(90f, 0f, 0f));
            quad.transform.localScale = new Vector3(MapHalfSize * 2f, MapHalfSize * 2f, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = FogMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false; // FogOfWar enables it at runtime, so the scene isn't fogged while editing
            fog.overlay = renderer;
            return fog;
        }

        static Material FogMaterial()
        {
            string path = $"{MaterialsDir}/FogOverlay.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Moba/FogOverlay"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = Shader.Find("Moba/FogOverlay");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // Shop range is centred on the base; the stall is decoration (no colliders, so it never blocks clicks).
        static Shop CreateShop(string name, Team team, Vector3 basePos, ItemCatalog catalog, Material teamMat, Mats m)
        {
            Vector3 outward = Flat(basePos).normalized;
            Vector3 side = new(-outward.z, 0f, outward.x);
            Vector3 stallPos = basePos + side * 7f;

            var shop = new GameObject(name).AddComponent<Shop>();
            shop.transform.position = basePos;
            shop.team = team;
            shop.catalog = catalog;
            shop.radius = BaseRadius + 1f;

            var stall = new GameObject("Stall").transform;
            stall.SetParent(shop.transform, false);
            stall.position = stallPos;
            stall.rotation = Quaternion.LookRotation(basePos - stallPos);
            Visual(PrimitiveType.Cube, stall, new Vector3(0f, 0.5f, 0f), new Vector3(2.6f, 1f, 1.2f), m.Stone);
            Visual(PrimitiveType.Cube, stall, new Vector3(-1.1f, 1.4f, -0.4f), new Vector3(0.15f, 1.8f, 0.15f), m.Stone);
            Visual(PrimitiveType.Cube, stall, new Vector3(1.1f, 1.4f, -0.4f), new Vector3(0.15f, 1.8f, 0.15f), m.Stone);
            Visual(PrimitiveType.Cube, stall, new Vector3(0f, 2.4f, 0f), new Vector3(3f, 0.25f, 1.8f), teamMat);
            Visual(PrimitiveType.Sphere, stall, new Vector3(0f, 1.25f, 0.1f), new Vector3(0.6f, 0.5f, 0.6f), m.Explosion);
            return shop;
        }

        // ---------- Items, spells, mods ----------

        // Placeholder catalog: AD items, one spell and three mods. Re-running keeps asset GUIDs (assets are updated in place).
        static ItemCatalog CreateItems(Mats m)
        {
            var items = new List<InventoryItem>
            {
                Item("IronBlade", "Iron Blade", 350, 10f, "IB", new Color(0.55f, 0.6f, 0.68f),
                    "A plain, dependable blade."),
                Item("WarPick", "War Pick", 875, 25f, "WP", new Color(0.62f, 0.45f, 0.3f),
                    "Heavy head, heavier hits."),
                Item("Greatsword", "Greatsword", 1300, 40f, "GS", new Color(0.35f, 0.45f, 0.75f),
                    "Two hands, no regrets."),
                Item("Executioner", "Executioner", 3000, 70f, "EX", new Color(0.75f, 0.25f, 0.25f),
                    "The finishing blow, sharpened."),
            };

            // Then the shop spells (GameBuilder.ShopSpells.cs) and the mods (GameBuilder.Mods.cs).
            items.AddRange(ShopSpells(m));
            items.AddRange(ShopMods());

            var catalog = LoadOrCreate<ItemCatalog>(ItemCatalogPath);
            catalog.items = items;
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        static ItemDefinition Item(string id, string displayName, int cost, float attackDamage, string glyph, Color color,
            string description)
        {
            var item = LoadOrCreate<ItemDefinition>($"{ItemsDir}/{id}.asset");
            item.displayName = displayName;
            item.cost = Price(cost);
            item.attackDamage = attackDamage;
            item.glyph = glyph;
            item.color = TestKindColors ? TestItemColor : color;
            item.description = description;
            EditorUtility.SetDirty(item);
            return item;
        }

        // The tinted materials adaptive spells are drawn with (SpellLook loads them from Resources).
        static void CreateSpellLooks(Mats m)
        {
            EnsureFolder(ResourcesDir);
            var library = LoadOrCreate<SpellLookLibrary>($"{ResourcesDir}/{SpellLookLibrary.ResourcePath}.asset");
            library.glow = m.Fire;
            library.lines = m.Lightning;
            library.ring = m.FrostWarning;
            library.slash = m.MeleeSlash;
            library.shield = m.ShieldWall;
            EditorUtility.SetDirty(library);
        }

        // Adaptive shop spells: a blank slate that takes the caster's base damage type, name and look.
        static T Adaptive<T>(string id, string name, string description, int cost, string glyph, string[] names,
            string[] glyphs) where T : AbilityDefinition
        {
            var spell = LoadOrCreate<T>($"{ItemsDir}/{id}.asset");
            spell.displayName = name;
            spell.description = description;
            spell.cost = Price(cost);
            spell.glyph = glyph;
            spell.color = TestKindColors ? TestSpellColor : new Color(0.55f, 0.6f, 0.7f);
            spell.adaptive = true;
            spell.damageType = DamageType.None;
            spell.typeNames = names;
            spell.typeGlyphs = glyphs;
            return spell;
        }

        // Fire, Frost, Nature, Lightning, Physical, Air.
        static string[] PerType(string fire, string frost, string nature, string lightning, string physical, string air) =>
            new[] { fire, frost, nature, lightning, physical, air };

        // ---------- Helpers ----------

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static GameObject UnitRoot(string name, float radius, float height)
        {
            var go = new GameObject(name);
            var col = go.AddComponent<CapsuleCollider>();
            col.radius = radius;
            col.height = height;
            col.center = new Vector3(0f, height * 0.5f, 0f);
            return go;
        }

        static GameObject Visual(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = type.ToString();
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static Unit ConfigureUnit(GameObject go, Team team, UnitKind kind, float health, float radius, float barHeight)
        {
            var unit = go.AddComponent<Unit>();
            unit.team = team;
            unit.kind = kind;
            unit.maxHealth = health;
            unit.radius = radius;
            unit.barHeight = barHeight;
            unit.destroyOnDeath = kind != UnitKind.Hero;
            return unit;
        }

        // `swing`: the melee swing arc (melee attackers only).
        static Attacker ConfigureAttacker(GameObject go, float damage, float range, float aps, float projectileSpeed,
            float size, Vector3 origin, Material mat, Material swing = null)
        {
            var a = go.AddComponent<Attacker>();
            a.meleeSwingMaterial = projectileSpeed <= 0f ? swing : null;
            a.damage = damage;
            a.range = range;
            a.attacksPerSecond = aps;
            a.projectileSpeed = projectileSpeed;
            a.projectileSize = size;
            a.projectileOrigin = origin;
            a.projectileMaterial = mat;
            return a;
        }

        static void ConfigureAgent(GameObject go, float radius, float height, float speed)
        {
            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = radius;
            agent.height = height;
            agent.baseOffset = 0f;
            agent.speed = speed;
            agent.acceleration = 40f;
            agent.angularSpeed = 900f;
            agent.stoppingDistance = 0.1f;
        }

        static void AddObstacle(GameObject go, float radius, float height)
        {
            var obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Capsule;
            obstacle.radius = radius;
            obstacle.height = height;
            obstacle.center = new Vector3(0f, height * 0.5f, 0f);
            obstacle.carving = true;
        }

        static GameObject SavePrefab(GameObject go, string name)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabsDir}/{name}.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        static Mats CreateMaterials() => new()
        {
            Stone = Mat("Stone", new Color(0.72f, 0.72f, 0.7f)),
            Blue = Mat("Team_Blue", new Color(0.2f, 0.45f, 1f)),
            Red = Mat("Team_Red", new Color(0.95f, 0.25f, 0.2f)),
            BluePad = Mat("Pad_Blue", new Color(0.2f, 0.27f, 0.42f)),
            RedPad = Mat("Pad_Red", new Color(0.42f, 0.22f, 0.2f)),
            Marker = Mat("MoveMarker", new Color(0.3f, 1f, 0.4f)),
            AttackMarker = Mat("AttackMoveMarker", new Color(1f, 0.3f, 0.25f)),
            Fire = EmissiveMat("Fire", new Color(1f, 0.45f, 0.1f), 2.5f),
            Explosion = EmissiveMat("FireExplosion", new Color(1f, 0.6f, 0.15f), 1.5f),
            Arrow = EmissiveMat("Arrow", new Color(0.5f, 1f, 0.6f), 2f),
            RangeIndicator = UnlitVertexColorMat("RangeIndicator"),
            ShieldWall = ShaderMat("ShieldWall", "Moba/ShieldWall"),
            ShieldFlash = EmissiveMat("ShieldFlash", new Color(0.6f, 0.85f, 1f), 2f),
            HasteAura = ShaderMat("HasteAura", "Moba/GroundRing", new Color(1f, 0.25f, 0.35f, 1f)),
            StormAura = ShaderMat("StormAura", "Moba/GroundRing", new Color(0.35f, 0.95f, 0.9f, 1f)),
            FrostWarning = ShaderMat("FrostWarning", "Moba/GroundRing", new Color(0.85f, 0.95f, 1f, 0.6f)),
            FrostField = ShaderMat("FrostField", "Moba/GroundRing", new Color(0.4f, 0.75f, 1f, 1f)),
            Grove = ShaderMat("Grove", "Moba/GroundRing", new Color(0.45f, 1f, 0.4f, 1f)),
            Lightning = UnlitVertexColorMat("Lightning"),
            StormCloud = Mat("StormCloud", new Color(0.22f, 0.2f, 0.3f)),
            MeleeSlash = ShaderMat("MeleeSlash", "Moba/MeleeSlash", new Color(1f, 0.95f, 0.8f, 0.9f)),
        };

        // A material on one of the project's own shaders; `color` (if given) sets its _Color.
        static Material ShaderMat(string name, string shaderName, Color? color = null)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            Shader shader = Shader.Find(shaderName);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            if (color.HasValue) mat.SetColor("_Color", color.Value);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // Line renderers tint through vertex colour, which the Lit shader ignores.
        static Material UnlitVertexColorMat(string name)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static PanelSettings CreatePanelSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(settings, PanelSettingsPath);
            }
            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(UiDir + "/MobaTheme.tss");
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0.5f;
            EditorUtility.SetDirty(settings);
            return settings;
        }

        static Material EmissiveMat(string name, Color color, float intensity)
        {
            Material mat = Mat(name, color);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * intensity);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material Mat(string name, Color color)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
