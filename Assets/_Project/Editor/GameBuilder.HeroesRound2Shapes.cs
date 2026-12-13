using System.Collections.Generic;
using Moba.Abilities;
using UnityEngine;

namespace Moba.EditorTools
{
    // Content round 2, step 3 (game#104): Sable (hold to charge), Varga (Fervor instead of mana) and Fen (forms), plus
    // the new shared ultimate Bramble Ring (Nature, melee).
    public static partial class GameBuilder
    {
        static IEnumerable<HeroSpec> RoundTwoShapeHeroes() => new List<HeroSpec>
        {
            new HeroSpec
            {
                Id = "sable", Name = "Sable", Ascension = SableAscension, Title = "Skyhunter", Glyph = "S", Color = new Color(0.62f, 0.68f, 0.78f),
                Description = "A sniper who hits from far beyond attack range, and is weak up close.",
                Health = 550f, Damage = 32f, Range = 6.5f, AttacksPerSecond = 1f, Speed = 6.5f, Mana = 300f,
                PassiveName = "Steady Aim", PassiveDescription = "After standing still for 1s, you get +2m attack range and 15% more attack damage until you move.",
                Passive = HeroPassiveKind.SteadyAim,
                Resistances = Res(-5, 5, 0, 10, -15, 25), SpellColors = Colors(Rgb(0.85f, 0.87f, 0.9f), Rgb(0.4f, 0.5f, 0.68f), Rgb(1f, 0.7f, 0.35f)),
                Signature = m => LongDraw(m),
            },
            new HeroSpec
            {
                Id = "varga", Name = "Varga", Ascension = VargaAscension, Title = "Pyromancer", Glyph = "Va", Color = new Color(0.9f, 0.25f, 0.15f),
                Description = "A mage who runs hot: every spell stokes her Fervor and her damage, until she burns out.",
                Health = 560f, Damage = 27f, Range = 5.5f, AttacksPerSecond = 1.05f, Speed = 6.5f, Mana = 100f,
                PassiveName = "Burnout", PassiveDescription = "You have Fervor (0-100) instead of mana: each spell adds half its cost, and it cools after 1.5s without casting. Each point is 0.3% more spell damage. At 100 you burn out: no spells for 2.5s, you take 5% of your max health as fire damage, and Fervor drops to 50.",
                Passive = HeroPassiveKind.Burnout,
                Resistances = Res(25, -5, 5, 5, -5, -15), SpellColors = Colors(Rgb(0.8f, 0.1f, 0.12f), Rgb(1f, 0.55f, 0.1f), Rgb(0.2f, 0.18f, 0.18f)),
                Signature = m => Flare(m),
            },
            new HeroSpec
            {
                Id = "fen", Name = "Fen", Ascension = FenAscension, Title = "Wildheart", Glyph = "F", Color = new Color(0.4f, 0.55f, 0.25f),
                Description = "A shapeshifter: a tough Bear that slows, then a quick Wolf that bites, every time he casts.",
                Health = 660f, Damage = 33f, Range = 1f, AttacksPerSecond = 1.1f, Speed = 6.6f, Mana = 300f, Melee = true,
                PassiveName = "Wild Shape", PassiveDescription = "You are a Bear (15% less damage taken, heal 1% of max health a second, 10% slower) or a Wolf (25% faster attacks, 10% faster, 10% more damage taken). You start as a Bear; Shift changes form.",
                Passive = HeroPassiveKind.WildShape,
                Resistances = Res(-10, -15, 25, 10, 5, 0), SpellColors = Colors(Rgb(0.4f, 0.55f, 0.25f), Rgb(0.45f, 0.3f, 0.18f), Rgb(1f, 0.7f, 0.2f)),
                Signature = m => Shift(m),
            },
        };

        // ---------- Sable ----------

        static AbilityDefinition LongDraw(Mats m)
        {
            var s = Signature<LongDrawSpell>("LongDraw", "Long Draw", "LD", Rgb(0.62f, 0.68f, 0.78f),
                "Hold to draw, release to fire at the cursor. The longer the draw, the further and harder the arrow; a full draw passes through creeps and the first hero.",
                Ranks(9f, 8.5f, 8f, 7.5f, 7f), Ranks(50f, 52f, 54f, 56f, 58f));
            s.tags = SpellTags.Projectile | SpellTags.Channel;
            s.targeting = AbilityTargeting.Instant;
            s.range = 0f;
            s.damageByRank = Ranks(120f, 165f, 210f, 255f, 300f);
            s.chargeSeconds = 1.5f;
            s.holdLimit = 4f;
            s.minRange = 8f;
            s.maxRange = 16f;
            s.minFraction = 0.4f;
            s.chargeSlow = 0.4f;
            s.secondHero = 0.5f;
            return Done(s);
        }

        static AbilityDefinition HorizonShot(Mats m)
        {
            var s = Ultimate<HorizonShotSpell>("HorizonShot", "Horizon Shot", "HS", Rgb(0.62f, 0.68f, 0.78f),
                "Aim for a moment (both teams see the line), then a very long shot hits the first enemy hero hard, more the more it's hurt.",
                DamageType.Air, true, Ranks(90f, 75f, 60f), 100f);
            s.tags = SpellTags.Projectile | SpellTags.Channel;
            s.targeting = AbilityTargeting.Point;
            s.range = 0f;
            s.damageByRank = Ranks(200f, 300f, 400f);
            s.aimSeconds = 1.5f;
            s.length = 30f;
            s.missingHealth = 0.2f;
            return Done(s);
        }

        static AbilityDefinition Updraft(Mats m)
        {
            var s = Ultimate<UpdraftSpell>("Updraft", "Updraft", "UD", Rgb(0.62f, 0.68f, 0.78f),
                "A gust lifts you back, away from where you aim, and your next Long Draw is fully drawn at once.",
                DamageType.Air, true, Ranks(40f, 35f, 30f), 60f);
            s.tags = SpellTags.Movement;
            s.targeting = AbilityTargeting.Point;
            s.range = 0f;
            s.distance = 6f;
            s.markSeconds = 4f;
            return Done(s);
        }

        static AscensionTree SableAscension(Mats m) => Tree("sable", new[]
            {
                H("Steady Aim: +3m range.", "steady_range", 1f),
                P("Quick string: 10% more attack speed.", t => t.attackSpeed = 0.1f),
                H("Steady Aim after 0.5s.", "steady_sooner", 0.5f),
                P("Heavy arrows: +15 attack damage.", t => t.attackDamage = 15f),
            },
            (HorizonShot(m), Ups(U(Up.Damage, 0.2f), U(Up.Cooldown, 0.15f), S("horizon_faster", 0.5f, "aims in 1s"), U(Up.Cooldown, 0.25f))),
            (Updraft(m), Ups(S("updraft_distance", 2f, "+2m"), U(Up.Cooldown, 0.15f), S("updraft_damage", 0.2f, "the drawn shot +20% damage"), U(Up.Cooldown, 0.25f))),
            (Cyclone(m), Ups(U(Up.Duration, 1f), U(Up.Damage, 0.2f), U(Up.Radius, 0.25f), U(Up.Damage, 0.3f))));

        // ---------- Varga ----------

        static AbilityDefinition Flare(Mats m)
        {
            var s = Signature<FlareSpell>("Flare", "Flare", "FL", Rgb(0.9f, 0.25f, 0.15f),
                "A fast fireball that explodes on the first hit. At 60+ Fervor it also leaves the ground burning.",
                Ranks(5f, 4.75f, 4.5f, 4.25f, 4f), Ranks(40f));
            Shot(s, 60f, 25f, 2f, false, 22f, 9f, 0.55f);
            s.projectileMaterial = m.Fire;
            s.explosionMaterial = m.Explosion;
            s.groundFervor = 60f;
            s.groundRadius = 2f;
            s.groundSeconds = 2f;
            s.groundFraction = 0.25f;
            return Done(s);
        }

        static AbilityDefinition Supernova(Mats m)
        {
            var s = Ultimate<SupernovaSpell>("Supernova", "Supernova", "SN", Rgb(0.9f, 0.25f, 0.15f),
                "After a second, all your Fervor goes off in a blast round you: more damage the more Fervor you had. Then your Fervor is 0.",
                DamageType.Fire, true, Ranks(70f, 60f, 50f), 0f);
            s.tags = SpellTags.AreaOfEffect;
            s.targeting = AbilityTargeting.Instant;
            s.range = 0f;
            s.areaRadius = 4f;
            s.radius = 4f;
            s.delay = 1f;
            s.damageByRank = Ranks(150f, 225f, 300f);
            s.perFervor = 0.01f;
            return Done(s);
        }

        static AbilityDefinition Wildfire(Mats m)
        {
            var s = Ultimate<BuffSpell>("Wildfire", "Wildfire", "WF", Rgb(1f, 0.55f, 0.1f),
                "For 6s you can't burn out and Burnout's spell damage is doubled. If you're at 100 when it ends, you burn out.",
                DamageType.Fire, false, Ranks(90f, 80f, 70f), 80f);
            s.targeting = AbilityTargeting.Instant;
            s.durationByRank = Ranks(6f);
            s.attackSpeed = 0f;
            s.attackRange = 0f;
            s.moveSpeed = 0f;
            s.damageReductionByRank = Ranks(0f);
            s.heatPerAttack = 0;
            s.marker = BurnoutPassive.Wildfire;
            return Done(s);
        }

        static AscensionTree VargaAscension(Mats m) => Tree("varga", new[]
            {
                H("Burnout: 0.4% spell damage per Fervor.", "fervor_bonus", 0.001f),
                H("Fervor cools 30% faster.", "fervor_cooling", 0.3f),
                H("Burning out lasts 1.5s.", "burnout_shorter", 1f),
                P("Fireproof: +100 max health.", t => t.maxHealth = 100f),
            },
            (Supernova(m), Ups(U(Up.Radius, 0.25f), U(Up.Cooldown, 0.15f), U(Up.Damage, 0.3f), U(Up.Cooldown, 0.25f))),
            (Wildfire(m), Ups(U(Up.Duration, 1.5f), U(Up.Cooldown, 0.15f), U(Up.Duration, 2f), U(Up.Cooldown, 0.25f))),
            (Meteor(m), Ups(U(Up.Radius, 0.2f), U(Up.Damage, 0.2f), U(Up.Damage, 0.3f), U(Up.Cooldown, 0.25f))));

        // ---------- Fen ----------

        // Shift's two parts: not sold or equipped on their own.
        static MeleeSpell ShiftPart(string id, string name, string description)
        {
            var s = LoadOrCreate<MeleeSpell>($"{HeroesDir}/Part_{id}.asset");
            s.displayName = name;
            s.description = description;
            s.cost = 0;
            s.glyph = name.Substring(0, 2).ToUpperInvariant();
            s.color = Rgb(0.4f, 0.55f, 0.25f);
            s.adaptive = true;
            s.damageType = DamageType.None;
            s.typeNames = new string[DamageTypes.Count];
            s.typeGlyphs = new string[DamageTypes.Count];
            s.cooldownByRank = Ranks(0f);
            s.manaCostByRank = Ranks(0f);
            return s;
        }

        static AbilityDefinition Shift(Mats m)
        {
            var maul = Strike(ShiftPart("Maul", "Maul", "Slam the ground in front of you: damage and a slow."),
                Ranks(55f, 80f, 105f, 130f, 155f), false, 2.5f, 90f);
            maul.range = 2.5f;
            maul.slow = 0.3f;
            maul.slowSeconds = 1.5f;
            Done(maul);
            var bite = Strike(ShiftPart("LungeBite", "Lunge Bite", "Dash to an enemy and bite: damage and a root."),
                Ranks(55f, 80f, 105f, 130f, 155f), true, 4f, 1.6f);
            bite.rootSeconds = 0.75f;
            Done(bite);

            var s = Signature<ShiftSpell>("Shift", "Shift", "SH", Rgb(0.4f, 0.55f, 0.25f),
                "Bear: Maul, a slowing slam in front of you, then you become a Wolf. Wolf: Lunge Bite, a dash and a rooting bite, then you become a Bear.",
                Ranks(7f, 6.5f, 6f, 5.5f, 5f), Ranks(35f, 37f, 39f, 41f, 43f));
            s.tags = SpellTags.Melee;
            s.targeting = AbilityTargeting.Point;
            s.range = 4f;
            s.bear = maul;
            s.wolf = bite;
            s.furyCooldown = 2f;
            return Done(s);
        }

        static AbilityDefinition PrimalFury(Mats m)
        {
            var s = Ultimate<BuffSpell>("PrimalFury", "Primal Fury", "PF", Rgb(0.4f, 0.55f, 0.25f),
                "For 8s you are both forms at once, and Shift is free, has a 2s cooldown, and does both: Lunge Bite, then Maul where you land.",
                DamageType.Nature, false, Ranks(90f, 80f, 70f), 80f);
            s.targeting = AbilityTargeting.Instant;
            s.durationByRank = Ranks(8f);
            s.attackSpeed = 0f;
            s.attackRange = 0f;
            s.moveSpeed = 0f;
            s.damageReductionByRank = Ranks(0f);
            s.heatPerAttack = 0;
            s.marker = WildShapePassive.PrimalFury;
            return Done(s);
        }

        static AbilityDefinition Thornhide(Mats m)
        {
            var s = Ultimate<BuffSpell>("Thornhide", "Thornhide", "TH", Rgb(0.45f, 0.3f, 0.18f),
                "Thorns burst from your hide for 5s: every enemy attack on you deals nature damage back to the attacker, and you heal for it.",
                DamageType.Nature, false, Ranks(70f, 60f, 50f), 80f);
            s.targeting = AbilityTargeting.Instant;
            s.durationByRank = Ranks(5f);
            s.attackSpeed = 0f;
            s.attackRange = 0f;
            s.moveSpeed = 0f;
            s.damageReductionByRank = Ranks(0f);
            s.heatPerAttack = 0;
            s.thornsByRank = Ranks(25f, 35f, 45f);
            return Done(s);
        }

        // New shared ultimate: Nature, melee.
        static AbilityDefinition BrambleRing(Mats m)
        {
            var s = Ultimate<BrambleRingSpell>("Shared_BrambleRing", "Bramble Ring", "BR", SharedColor,
                "Nature, melee. A ring of thorns round you for a few seconds: enemies who cross it, in or out, take damage and are rooted, once each.",
                DamageType.Nature, true, Ranks(70f, 60f, 50f), 80f);
            s.tags = SpellTags.Melee | SpellTags.AreaOfEffect | SpellTags.Duration;
            s.targeting = AbilityTargeting.Instant;
            s.range = 0f;
            s.areaRadius = 4f;
            s.radius = 4f;
            s.secondsByRank = Ranks(4f);
            s.damageByRank = Ranks(80f, 120f, 160f);
            s.root = 1f;
            return Done(s);
        }

        static AscensionTree FenAscension(Mats m) => Tree("fen", new[]
            {
                H("Bear: 20% less damage taken.", "bear_more", 0.05f),
                H("Wolf: 35% faster attacks.", "wolf_more", 0.1f),
                H("Change form again after 2s.", "form_sooner", 2f),
                P("Thick hide: +150 max health.", t => t.maxHealth = 150f),
            },
            (PrimalFury(m), Ups(U(Up.Duration, 2f), U(Up.Cooldown, 0.15f), U(Up.Duration, 3f), U(Up.Cooldown, 0.25f))),
            (Thornhide(m), Ups(U(Up.Duration, 1f), U(Up.Damage, 0.3f), U(Up.Duration, 2f), U(Up.Damage, 0.5f))),
            (BrambleRing(m), Ups(U(Up.Stun, 0.25f), U(Up.Damage, 0.2f), U(Up.Radius, 0.25f), U(Up.Damage, 0.3f))));
    }
}
