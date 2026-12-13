using System.Collections.Generic;
using Moba.Abilities;
using UnityEngine;

namespace Moba.EditorTools
{
    // Content round 2, step 2 (game#104): Mirela (ice walls), Ottar (hidden traps) and Wren (swapping places).
    public static partial class GameBuilder
    {
        static IEnumerable<HeroSpec> RoundTwoWallHeroes() => new List<HeroSpec>
        {
            new HeroSpec
            {
                Id = "mirela", Name = "Mirela", Ascension = MirelaAscension, Title = "Rimeshaper", Glyph = "Mi", Color = new Color(0.55f, 0.8f, 1f),
                Description = "An ice sculptor who reshapes the battlefield: a wall where the enemy wanted to run, a ring where they wanted to fight.",
                Health = 560f, Damage = 26f, Range = 5.5f, AttacksPerSecond = 1f, Speed = 6.4f, Mana = 400f,
                PassiveName = "Cold Front", PassiveDescription = "Enemies within 1.5m of your ice are slowed 20% and take 10% more from your spells.",
                Passive = HeroPassiveKind.ColdFront,
                Resistances = Res(-15, 25, 5, 5, -5, 10), SpellColors = Colors(Rgb(0.55f, 0.8f, 1f), Rgb(0.95f, 0.98f, 1f), Rgb(0.15f, 0.2f, 0.45f)),
                Signature = m => IceWallSignature(m),
            },
            new HeroSpec
            {
                Id = "ottar", Name = "Ottar", Ascension = OttarAscension, Title = "Snarewright", Glyph = "Ot", Color = new Color(0.35f, 0.5f, 0.25f),
                Description = "A trapper who guards a brush, a chokepoint or a retreat path while he is somewhere else.",
                Health = 580f, Damage = 30f, Range = 6f, AttacksPerSecond = 1.1f, Speed = 6.5f, Mana = 320f,
                PassiveName = "Snare Mastery", PassiveDescription = "Enemies caught in your traps are revealed to your team for 4s and take 15% more damage from you for that time.",
                Passive = HeroPassiveKind.SnareMastery,
                Resistances = Res(-5, -15, 25, 5, 0, 10), SpellColors = Colors(Rgb(0.2f, 0.4f, 0.15f), Rgb(0.45f, 0.3f, 0.15f), Rgb(0.92f, 0.88f, 0.78f)),
                Signature = m => BriarTrap(m),
            },
            new HeroSpec
            {
                Id = "wren", Name = "Wren", Ascension = WrenAscension, Title = "Wind Sage", Glyph = "W", Color = new Color(0.75f, 0.95f, 0.9f),
                Description = "A warden who moves people: she pulls an ally out of a fight, or drags an enemy into hers.",
                Health = 630f, Damage = 30f, Range = 1f, AttacksPerSecond = 1.1f, Speed = 6.7f, Mana = 340f, Melee = true,
                PassiveName = "Still Mind", PassiveDescription = "Allied heroes within 6m of you (and you) are under crowd control 20% shorter: stuns, roots, slows, taunts, silence and Chill.",
                Passive = HeroPassiveKind.StillMind,
                Resistances = Res(10, 0, 5, -5, -15, 25), SpellColors = Colors(Rgb(0.95f, 0.97f, 1f), Rgb(0.55f, 0.85f, 0.8f), Rgb(1f, 0.7f, 0.2f)),
                Signature = m => ChangingWinds(m),
            },
        };

        // ---------- Mirela ----------

        static AbilityDefinition IceWallSignature(Mats m)
        {
            var s = Signature<IceWallSpell>("IceWall", "Ice Wall", "IW", Rgb(0.55f, 0.8f, 1f),
                "Raise a wall of ice across your aim. It blocks walking for both teams for a few seconds; enemies where it rises take damage and are moved to the nearer side.",
                Ranks(14f, 13f, 12f, 11f, 10f), Ranks(60f, 62f, 64f, 66f, 68f));
            s.tags = SpellTags.AreaOfEffect | SpellTags.Duration;
            s.targeting = AbilityTargeting.Point;
            s.range = 8f;
            s.shape = IceWallShape.Wall;
            s.damageByRank = Ranks(50f, 70f, 90f, 110f, 130f);
            s.secondsByRank = Ranks(2.5f, 2.75f, 3f, 3.25f, 3.5f);
            s.length = 6f;
            s.lengthHook = "icewall_length";
            s.cooldownHook = "icewall_cooldown";
            return Done(s);
        }

        static AbilityDefinition FrozenRing(Mats m)
        {
            var s = Ultimate<IceWallSpell>("FrozenRing", "Frozen Ring", "FR", Rgb(0.55f, 0.8f, 1f),
                "A ring of ice rises round a spot and stands for 3s, trapping whoever is inside on foot.",
                DamageType.Frost, true, Ranks(100f, 85f, 70f), 100f);
            s.tags = SpellTags.AreaOfEffect | SpellTags.Duration;
            s.targeting = AbilityTargeting.Point;
            s.range = 9f;
            s.areaRadius = 4f;
            s.shape = IceWallShape.Ring;
            s.damageByRank = Ranks(100f, 150f, 200f);
            s.secondsByRank = Ranks(3f);
            s.length = 4f;
            s.pieces = 12;
            return Done(s);
        }

        static AbilityDefinition Glacier(Mats m)
        {
            var s = Ultimate<IceWallSpell>("Glacier", "Glacier", "GL", Rgb(0.55f, 0.8f, 1f),
                "A long wall rises in front of you and slides forward, pushing every enemy before it and damaging them.",
                DamageType.Frost, true, Ranks(90f, 80f, 70f), 100f);
            s.tags = SpellTags.AreaOfEffect | SpellTags.Duration;
            s.targeting = AbilityTargeting.Point;
            s.range = 0f;
            s.shape = IceWallShape.Glacier;
            s.damageByRank = Ranks(120f, 180f, 240f);
            s.secondsByRank = Ranks(2f);
            s.length = 12f;
            s.slide = 8f;
            s.lengthHook = "glacier_length";
            return Done(s);
        }

        static AscensionTree MirelaAscension(Mats m) => Tree("mirela", new[]
            {
                H("Cold Front: slows 30%.", "coldfront_slow", 0.1f),
                H("Ice Wall: 9m long.", "icewall_length", 3f),
                H("Cold Front: 20% more spell damage.", "coldfront_bonus", 0.1f),
                H("Ice Wall: 2s shorter cooldown.", "icewall_cooldown", 2f),
            },
            (FrozenRing(m), Ups(U(Up.Radius, 0.25f), U(Up.Cooldown, 0.15f), U(Up.Duration, 1f), U(Up.Cooldown, 0.25f))),
            (Glacier(m), Ups(S("glacier_length", 4f, "+4m long"), U(Up.Cooldown, 0.15f), U(Up.Damage, 0.3f), U(Up.Cooldown, 0.25f))),
            (Blizzard(m), Ups(U(Up.Duration, 1f), U(Up.Damage, 0.2f), U(Up.Radius, 0.25f), U(Up.Damage, 0.3f))));

        // ---------- Ottar ----------

        static AbilityDefinition BriarTrap(Mats m)
        {
            var s = Signature<TrapSpell>("BriarTrap", "Briar Trap", "BT", Rgb(0.35f, 0.5f, 0.25f),
                "Place a hidden trap. The first enemy hero or monster to step on it is rooted and takes damage over time. Up to 3 at once.",
                Ranks(10f, 9.5f, 9f, 8.5f, 8f), Ranks(45f, 47f, 49f, 51f, 53f));
            s.tags = SpellTags.Duration;
            s.targeting = AbilityTargeting.Point;
            s.range = 7f;
            s.kind = Trap.Kind.Briar;
            s.layout = TrapLayout.One;
            s.damageByRank = Ranks(70f, 100f, 130f, 160f, 190f);
            s.damageSeconds = 2f;
            s.hold = 1.25f;
            s.armSeconds = 1f;
            s.lifetimeByRank = Ranks(60f);
            s.cap = 3;
            s.monsters = true;
            return Done(s);
        }

        static AbilityDefinition KillingField(Mats m)
        {
            var s = Ultimate<TrapSpell>("KillingField", "Killing Field", "KF", Rgb(0.35f, 0.5f, 0.25f),
                "Throw 6 armed traps round a spot. They last 10s and don't count against Briar Trap's 3.",
                DamageType.Nature, true, Ranks(80f, 70f, 60f), 100f);
            s.tags = SpellTags.AreaOfEffect | SpellTags.Duration;
            s.targeting = AbilityTargeting.Point;
            s.range = 9f;
            s.areaRadius = 5f;
            s.kind = Trap.Kind.Briar;
            s.layout = TrapLayout.Field;
            s.damageByRank = Ranks(70f, 100f, 130f);
            s.damageSeconds = 2f;
            s.hold = 1.25f;
            s.armSeconds = 0f;
            s.lifetimeByRank = Ranks(10f);
            s.cap = 0;
            s.count = 6;
            s.spread = 5f;
            return Done(s);
        }

        static AbilityDefinition Deadfall(Mats m)
        {
            var s = Ultimate<TrapSpell>("Deadfall", "Deadfall", "DF", Rgb(0.45f, 0.3f, 0.15f),
                "Place one big hidden trap. When an enemy hero steps on it, logs crash down on everything around it: heavy damage and a stun.",
                DamageType.Nature, true, Ranks(60f, 50f, 40f), 80f);
            s.tags = SpellTags.AreaOfEffect | SpellTags.Duration;
            s.targeting = AbilityTargeting.Point;
            s.range = 7f;
            s.areaRadius = 2.5f;
            s.kind = Trap.Kind.Deadfall;
            s.layout = TrapLayout.One;
            s.damageByRank = Ranks(150f, 225f, 300f);
            s.hold = 1.5f;
            s.armSeconds = 1f;
            s.lifetimeByRank = Ranks(60f);
            s.cap = 1;
            s.blastRadius = 2.5f;
            s.monsters = false;
            return Done(s);
        }

        static AscensionTree OttarAscension(Mats m) => Tree("ottar", new[]
            {
                H("Snare Mastery: reveal lasts 6s.", "snare_seconds", 2f),
                H("Briar Trap: 4 at once.", "briar_more", 1f),
                H("Snare Mastery: 25% more damage on trapped enemies.", "snare_bonus", 0.1f),
                H("Briar Traps arm at once.", "briar_instant", 1f),
            },
            (KillingField(m), Ups(S("field_more", 2f, "+2 traps"), U(Up.Cooldown, 0.15f), U(Up.Duration, 5f), U(Up.Cooldown, 0.25f))),
            (Deadfall(m), Ups(U(Up.Radius, 0.2f), U(Up.Cooldown, 0.15f), U(Up.Stun, 0.5f), U(Up.Cooldown, 0.25f))),
            (Overgrowth(m), Ups(U(Up.Stun, 0.25f), U(Up.Damage, 0.2f), U(Up.Radius, 0.25f), U(Up.Damage, 0.3f))));

        // ---------- Wren ----------

        static AbilityDefinition ChangingWinds(Mats m)
        {
            var s = Signature<SwapSpell>("ChangingWinds", "Changing Winds", "CW", Rgb(0.75f, 0.95f, 0.9f),
                "Swap places with a hero, ally or enemy. An enemy takes damage and is slowed; an ally gets a shield.",
                Ranks(12f, 11.5f, 11f, 10.5f, 10f), Ranks(50f, 52f, 54f, 56f, 58f));
            s.tags = SpellTags.Movement;
            s.targeting = AbilityTargeting.Unit;
            s.unitFilter = UnitTargetFilter.Any;
            s.range = 7f;
            s.damageByRank = Ranks(50f, 70f, 90f, 110f, 130f);
            s.slow = 0.3f;
            s.slowSeconds = 1.5f;
            s.shieldByRank = Ranks(60f, 80f, 100f, 120f, 140f);
            s.shieldSeconds = 3f;
            s.rangeHook = "winds_range";
            return Done(s);
        }

        static AbilityDefinition SecondWind(Mats m)
        {
            var s = Ultimate<ShieldAllySpell>("SecondWind", "Second Wind", "SW", Rgb(0.75f, 0.95f, 0.9f),
                "A gust of fresh air round you: allied heroes heal part of their missing health and move 30% faster for 3s.",
                DamageType.Air, true, Ranks(90f, 80f, 70f), 100f);
            s.tags = SpellTags.Ally;
            s.targeting = AbilityTargeting.Instant;
            s.range = 0f;
            s.radius = 8f;
            s.shieldByRank = Ranks(0f);
            s.cleanse = false;
            s.missingHealByRank = Ranks(0.15f, 0.2f, 0.25f);
            s.missingHealHook = "secondwind_more";
            s.moveSpeed = 0.3f;
            s.moveSeconds = 3f;
            s.speedHook = "secondwind_seconds";
            return Done(s);
        }

        static AbilityDefinition WhirlingKick(Mats m)
        {
            var s = Ultimate<PulseZoneSpell>("WhirlingKick", "Whirling Kick", "WK", Rgb(0.75f, 0.95f, 0.9f),
                "A spinning kick round you: damage, and every enemy is pushed away and stunned where it lands.",
                DamageType.Air, true, Ranks(70f, 60f, 50f), 80f);
            s.tags = SpellTags.Melee | SpellTags.AreaOfEffect;
            s.targeting = AbilityTargeting.Instant;
            s.range = 0f;
            s.radius = 3f;
            s.areaRadius = 3f;
            s.burstDamageByRank = Ranks(100f, 150f, 200f);
            s.burstStun = 0.5f;
            s.burstRoot = 0f;
            s.burstPush = 3f;
            s.pushHook = "kick_push";
            s.durationByRank = Ranks(0f);
            s.pulseDamageByRank = Ranks();
            s.allyHealByRank = Ranks();
            s.cleanseAllies = false;
            return Done(s);
        }

        static AscensionTree WrenAscension(Mats m) => Tree("wren", new[]
            {
                H("Still Mind: crowd control 30% shorter.", "stillmind_more", 0.1f),
                H("Still Mind: reaches 9m.", "stillmind_range", 3f),
                H("Changing Winds: reaches 9m.", "winds_range", 2f),
                P("Light step: +150 max health.", t => t.maxHealth = 150f),
            },
            (SecondWind(m), Ups(S("secondwind_more", 0.05f, "+5% heal"), U(Up.Cooldown, 0.15f), S("secondwind_seconds", 1.5f, "+1.5s speed"), U(Up.Cooldown, 0.25f))),
            (WhirlingKick(m), Ups(S("kick_push", 1f, "+1m push"), U(Up.Cooldown, 0.15f), U(Up.Stun, 0.25f), U(Up.Cooldown, 0.25f))),
            (Tempest(m), Ups(U(Up.Duration, 1f), U(Up.Damage, 0.2f), U(Up.Radius, 0.25f), U(Up.Damage, 0.3f))));
    }
}
