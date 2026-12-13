using System.Collections.Generic;
using Moba.Abilities;
using UnityEngine;

namespace Moba.EditorTools
{
    // The heroes of content round 2 (game#104, moba-arpg-ideas heroes/ten-new-heroes): their specs, kits (signature in
    // Q, two unique ultimates, the new shared ultimates Stormbreak and Bramble Ring) and ascension trees. Each brings a
    // new mechanic: Unstoppable, tethers, forms, afterimages, swaps, Fervor, hold to charge, walls, traps, cleanse.
    public static partial class GameBuilder
    {
        static IEnumerable<HeroSpec> RoundTwoHeroes() => new List<HeroSpec>
        {
            new HeroSpec
            {
                Id = "dagna", Name = "Dagna", Ascension = DagnaAscension, Title = "Ironclad", Glyph = "D", Color = new Color(0.62f, 0.6f, 0.58f),
                Description = "A siege-breaker in heavy plate who starts the fight, and can't be stopped once she does.",
                Health = 720f, Damage = 31f, Range = 1f, AttacksPerSecond = 0.95f, Speed = 6.5f, Mana = 300f, Melee = true,
                PassiveName = "Iron Will", PassiveDescription = "When a stun, root or taunt on you ends, you are Unstoppable for 2s (once every 12s). You take 10% less damage while Unstoppable.",
                Passive = HeroPassiveKind.IronWill,
                Resistances = Res(5, 0, -5, -15, 25, 10), SpellColors = Colors(Rgb(0.5f, 0.5f, 0.52f), Rgb(1f, 0.55f, 0.2f), Rgb(0.85f, 0.65f, 0.35f)),
                Signature = m => Rampage(m),
            },
            new HeroSpec
            {
                Id = "halvard", Name = "Halvard", Ascension = HalvardAscension, Title = "Stormhammer", Glyph = "H", Color = new Color(0.35f, 0.6f, 1f),
                Description = "A diver who chains himself to his prey with lightning: if it can't get away in time, it's stunned.",
                Health = 650f, Damage = 33f, Range = 1f, AttacksPerSecond = 1.1f, Speed = 6.7f, Mana = 300f, Melee = true,
                PassiveName = "Live Wire", PassiveDescription = "Your spell hits on an enemy hero tether you to it for 2.5s. If it stays within 6m, it takes 40 (+5 per level) lightning damage and is stunned 0.75s. While a tether holds, you attack 15% faster.",
                Passive = HeroPassiveKind.LiveWire,
                Resistances = Res(0, 5, -15, 25, -5, 10), SpellColors = Colors(Rgb(0.3f, 0.55f, 1f), Rgb(0.95f, 0.97f, 1f), Rgb(0.85f, 0.7f, 0.35f)),
                Signature = m => StormHammer(m),
            },
            new HeroSpec
            {
                Id = "eira", Name = "Eira", Ascension = EiraAscension, Title = "Frostblade", Glyph = "E", Color = new Color(0.82f, 0.9f, 1f),
                Description = "A duelist who dashes in, trades, and snaps back to her afterimage before the enemy can answer.",
                Health = 610f, Damage = 35f, Range = 1f, AttacksPerSecond = 1.2f, Speed = 6.7f, Mana = 300f, Melee = true,
                PassiveName = "Cold Steel", PassiveDescription = "Your attacks on a slowed enemy deal 15% more and make the slow last 0.5s longer.",
                Passive = HeroPassiveKind.ColdSteel,
                Resistances = Res(-15, 25, 5, 0, 5, -5), SpellColors = Colors(Rgb(0.9f, 0.95f, 1f), Rgb(0.45f, 0.6f, 0.85f), Rgb(0.7f, 0.95f, 1f)),
                Signature = m => Frostcut(m),
            },
            new HeroSpec
            {
                Id = "calla", Name = "Calla", Ascension = CallaAscension, Title = "Bloomcaller", Glyph = "Ca", Color = new Color(1f, 0.6f, 0.75f),
                Description = "A support who keeps allies in the fight: she washes off stuns, roots and burns, and shields them.",
                Health = 570f, Damage = 25f, Range = 5.5f, AttacksPerSecond = 1f, Speed = 6.6f, Mana = 420f,
                PassiveName = "Renewal", PassiveDescription = "Your heals and shields on others are 15% stronger. An ally you cleanse also heals 4% of their max health for each effect removed.",
                Passive = HeroPassiveKind.Renewal,
                Resistances = Res(-10, -15, 25, 0, 5, 10), SpellColors = Colors(Rgb(1f, 0.55f, 0.72f), Rgb(0.5f, 0.85f, 0.4f), Rgb(1f, 0.85f, 0.4f)),
                Signature = m => PurifyingBloom(m),
            },
        };

        // ---------- Dagna ----------

        static AbilityDefinition Rampage(Mats m)
        {
            var s = Signature<DashSpell>("Rampage", "Rampage", "RA", Rgb(0.62f, 0.6f, 0.58f),
                "Charge in a straight line, Unstoppable. Enemies in the way are knocked aside; the first enemy hero you reach is stunned and you stop there.",
                Ranks(10f, 9.5f, 9f, 8.5f, 8f), Ranks(45f, 47f, 49f, 51f, 53f));
            s.tags = SpellTags.Melee | SpellTags.Movement;
            s.targeting = AbilityTargeting.Point;
            s.range = 0f;
            s.damageByRank = Ranks(60f, 85f, 110f, 135f, 160f);
            s.distance = 6f;
            s.speed = 18f;
            s.stopAtHero = true;
            s.stunSeconds = 0.75f;
            s.slow = 0f;
            s.sidePush = 2f;
            s.unstoppable = true;
            s.afterimageSeconds = 0f;
            return Done(s);
        }

        static AbilityDefinition SiegeBreaker(Mats m)
        {
            var s = Ultimate<LeapSpell>("SiegeBreaker", "Siege Breaker", "SB", Rgb(0.62f, 0.6f, 0.58f),
                "Leap to a spot, Unstoppable in the air, and slam down: damage and a stun to everything where you land.",
                DamageType.Physical, true, Ranks(90f, 75f, 60f), 100f);
            s.tags = SpellTags.Melee | SpellTags.Movement | SpellTags.AreaOfEffect;
            s.targeting = AbilityTargeting.Point;
            s.range = 8f;
            s.areaRadius = 3f;
            s.damageByRank = Ranks(150f, 225f, 300f);
            s.landingRadius = 3f;
            s.stunSeconds = 1f;
            s.unstoppable = true;
            s.rangeHook = "leap_range";
            s.burnFraction = 0f;
            s.bladesSeconds = 0f;
            s.leapSeconds = 0.5f;
            s.arcHeight = 3f;
            s.landingMaterial = null;
            return Done(s);
        }

        static AbilityDefinition UnstoppableForce(Mats m)
        {
            var s = Ultimate<BuffSpell>("UnstoppableForce", "Unstoppable Force", "UF", Rgb(0.85f, 0.65f, 0.35f),
                "For a few seconds you are Unstoppable, move faster, and your attacks push enemies away.",
                DamageType.None, false, Ranks(80f, 70f, 60f), 80f);
            s.targeting = AbilityTargeting.Instant;
            s.durationByRank = Ranks(4f, 5f, 6f);
            s.attackSpeed = 0f;
            s.attackRange = 0f;
            s.moveSpeed = 0.2f;
            s.damageReductionByRank = Ranks(0f);
            s.heatPerAttack = 0;
            s.unstoppable = true;
            s.riders = new AttackRiders.Spec { push = 1.5f };
            return Done(s);
        }

        static AscensionTree DagnaAscension(Mats m) => Tree("dagna", new[]
            {
                H("Iron Will: lasts 1s longer.", "ironwill_seconds", 1f),
                P("Plate: +120 max health.", t => t.maxHealth = 120f),
                H("Iron Will: ready every 8s.", "ironwill_sooner", 4f),
                H("Iron Will: 15% less damage while Unstoppable.", "ironwill_reduction", 0.05f),
            },
            (SiegeBreaker(m), Ups(S("leap_range", 2f, "+2m leap"), U(Up.Cooldown, 0.15f), U(Up.Stun, 0.5f), U(Up.Cooldown, 0.25f))),
            (UnstoppableForce(m), Ups(U(Up.Duration, 1f), U(Up.Cooldown, 0.15f), U(Up.Duration, 2f), U(Up.Cooldown, 0.25f))),
            (Whirlwind(m), Ups(U(Up.Duration, 1f), U(Up.Damage, 0.2f), U(Up.Radius, 0.25f), U(Up.Damage, 0.3f))));

        // ---------- Halvard ----------

        static AbilityDefinition StormHammer(Mats m)
        {
            var s = (StormHammerSpell)Shot(Signature<StormHammerSpell>("StormHammer", "Storm Hammer", "SH", Rgb(0.35f, 0.6f, 1f),
                "Throw your hammer in a line; the first enemy hit takes damage. Cast again within 3s to dash to it and strike it again for half.",
                Ranks(11f, 10.5f, 10f, 9.5f, 9f), Ranks(45f, 47f, 49f, 51f, 53f)), 60f, 25f, 0f, false, 22f, 8f, 0.6f);
            s.tags = SpellTags.Projectile | SpellTags.Movement;
            s.recastSeconds = 3f;
            s.recastFraction = 0.5f;
            s.projectileMaterial = m.Arrow;
            s.explosionMaterial = m.Explosion;
            return Done(s);
        }

        static AbilityDefinition HighVoltage(Mats m)
        {
            var s = Ultimate<BuffSpell>("HighVoltage", "High Voltage", "HV", Rgb(0.35f, 0.6f, 1f),
                "For 6s Live Wire's tethers stun after 1.25s instead of 2.5s, and your attacks arc to 2 more enemies near the target for half damage.",
                DamageType.None, false, Ranks(80f, 70f, 60f), 80f);
            s.targeting = AbilityTargeting.Instant;
            s.durationByRank = Ranks(6f);
            s.attackSpeed = 0f;
            s.attackRange = 0f;
            s.moveSpeed = 0f;
            s.damageReductionByRank = Ranks(0f);
            s.heatPerAttack = 0;
            s.marker = LiveWirePassive.HighVoltage;
            s.riders = new AttackRiders.Spec { chain = 2, chainRadius = 4f, chainFraction = 0.5f };
            return Done(s);
        }

        static AbilityDefinition StormAnchor(Mats m)
        {
            var s = Ultimate<StormAnchorSpell>("StormAnchor", "Storm Anchor", "SA", Rgb(0.35f, 0.6f, 1f),
                "Slam your hammer down: damage around you, and every enemy hero hit is tethered to the spot. Those still near it after 2s are pulled in and stunned.",
                DamageType.Lightning, true, Ranks(90f, 75f, 60f), 100f);
            s.tags = SpellTags.Melee | SpellTags.AreaOfEffect;
            s.targeting = AbilityTargeting.Instant;
            s.range = 0f;
            s.damageByRank = Ranks(120f, 180f, 240f);
            s.radius = 4f;
            s.tetherSeconds = 2f;
            s.holdRange = 7f;
            s.pull = 2f;
            s.stunSeconds = 1f;
            return Done(s);
        }

        // New shared ultimate: Lightning, melee.
        static AbilityDefinition Stormbreak(Mats m)
        {
            var s = Ultimate<PulseZoneSpell>("Shared_Stormbreak", "Stormbreak", "SK", SharedColor,
                "Lightning, melee. Slam the ground around you: damage and a short stun, then static stays on the ground for 3s and arcs to enemies inside twice a second.",
                DamageType.Lightning, true, Ranks(70f, 60f, 50f), 80f);
            s.tags = SpellTags.Melee | SpellTags.AreaOfEffect;
            s.targeting = AbilityTargeting.Instant;
            s.range = 0f;
            s.radius = 3.5f;
            s.burstDamageByRank = Ranks(120f, 180f, 240f);
            s.burstStun = 0.75f;
            s.burstRoot = 0f;
            s.durationByRank = Ranks(3f);
            s.interval = 0.5f;
            s.pulseDamageByRank = Ranks(15f, 22f, 30f);
            s.arcs = true;
            s.allyHealByRank = Ranks();
            s.cleanseAllies = false;
            return Done(s);
        }

        static AscensionTree HalvardAscension(Mats m) => Tree("halvard", new[]
            {
                H("Live Wire: tethers hold out to 8m.", "livewire_range", 2f),
                H("Live Wire: stuns 0.25s longer.", "livewire_stun", 0.25f),
                H("Live Wire: tethers stun after 2s.", "livewire_sooner", 0.5f),
                P("Heavy hammer: +15 attack damage.", t => t.attackDamage = 15f),
            },
            (HighVoltage(m), Ups(U(Up.Duration, 1.5f), U(Up.Cooldown, 0.15f), S("chain_more", 1f, "+1 arc"), U(Up.Cooldown, 0.25f))),
            (StormAnchor(m), Ups(U(Up.Radius, 0.25f), U(Up.Cooldown, 0.15f), U(Up.Stun, 0.5f), U(Up.Cooldown, 0.25f))),
            (Stormbreak(m), Ups(U(Up.Stun, 0.25f), U(Up.Damage, 0.2f), U(Up.Radius, 0.25f), U(Up.Damage, 0.3f))));

        // ---------- Eira ----------

        static AbilityDefinition Frostcut(Mats m)
        {
            var s = Signature<DashSpell>("Frostcut", "Frostcut", "FC", Rgb(0.82f, 0.9f, 1f),
                "Dash through enemies, cutting and slowing everything you pass. You leave an afterimage: cast again within 3s to snap back to it.",
                Ranks(9f, 8.5f, 8f, 7.5f, 7f), Ranks(40f, 42f, 44f, 46f, 48f));
            s.tags = SpellTags.Melee | SpellTags.Movement;
            s.targeting = AbilityTargeting.Point;
            s.range = 0f;
            s.damageByRank = Ranks(60f, 85f, 110f, 135f, 160f);
            s.distance = 5f;
            s.speed = 22f;
            s.stopAtHero = false;
            s.stunSeconds = 0f;
            s.slow = 0.25f;
            s.slowSeconds = 1.5f;
            s.sidePush = 0f;
            s.unstoppable = false;
            s.afterimageSeconds = 3f;
            s.snapRadius = 2f;
            s.snapFraction = 0.5f;
            return Done(s);
        }

        static AbilityDefinition Shatterpoint(Mats m)
        {
            var s = Ultimate<ShatterpointSpell>("Shatterpoint", "Shatterpoint", "SP", Rgb(0.82f, 0.9f, 1f),
                "Lunge onto an enemy hero and cut it three times; each cut hits harder if it's slowed. Cast again within 3s to snap back to where you started.",
                DamageType.Frost, true, Ranks(70f, 60f, 50f), 80f);
            s.tags = SpellTags.Melee | SpellTags.Movement;
            s.targeting = AbilityTargeting.Unit;
            s.unitFilter = UnitTargetFilter.Enemy;
            s.range = 6f;
            s.damageByRank = Ranks(60f, 90f, 120f);
            s.cuts = 3;
            s.cutSeconds = 0.6f;
            s.slowedBonus = 0.3f;
            s.afterimageSeconds = 3f;
            return Done(s);
        }

        static AbilityDefinition DeepWinter(Mats m)
        {
            var s = Ultimate<BuffSpell>("DeepWinter", "Deep Winter", "DW", Rgb(0.7f, 0.95f, 1f),
                "For 6s you attack 30% faster, every attack slows, and every 3rd attack also cuts everything around you.",
                DamageType.None, false, Ranks(80f, 70f, 60f), 75f);
            s.targeting = AbilityTargeting.Instant;
            s.durationByRank = Ranks(6f);
            s.attackSpeed = 0.3f;
            s.attackRange = 0f;
            s.moveSpeed = 0f;
            s.damageReductionByRank = Ranks(0f);
            s.heatPerAttack = 0;
            s.riders = new AttackRiders.Spec { slow = 0.2f, slowSeconds = 1.5f, cleaveEvery = 3, cleaveRadius = 2.5f };
            return Done(s);
        }

        static AscensionTree EiraAscension(Mats m) => Tree("eira", new[]
            {
                H("Cold Steel: 25% more on slowed enemies.", "coldsteel_bonus", 0.1f),
                P("Quick blade: 10% more attack speed.", t => t.attackSpeed = 0.1f),
                H("Afterimages last 5s.", "afterimage_seconds", 2f),
                P("Keen edge: +15 attack damage.", t => t.attackDamage = 15f),
            },
            (Shatterpoint(m), Ups(S("shatter_cuts", 1f, "+1 cut"), U(Up.Cooldown, 0.15f), U(Up.Damage, 0.3f), U(Up.Cooldown, 0.25f))),
            (DeepWinter(m), Ups(U(Up.Duration, 1.5f), U(Up.Cooldown, 0.15f), U(Up.Duration, 2f), S("cleave_sooner", 1f, "every 2nd attack cuts around you"))),
            (FrostNova(m), Ups(U(Up.Radius, 0.2f), U(Up.Damage, 0.2f), U(Up.Radius, 0.25f), U(Up.Damage, 0.3f))));

        // ---------- Calla ----------

        static AbilityDefinition PurifyingBloom(Mats m)
        {
            var s = Signature<ShieldAllySpell>("PurifyingBloom", "Purifying Bloom", "PB", Rgb(1f, 0.6f, 0.75f),
                "Cleanse an allied hero (or yourself): stuns, roots, slows, silences, taunts, Chill, burns and bleeds end. Then shield them for a moment.",
                Ranks(14f, 13f, 12f, 11f, 10f), Ranks(60f, 62f, 64f, 66f, 68f));
            s.tags = SpellTags.Ally;
            s.targeting = AbilityTargeting.Unit;
            s.unitFilter = UnitTargetFilter.Ally;
            s.range = 7f;
            s.shieldByRank = Ranks(60f, 80f, 100f, 120f, 140f);
            s.shieldSeconds = 2.5f;
            s.cleanse = true;
            s.moveSpeed = 0f;
            s.rangeHook = "bloom_range";
            s.cooldownHook = "bloom_cooldown";
            return Done(s);
        }

        static AbilityDefinition GardenOfDawn(Mats m)
        {
            var s = Ultimate<PulseZoneSpell>("GardenOfDawn", "Garden of Dawn", "GD", Rgb(1f, 0.6f, 0.75f),
                "A garden blooms for 5s: allied heroes inside heal every second and are cleansed every second.",
                DamageType.Nature, true, Ranks(100f, 85f, 70f), 100f);
            s.tags = SpellTags.AreaOfEffect | SpellTags.Ally | SpellTags.Duration;
            s.targeting = AbilityTargeting.Point;
            s.range = 8f;
            s.radius = 5f;
            s.areaRadius = 5f;
            s.burstDamageByRank = Ranks();
            s.burstStun = 0f;
            s.burstRoot = 0f;
            s.durationByRank = Ranks(5f);
            s.interval = 1f;
            s.pulseDamageByRank = Ranks();
            s.arcs = false;
            s.allyHealByRank = Ranks(30f, 45f, 60f);
            s.cleanseAllies = true;
            return Done(s);
        }

        static AbilityDefinition PetalStorm(Mats m)
        {
            var s = Ultimate<ShieldAllySpell>("PetalStorm", "Petal Storm", "PS", Rgb(1f, 0.6f, 0.75f),
                "Petals sweep out from you: every allied hero within 10m gets a shield for 4s and moves 20% faster.",
                DamageType.Nature, true, Ranks(90f, 80f, 70f), 100f);
            s.tags = SpellTags.Ally;
            s.targeting = AbilityTargeting.Instant;
            s.range = 0f;
            s.radius = 10f;
            s.shieldByRank = Ranks(120f, 180f, 240f);
            s.shieldSeconds = 4f;
            s.cleanse = false;
            s.moveSpeed = 0.2f;
            s.moveSeconds = 4f;
            return Done(s);
        }

        static AscensionTree CallaAscension(Mats m) => Tree("calla", new[]
            {
                H("Renewal: heals and shields 25% stronger.", "renewal_bonus", 0.1f),
                P("Deep roots: +100 max mana.", t => t.maxMana = 100f),
                H("Purifying Bloom: reaches 10m.", "bloom_range", 3f),
                H("Purifying Bloom: 2s shorter cooldown.", "bloom_cooldown", 2f),
            },
            (GardenOfDawn(m), Ups(U(Up.Radius, 0.2f), U(Up.Cooldown, 0.15f), U(Up.Duration, 2f), U(Up.Cooldown, 0.25f))),
            (PetalStorm(m), Ups(U(Up.Damage, 0.25f), U(Up.Cooldown, 0.15f), S("petal_speed_seconds", 1.5f, "+1.5s speed"), U(Up.Cooldown, 0.25f))),
            (Overgrowth(m), Ups(U(Up.Stun, 0.25f), U(Up.Damage, 0.2f), U(Up.Radius, 0.25f), U(Up.Damage, 0.3f))));
    }
}
