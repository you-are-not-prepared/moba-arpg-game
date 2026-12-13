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
                500, SpellTags.Projectile | SpellTags.Duration, true,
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
                500, SpellTags.AreaOfEffect, true,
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
    }
}
