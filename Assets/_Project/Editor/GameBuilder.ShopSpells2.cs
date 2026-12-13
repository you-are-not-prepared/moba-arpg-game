using Moba.Abilities;
using Moba.Items;

namespace Moba.EditorTools
{
    // Shop spells 21-40 (content round 2, game#105; proposal in moba-arpg-ideas spells-and-mods/twenty-more-spells).
    // Same rules as the first 20 (GameBuilder.ShopSpells.cs): adaptive, a name per type, 1 gold while testing.
    public static partial class GameBuilder
    {
        // ---------- Ranged ----------

        static ProjectileSpell Seeker(Mats m)
        {
            var spell = Shop<ProjectileSpell>("Seeker", "Seeker",
                "Poke that can't miss: click an enemy and a slow orb follows it until it hits.",
                450, SpellTags.Projectile, true,
                PerType("Flame Wisp", "Frost Wisp", "Firefly", "Ball Lightning", "Tracking Shot", "Wind Wisp"),
                Spread(6f, 4f), Spread(35f, 45f));
            ShopShot(spell, m, 60f, 25f, false, 14f, 16f, 0.6f);
            spell.targeting = AbilityTargeting.Unit;
            spell.unitFilter = UnitTargetFilter.Enemy;
            spell.range = 11f;
            spell.homingLoseRange = 16f;
            return Saved(spell);
        }

        static ProjectileSpell Glaive(Mats m)
        {
            var spell = Shop<ProjectileSpell>("Glaive", "Glaive",
                "Poke: a spinning blade flies out and comes back, hitting every enemy it passes both ways.",
                450, SpellTags.Projectile, true,
                PerType("Sun Disc", "Ice Disc", "Briar Ring", "Arc Disc", "Glaive", "Gale Disc"),
                Spread(7f, 5f), Spread(40f, 50f));
            ShopShot(spell, m, 55f, 25f, true, 18f, 10f, 0.7f);
            spell.returns = true;
            return Saved(spell);
        }

        static BarrageSpell Barrage(Mats m)
        {
            var spell = Shop<BarrageSpell>("Barrage", "Barrage",
                "Sustained damage: stand and fire 6 bolts, aiming each one as you go.",
                500, SpellTags.Projectile | SpellTags.Duration | SpellTags.Channel, true,
                PerType("Ember Barrage", "Hail Barrage", "Thorn Spray", "Spark Barrage", "Rapid Fire", "Gust Barrage"),
                Spread(10f, 8f), Spread(60f, 80f));
            ShopShot(spell, m, 25f, 7f, false, 26f, 11f, 0.4f);
            spell.shots = 6;
            spell.interval = 0.2f;
            return Saved(spell);
        }

        static SurgeSpell Surge()
        {
            var spell = Shop<SurgeSpell>("Surge", "Surge",
                "Hold to charge, release a wave: the longer you hold, the further and harder it hits; a full charge pushes.",
                500, SpellTags.AreaOfEffect | SpellTags.Channel, true,
                PerType("Flame Surge", "Frost Surge", "Spore Surge", "Static Surge", "Force Wave", "Gale Surge"),
                Spread(9f, 7f), Spread(50f, 70f));
            spell.targeting = AbilityTargeting.Instant;
            spell.range = 0f;
            spell.areaRadius = 9f;
            spell.damageByRank = new[] { 110f, 150f, 190f, 230f, 270f };
            spell.chargeSeconds = 1.2f;
            spell.holdLimit = 4f;
            spell.chargeSlow = 0.3f;
            spell.coneAngle = 40f;
            spell.minLength = 5f;
            spell.maxLength = 9f;
            spell.minFraction = 0.6f;
            spell.push = 1.5f;
            return Saved(spell);
        }

        static BurstSpell Wither()
        {
            var spell = Shop<BurstSpell>("Wither", "Wither",
                "The answer to healing: enemies in a circle take damage and get half as much from heals and shields for a while.",
                500, SpellTags.AreaOfEffect | SpellTags.Duration, true,
                PerType("Ashfall", "Numbing Frost", "Wither", "Nerve Shock", "Rust Cloud", "Stifle"),
                Spread(12f, 9f), Spread(60f, 70f));
            ShopBurst(spell, 9f, 3f, 0.5f, new[] { 60f, 85f, 110f, 135f, 160f });
            spell.witherSeconds = 5f;
            return Saved(spell);
        }

        static BurstSpell NullField()
        {
            var spell = Shop<BurstSpell>("NullField", "Null Field",
                "Stop a team from casting: enemies in a small circle take damage and are silenced.",
                600, SpellTags.AreaOfEffect, true,
                PerType("Smother", "Still Frost", "Hushing Spores", "Null Field", "Dampening Field", "Vacuum"),
                Spread(16f, 12f), new[] { 80f });
            ShopBurst(spell, 8f, 2.5f, 0.6f, new[] { 40f, 60f, 80f, 100f, 120f });
            spell.silenceByRank = new[] { 1f, 1.1f, 1.2f, 1.3f, 1.5f };
            return Saved(spell);
        }

        static ProjectileSpell Hex(Mats m)
        {
            var spell = Shop<ProjectileSpell>("Hex", "Hex",
                "Take a hero out of the fight: turns the first enemy hero hit into a small critter that can't attack or cast.",
                650, SpellTags.Projectile, false,
                PerType("Salamander Hex", "Snowhare Hex", "Toad Hex", "Moth Hex", "Rat Hex", "Sparrow Hex"),
                Spread(20f, 16f), new[] { 90f });
            ShopShot(spell, m, 0f, 0f, false, 18f, 9f, 0.55f);
            spell.heroesOnly = true;
            spell.hexByRank = new[] { 1f, 1.1f, 1.2f, 1.3f, 1.5f };
            return Saved(spell);
        }

        static LeashSpell Leash(Mats m)
        {
            var spell = Shop<LeashSpell>("Leash", "Leash",
                "Stay close or be stunned: the first enemy hero hit is tethered to you; still near you when it ends, it's hit again and stunned.",
                550, SpellTags.Projectile | SpellTags.Duration, true,
                PerType("Burning Leash", "Frost Leash", "Vine Leash", "Static Leash", "Chain Leash", "Wind Leash"),
                Spread(14f, 11f), new[] { 70f });
            ShopShot(spell, m, 50f, 25f, false, 22f, 9f, 0.5f);
            spell.heroesOnly = true;
            spell.tetherSeconds = 2f;
            spell.tetherRange = 7f;
            spell.again = 0.5f;
            spell.stun = 1f;
            return Saved(spell);
        }

        // ---------- Melee ----------

        static MeleeSpell LeapSlam()
        {
            var spell = Shop<MeleeSpell>("LeapSlam", "Leap Slam",
                "Bruiser engage from above: leap to a spot and slam down, hitting and slowing everything around you.",
                500, SpellTags.Melee | SpellTags.AreaOfEffect | SpellTags.Movement, true,
                PerType("Flame Drop", "Ice Drop", "Root Drop", "Thunder Drop", "Leap Slam", "Sky Drop"),
                Spread(12f, 9f), Spread(60f, 70f));
            ShopMelee(spell, new[] { 80f, 115f, 150f, 185f, 220f });
            spell.range = 6f;
            spell.lunge = true;
            spell.lungeSeconds = 0.4f;
            spell.lungeHeight = 1.5f;
            spell.landingRadius = 2.5f;
            spell.slow = 0.3f;
            spell.slowSeconds = 1.5f;
            return Saved(spell);
        }

        static AuraSpell Whirl()
        {
            var spell = Shop<AuraSpell>("Whirl", "Whirl",
                "Spin through a crowd: for a moment you hit everything around you 3 times while you keep moving.",
                450, SpellTags.Melee | SpellTags.AreaOfEffect | SpellTags.Duration, false,
                PerType("Blaze Spin", "Frost Spin", "Thorn Spin", "Static Spin", "Whirl", "Gale Spin"),
                Spread(9f, 7f), Spread(45f, 60f));
            spell.targeting = AbilityTargeting.Instant;
            spell.range = 0f;
            spell.durationByRank = new[] { 1.5f };
            spell.radius = 2.5f;
            spell.interval = 0.5f;
            spell.damageByRank = new[] { 35f, 48f, 61f, 74f, 87f };
            spell.moveSpeed = 0f;
            spell.burnFraction = 0f;
            spell.slow = 0f;
            return Saved(spell);
        }

        static LatchSpell Latch(Mats m)
        {
            var spell = Shop<LatchSpell>("Latch", "Latch",
                "Pull yourself in: a line that drags you to the first enemy hit; a hero is stunned when you arrive.",
                500, SpellTags.Projectile | SpellTags.Melee | SpellTags.Movement, true,
                PerType("Flare Latch", "Ice Latch", "Vine Latch", "Arc Latch", "Latch", "Wind Latch"),
                Spread(14f, 11f), new[] { 60f });
            ShopShot(spell, m, 60f, 25f, false, 26f, 8f, 0.5f);
            spell.pullSpeed = 22f;
            spell.heroStun = 0.5f;
            return Saved(spell);
        }

        static MeleeSpell Reap()
        {
            var spell = Shop<MeleeSpell>("Reap", "Reap",
                "A finisher that keeps going: a wide strike whose cooldown resets when it kills an enemy hero.",
                550, SpellTags.Melee | SpellTags.AreaOfEffect, true,
                PerType("Ember Reap", "Frost Reap", "Harvest", "Storm Reap", "Reap", "Wind Reap"),
                Spread(10f, 7f), Spread(50f, 65f));
            ShopMelee(spell, new[] { 90f, 125f, 160f, 195f, 230f });
            spell.reach = 3f;
            spell.coneAngle = 90f;
            spell.resetOnHeroKill = true;
            spell.killRefund = 0.3f;
            return Saved(spell);
        }

        static BuffSpell SpikedGuard()
        {
            var spell = Shop<BuffSpell>("SpikedGuard", "Spiked Guard",
                "Make attacking you hurt: take less damage for a while, and every enemy attack on you deals damage back.",
                450, SpellTags.Duration, false,
                PerType("Ember Armor", "Rime Armor", "Thorn Armor", "Static Armor", "Spiked Guard", "Gale Guard"),
                Spread(16f, 12f), new[] { 60f });
            spell.targeting = AbilityTargeting.Instant;
            spell.range = 0f;
            spell.durationByRank = new[] { 4f };
            spell.attackSpeed = 0f;
            spell.attackRange = 0f;
            spell.moveSpeed = 0f;
            spell.damageReductionByRank = new[] { 0.15f };
            spell.thornsByRank = new[] { 20f, 28f, 36f, 44f, 52f };
            spell.thornsHeal = false;
            return Saved(spell);
        }

        static DreadSpell Dread()
        {
            var spell = Shop<DreadSpell>("Dread", "Dread",
                "Make them run: a roar that hurts nearby enemies a little and makes them flee from you.",
                600, SpellTags.Melee | SpellTags.AreaOfEffect, true,
                PerType("Dread Flame", "Chilling Dread", "Panic Spores", "Shock Dread", "Dread", "Terror Gale"),
                Spread(18f, 14f), new[] { 80f });
            spell.targeting = AbilityTargeting.Instant;
            spell.range = 0f;
            spell.radius = 3.5f;
            spell.damageByRank = new[] { 40f, 60f, 80f, 100f, 120f };
            spell.fearByRank = new[] { 1f, 1.1f, 1.2f, 1.3f, 1.5f };
            return Saved(spell);
        }

        // ---------- Any range ----------

        static BlinkSpell Blink()
        {
            var spell = Shop<BlinkSpell>("Blink", "Blink",
                "Pure mobility: teleport a short way toward where you aim, over walls too.",
                500, SpellTags.Movement, false,
                PerType("Flame Blink", "Ice Blink", "Leaf Blink", "Arc Blink", "Blink", "Wind Blink"),
                Spread(16f, 12f), new[] { 50f });
            spell.targeting = AbilityTargeting.Point;
            spell.range = 0f;
            spell.distance = 6f;
            return Saved(spell);
        }

        static PurifySpell Purify()
        {
            var spell = Shop<PurifySpell>("Purify", "Purify",
                "Break free: even while stunned, remove every hold and damage over time from yourself, then you're Unstoppable for a moment.",
                500, SpellTags.Movement, false,
                PerType("Cleansing Fire", "Clear Ice", "Purify", "Discharge", "Shake Off", "Clear Wind"),
                Spread(24f, 16f), new[] { 50f });
            spell.targeting = AbilityTargeting.Instant;
            spell.range = 0f;
            spell.unstoppableSeconds = 1f;
            spell.speed = 0.2f;
            spell.speedSeconds = 1.5f;
            return Saved(spell);
        }

        static LifelineSpell Lifeline()
        {
            var spell = Shop<LifelineSpell>("Lifeline", "Lifeline",
                "Heal over time that's strongest when it's needed: an ally (or you) heals each second, twice as much while low.",
                450, SpellTags.Ally | SpellTags.Duration, false,
                PerType("Kindle", "Soothing Frost", "Regrowth", "Vital Spark", "Field Dressing", "Breath of Life"),
                Spread(12f, 9f), Spread(60f, 80f));
            spell.targeting = AbilityTargeting.Unit;
            spell.unitFilter = UnitTargetFilter.Ally;
            spell.range = 8f;
            spell.healByRank = new[] { 100f, 140f, 180f, 220f, 260f };
            spell.seconds = 4f;
            spell.lowHealth = 0.4f;
            return Saved(spell);
        }

        static SoulLinkSpell SoulLink()
        {
            var spell = Shop<SoulLinkSpell>("SoulLink", "Soul Link",
                "Take hits for an ally: link to an allied hero and take part of the damage they're dealt; held to the end, you both heal.",
                500, SpellTags.Ally | SpellTags.Duration, false,
                PerType("Flame Pact", "Frost Pact", "Root Pact", "Arc Link", "Iron Pact", "Wind Pact"),
                Spread(18f, 14f), new[] { 70f });
            spell.targeting = AbilityTargeting.Unit;
            spell.unitFilter = UnitTargetFilter.Ally;
            spell.range = 8f;
            spell.seconds = 4f;
            spell.breakRange = 10f;
            spell.share = 0.3f;
            spell.healByRank = new[] { 40f, 60f, 80f, 100f, 120f };
            return Saved(spell);
        }

        static SentrySpell Sentry()
        {
            var spell = Shop<SentrySpell>("Sentry", "Sentry",
                "See what's coming: place a ward that gives sight and reveals stealth and traps nearby.",
                300, SpellTags.Duration, false,
                PerType("Watchfire", "Ice Eye", "Watchful Sapling", "Static Sensor", "Sentry", "Wind Chime"),
                Spread(30f, 20f), new[] { 25f });
            spell.targeting = AbilityTargeting.Point;
            spell.range = 6f;
            spell.wardPrefab = s_WardPrefab;
            spell.secondsByRank = new[] { 60f, 70f, 80f, 90f, 100f };
            spell.maxWards = 2;
            return Saved(spell);
        }

        static BurstSpell BlindingFlash()
        {
            var spell = Shop<BurstSpell>("BlindingFlash", "Blinding Flash",
                "Stop the auto-attackers: a flash that hurts enemies in a circle and makes their attacks miss for a while.",
                500, SpellTags.AreaOfEffect | SpellTags.Duration, true,
                PerType("Blinding Flare", "Snow Blind", "Pollen Cloud", "Arc Flash", "Sand Toss", "Dust Devil"),
                Spread(14f, 10f), new[] { 60f });
            ShopBurst(spell, 7f, 3f, 0.25f, new[] { 40f, 60f, 80f, 100f, 120f });
            spell.blindByRank = new[] { 2f, 2.25f, 2.5f, 2.75f, 3f };
            return Saved(spell);
        }
    }
}
