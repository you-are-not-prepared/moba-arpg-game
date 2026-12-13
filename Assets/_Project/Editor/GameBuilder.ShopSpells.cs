using System.Collections.Generic;
using Moba.Abilities;
using Moba.Items;
using UnityEditor;
using UnityEngine;

namespace Moba.EditorTools
{
    // The shop's spells for Q/W/E (Version 1.0, game#48; proposal in moba-arpg-ideas spells-and-mods/mvp-shop-spells).
    // All adaptive: each deals the hero's base damage type, takes a name per type and the hero's colours, and its
    // direct hits get the type's effect (TypeEffects). In shop order: ranged, melee, then any range. Bots without
    // full shopping buy the first one (Bolt).
    public static partial class GameBuilder
    {
        // The placeholders these replaced; their assets are deleted on rebuild.
        static readonly string[] RemovedShopSpells = { "Spell_Projectile", "Spell_Burst", "Spell_Cleave", "Spell_Lunge" };

        static List<InventoryItem> ShopSpells(Mats m)
        {
            foreach (string id in RemovedShopSpells)
                if (AssetDatabase.LoadAssetAtPath<AbilityDefinition>($"{ItemsDir}/{id}.asset") != null)
                    AssetDatabase.DeleteAsset($"{ItemsDir}/{id}.asset");

            return new List<InventoryItem>
            {
                // Ranged
                Bolt(m), Lance(m), Eruption(), Blight(m), Miasma(m), Snare(m), Vortex(), Hook(m),
                Seeker(m), Glaive(m), Barrage(m), Surge(), Wither(), NullField(), Hex(m), Leash(m),
                // Melee
                Rend(), Sunder(), Charge(), Challenge(), Shadowstep(), Riposte(), DrainStrike(),
                LeapSlam(), Whirl(), Latch(m), Reap(), SpikedGuard(), Dread(),
                // Any range
                MendingWave(m), Ward(), Rally(), Empower(), Vanish(),
                Blink(), Purify(), Lifeline(), SoulLink(), Sentry(), BlindingFlash(),
            };
        }

        // ---------- Building blocks ----------

        static T Shop<T>(string id, string name, string description, int cost, SpellTags tags, bool typeEffects,
            string[] names, float[] cooldowns, float[] manaCosts) where T : AbilityDefinition
        {
            var glyphs = new string[names.Length];
            for (int i = 0; i < names.Length; i++) glyphs[i] = GlyphOf(names[i]);
            T spell = Adaptive<T>($"Spell_{id}", name, description, cost, GlyphOf(name), names, glyphs);
            spell.tags = tags;
            spell.typeEffects = typeEffects;
            spell.cooldownByRank = cooldowns;
            spell.manaCostByRank = manaCosts;
            spell.areaRadius = 0f;
            return spell;
        }

        // "Frost Shackle" → "FS", "Spark" → "SP".
        static string GlyphOf(string name)
        {
            string[] words = name.Split(' ');
            return words.Length > 1
                ? $"{char.ToUpperInvariant(words[0][0])}{char.ToUpperInvariant(words[1][0])}"
                : name.Substring(0, Mathf.Min(2, name.Length)).ToUpperInvariant();
        }

        static float[] Spread(float first, float last)
        {
            var values = new float[5];
            for (int i = 0; i < 5; i++) values[i] = Mathf.Round(Mathf.Lerp(first, last, i / 4f) * 100f) / 100f;
            return values;
        }

        // A projectile with every shop-spell option cleared.
        static ProjectileSpell ShopShot(ProjectileSpell spell, Mats m, float damage, float perRank, bool pierce, float speed,
            float distance, float size)
        {
            SpellTags tags = spell.tags;
            Shot(spell, damage, perRank, 0f, pierce, speed, distance, size);
            spell.tags = tags;
            spell.launchHeight = 1.2f;
            spell.windup = 0f;
            spell.distanceBonus = 0f;
            spell.rootByRank = new[] { 0f };
            spell.afflictByRank = new[] { 0f };
            spell.afflictSeconds = 5f;
            spell.afflictSpreads = false;
            spell.pullToCaster = false;
            spell.allyHealByRank = new[] { 0f };
            spell.homingLoseRange = 0f;
            spell.returns = false;
            spell.heroesOnly = false;
            spell.hexByRank = new[] { 0f };
            spell.boltMaterial = null;
            spell.projectileMaterial = m.Fire;
            spell.explosionMaterial = m.Explosion;
            return spell;
        }

        static BurstSpell ShopBurst(BurstSpell spell, float range, float radius, float delay, float[] damage)
        {
            spell.targeting = AbilityTargeting.Point;
            spell.range = range;
            spell.radius = radius;
            spell.areaRadius = radius;
            spell.delay = delay;
            spell.damageByRank = damage;
            spell.count = 1;
            spell.stunSeconds = 0f;
            spell.slow = 0f;
            spell.slowSeconds = 2f;
            spell.burnFraction = 0f;
            spell.innerRadius = 0f;
            spell.innerStun = 1f;
            spell.pull = false;
            spell.silenceByRank = new[] { 0f };
            spell.witherSeconds = 0f;
            spell.blindByRank = new[] { 0f };
            return spell;
        }

        static MeleeSpell ShopMelee(MeleeSpell spell, float[] damage)
        {
            spell.targeting = AbilityTargeting.Point;
            spell.range = 0f;
            spell.damageByRank = damage;
            spell.reach = 3f;
            spell.coneAngle = 120f;
            spell.lineLength = 0f;
            spell.lineWidth = 1.5f;
            spell.windup = 0f;
            spell.lunge = false;
            spell.stunSeconds = 0f;
            spell.executeFraction = 0f;
            spell.heatStacks = 0;
            spell.weaken = 0f;
            spell.weakenSeconds = 4f;
            spell.afflictByRank = new[] { 0f };
            spell.afflictSeconds = 4f;
            spell.afflictStacks = 1;
            spell.slow = 0f;
            spell.slowSeconds = 1.5f;
            spell.rootSeconds = 0f;
            spell.resetOnHeroKill = false;
            spell.killRefund = 0f;
            return spell;
        }

        static T Saved<T>(T spell) where T : Object
        {
            EditorUtility.SetDirty(spell);
            return spell;
        }

        // ---------- Ranged ----------

        static ProjectileSpell Bolt(Mats m)
        {
            var spell = Shop<ProjectileSpell>("Bolt", "Bolt",
                "Poke. A fast, narrow projectile that hits the first enemy in its path.",
                400, SpellTags.Projectile, true,
                PerType("Firebolt", "Frostbolt", "Thorn Dart", "Spark", "Arrow", "Wind Dart"),
                Spread(3f, 2f), Spread(25f, 33f));
            ShopShot(spell, m, 70f, 30f, false, 24f, 13f, 0.5f);
            return Saved(spell);
        }

        static ProjectileSpell Lance(Mats m)
        {
            var spell = Shop<ProjectileSpell>("Lance", "Lance",
                "Sniper. A short wind-up, then a very fast piercing line that hits harder the further it flies.",
                550, SpellTags.Projectile, true,
                PerType("Solar Lance", "Glacial Spear", "Briar Spear", "Lightning Lance", "Ballista Bolt", "Piercing Gale"),
                Spread(10f, 8f), Spread(60f, 80f));
            ShopShot(spell, m, 90f, 40f, true, 40f, 18f, 0.45f);
            spell.windup = 0.35f;
            spell.distanceBonus = 0.4f;
            return Saved(spell);
        }

        static BurstSpell Eruption()
        {
            var spell = Shop<BurstSpell>("Eruption", "Eruption",
                "Area burst with a bullseye: marks a circle that erupts, stunning enemies in the middle and slowing the rest.",
                500, SpellTags.AreaOfEffect, true,
                PerType("Eruption", "Ice Burst", "Root Burst", "Thunderclap", "Boulder Drop", "Downdraft"),
                Spread(9f, 7f), Spread(60f, 80f));
            ShopBurst(spell, 10f, 3f, 0.8f, new[] { 90f, 125f, 160f, 195f, 230f });
            spell.innerRadius = 1.2f;
            spell.innerStun = 1f;
            spell.slow = 0.3f;
            spell.slowSeconds = 1.5f;
            return Saved(spell);
        }

        static ProjectileSpell Blight(Mats m)
        {
            var spell = Shop<ProjectileSpell>("Blight", "Blight",
                "Damage over time that spreads: curses the first enemy hit; if it dies cursed, the curse jumps to the nearest enemy.",
                450, SpellTags.Projectile | SpellTags.Duration, true,
                PerType("Immolate", "Frostbite", "Venom", "Overload", "Barbed Shot", "Suffocate"),
                Spread(7f, 5f), Spread(45f, 65f));
            ShopShot(spell, m, 20f, 0f, false, 20f, 12f, 0.55f);
            spell.afflictByRank = new[] { 120f, 165f, 210f, 255f, 300f };
            spell.afflictSeconds = 5f;
            spell.afflictSpreads = true;
            return Saved(spell);
        }

        static ZoneSpell Miasma(Mats m)
        {
            var spell = Shop<ZoneSpell>("Miasma", "Miasma",
                "Zone control: covers an area that damages and slows the enemies inside every second.",
                500, SpellTags.AreaOfEffect | SpellTags.Duration, false,
                PerType("Scorched Earth", "Hoarfrost", "Miasma", "Static Field", "Caltrops", "Dust Storm"),
                Spread(12f, 10f), Spread(70f, 90f));
            spell.targeting = AbilityTargeting.Point;
            spell.range = 9f;
            spell.radius = 3f;
            spell.areaRadius = 3f;
            spell.delay = 0f;
            spell.durationByRank = new[] { 4f };
            spell.freezeByRank = new[] { 0f };
            spell.enemySlow = 0.2f;
            spell.enemyDamagePerSecond = 0f;
            spell.enemyDamagePerSecondByRank = new[] { 30f, 40f, 50f, 60f, 70f };
            spell.allyHealByRank = new[] { 0f };
            spell.allyMoveSpeed = 0f;
            spell.warningMaterial = m.FrostWarning;
            spell.zoneMaterial = m.FrostField;
            return Saved(spell);
        }

        static ProjectileSpell Snare(Mats m)
        {
            var spell = Shop<ProjectileSpell>("Snare", "Snare",
                "Lockdown: a slower projectile that roots the first enemy hit (it can still attack and cast).",
                550, SpellTags.Projectile, true,
                PerType("Cinder Chain", "Frost Shackle", "Entangle", "Static Bind", "Bola", "Air Shackle"),
                Spread(13f, 10f), new[] { 70f });
            ShopShot(spell, m, 50f, 25f, false, 16f, 12f, 0.6f);
            spell.rootByRank = new[] { 1.2f, 1.3f, 1.4f, 1.5f, 1.6f };
            return Saved(spell);
        }

        static BurstSpell Vortex()
        {
            var spell = Shop<BurstSpell>("Vortex", "Vortex",
                "Group the enemy up: marks a circle; after a moment every enemy inside is pulled to the centre, hit and slowed.",
                600, SpellTags.AreaOfEffect, true,
                PerType("Firewhirl", "Maelstrom", "Grasping Vines", "Magnetize", "Gravity Well", "Vortex"),
                Spread(16f, 12f), new[] { 90f });
            ShopBurst(spell, 9f, 3.5f, 0.6f, new[] { 60f, 90f, 120f, 150f, 180f });
            spell.pull = true;
            spell.slow = 0.4f;
            spell.slowSeconds = 1f;
            return Saved(spell);
        }

        static ProjectileSpell Hook(Mats m)
        {
            var spell = Shop<ProjectileSpell>("Hook", "Hook",
                "Playmaker: a narrow projectile that pulls the first enemy hit to you.",
                600, SpellTags.Projectile, true,
                PerType("Ember Chain", "Ice Hook", "Vine Lash", "Arc Tether", "Grappling Hook", "Downwind"),
                Spread(16f, 12f), new[] { 80f });
            ShopShot(spell, m, 60f, 25f, false, 22f, 12f, 0.5f);
            spell.pullToCaster = true;
            return Saved(spell);
        }

        // ---------- Melee ----------

        static MeleeSpell Rend()
        {
            var spell = Shop<MeleeSpell>("Rend", "Rend",
                "A quick strike in front of you; enemies hit bleed, up to 3 bleeds on the same target.",
                400, SpellTags.Melee | SpellTags.AreaOfEffect | SpellTags.Duration, true,
                PerType("Searing Cut", "Rime Cut", "Thorn Rake", "Shock Slash", "Rend", "Razor Wind"),
                Spread(3f, 2f), Spread(20f, 30f));
            ShopMelee(spell, new[] { 40f, 55f, 70f, 85f, 100f });
            spell.coneAngle = 60f;
            spell.afflictByRank = new[] { 60f, 80f, 100f, 120f, 140f };
            spell.afflictSeconds = 4f;
            spell.afflictStacks = 3;
            return Saved(spell);
        }

        static MeleeSpell Sunder()
        {
            var spell = Shop<MeleeSpell>("Sunder", "Sunder",
                "Bruiser opener: a wind-up, then a slam along a line that stuns and makes enemies take more damage.",
                550, SpellTags.Melee | SpellTags.AreaOfEffect, true,
                PerType("Magma Slam", "Glacier Slam", "Earthsplitter", "Thunder Slam", "Sunder", "Sky Hammer"),
                Spread(11f, 8f), Spread(60f, 80f));
            ShopMelee(spell, new[] { 100f, 140f, 180f, 220f, 260f });
            spell.lineLength = 5f;
            spell.lineWidth = 1.5f;
            spell.windup = 0.4f;
            spell.stunSeconds = 0.75f;
            spell.weaken = 0.15f;
            spell.weakenSeconds = 4f;
            return Saved(spell);
        }

        static ChargeSpell Charge()
        {
            var spell = Shop<ChargeSpell>("Charge", "Charge",
                "Tank engage: rush forward and stun the first enemy hero you reach; creeps in the way are pushed aside.",
                550, SpellTags.Melee | SpellTags.Movement, true,
                PerType("Blazing Charge", "Frost Rush", "Stampede", "Thunder Rush", "Charge", "Gale Rush"),
                Spread(16f, 12f), new[] { 70f });
            spell.targeting = AbilityTargeting.Point;
            spell.range = 0f;
            spell.damageByRank = new[] { 70f, 95f, 120f, 145f, 170f };
            spell.distance = 8f;
            spell.speed = 20f;
            spell.stunSeconds = 1f;
            spell.damageReduction = 0.3f;
            spell.hitRadius = 0.6f;
            return Saved(spell);
        }

        static TauntSpell Challenge()
        {
            var spell = Shop<TauntSpell>("Challenge", "Challenge",
                "Tank: a roar that makes nearby enemies attack only you, while you take less damage.",
                600, SpellTags.Melee | SpellTags.AreaOfEffect | SpellTags.Duration, false,
                PerType("Ember Roar", "Frost Roar", "Wild Roar", "Thunder Roar", "Challenge", "Howling Gale"),
                Spread(18f, 14f), new[] { 80f });
            spell.targeting = AbilityTargeting.Instant;
            spell.range = 0f;
            spell.radius = 4f;
            spell.tauntByRank = new[] { 1.25f, 1.4f, 1.5f, 1.6f, 1.75f };
            spell.damageReduction = 0.3f;
            spell.damageReductionSeconds = 4f;
            return Saved(spell);
        }

        static BlinkStrikeSpell Shadowstep()
        {
            var spell = Shop<BlinkStrikeSpell>("Shadowstep", "Shadowstep",
                "Assassin: teleport behind an enemy; your next attack deals bonus damage plus some of its missing health.",
                550, SpellTags.Melee | SpellTags.Movement, true,
                PerType("Flame Step", "Frost Step", "Thicket Step", "Blink Strike", "Shadowstep", "Wind Step"),
                Spread(14f, 10f), new[] { 60f });
            spell.targeting = AbilityTargeting.Unit;
            spell.unitFilter = UnitTargetFilter.Enemy;
            spell.range = 7f;
            spell.bonusByRank = new[] { 60f, 90f, 120f, 150f, 180f };
            spell.missingHealth = 0.1f;
            spell.window = 3f;
            return Saved(spell);
        }

        static ParrySpell Riposte()
        {
            var spell = Shop<ParrySpell>("Riposte", "Riposte",
                "Duelist: block all damage for a moment; if a hero hit you, strike back around you and stun.",
                500, SpellTags.Melee | SpellTags.AreaOfEffect, true,
                PerType("Ember Parry", "Ice Parry", "Bark Parry", "Static Parry", "Riposte", "Wind Parry"),
                Spread(14f, 10f), new[] { 50f });
            spell.targeting = AbilityTargeting.Instant;
            spell.range = 0f;
            spell.damageByRank = new[] { 80f, 120f, 160f, 200f, 240f };
            spell.stanceSeconds = 1f;
            spell.slowDuringStance = 0.5f;
            spell.radius = 3f;
            spell.blockedFraction = 0.25f;
            spell.stunSeconds = 1f;
            spell.refund = 0.5f;
            return Saved(spell);
        }

        static StrikeSpell DrainStrike()
        {
            var spell = Shop<StrikeSpell>("DrainStrike", "Drain Strike",
                "Melee sustain: strike an enemy and heal for part of the damage, more against heroes.",
                450, SpellTags.Melee, true,
                PerType("Cinder Drain", "Frost Siphon", "Life Drain", "Siphon Strike", "Bloodletting", "Breath Thief"),
                Spread(8f, 6f), Spread(40f, 60f));
            spell.targeting = AbilityTargeting.Unit;
            spell.unitFilter = UnitTargetFilter.Enemy;
            spell.range = 2.5f;
            spell.damageByRank = new[] { 80f, 120f, 160f, 200f, 240f };
            spell.heroLifesteal = 0.5f;
            spell.otherLifesteal = 0.25f;
            return Saved(spell);
        }

        // ---------- Any range ----------

        static ProjectileSpell MendingWave(Mats m)
        {
            var spell = Shop<ProjectileSpell>("MendingWave", "Mending Wave",
                "Support: a wide wave that passes through everything, healing allied heroes and damaging enemies.",
                500, SpellTags.Projectile | SpellTags.Ally, true,
                PerType("Phoenix Wave", "Tidal Mend", "Verdant Wave", "Galvanic Wave", "Mending Wave", "Zephyr"),
                Spread(10f, 8f), Spread(70f, 90f));
            ShopShot(spell, m, 50f, 25f, true, 16f, 12f, 2f);
            spell.allyHealByRank = new[] { 60f, 85f, 110f, 135f, 160f };
            return Saved(spell);
        }

        static ShieldSpell Ward()
        {
            var spell = Shop<ShieldSpell>("Ward", "Ward",
                "Protect a carry, or yourself: a shield that bursts on nearby enemies when it breaks or runs out.",
                500, SpellTags.Ally | SpellTags.Duration, false,
                PerType("Flame Ward", "Ice Barrier", "Barkskin", "Static Shield", "Iron Ward", "Wind Ward"),
                Spread(12f, 9f), Spread(60f, 80f));
            spell.targeting = AbilityTargeting.Unit;
            spell.unitFilter = UnitTargetFilter.Ally;
            spell.range = 8f;
            spell.shieldByRank = new[] { 80f, 120f, 160f, 200f, 240f };
            spell.seconds = 3f;
            spell.burstFraction = 0.5f;
            spell.burstRadius = 2.5f;
            return Saved(spell);
        }

        static RallySpell Rally()
        {
            var spell = Shop<RallySpell>("Rally", "Rally",
                "Team engage or escape: you and nearby allied heroes run faster for a moment and attack faster.",
                450, SpellTags.Ally | SpellTags.Duration | SpellTags.AreaOfEffect, false,
                PerType("Battle Fervor", "Cold Resolve", "Wild Call", "Overcharge", "Rally", "Fair Winds"),
                Spread(20f, 16f), new[] { 80f });
            spell.targeting = AbilityTargeting.Instant;
            spell.range = 0f;
            spell.radius = 7f;
            spell.seconds = 4f;
            spell.moveSpeed = 0.3f;
            spell.moveSpeedSeconds = 2.5f;
            spell.attackSpeedByRank = new[] { 0.2f, 0.25f, 0.3f, 0.35f, 0.4f };
            return Saved(spell);
        }

        static EmpowerSpell Empower()
        {
            var spell = Shop<EmpowerSpell>("Empower", "Empower",
                "For heroes who win with attacks: faster attacks that deal bonus damage of your type, and every third one splashes.",
                500, SpellTags.Duration, false,
                PerType("Flaming Edge", "Frost Edge", "Venom Edge", "Charged Edge", "Keen Edge", "Wind Edge"),
                Spread(14f, 10f), new[] { 50f });
            spell.targeting = AbilityTargeting.Instant;
            spell.range = 0f;
            spell.seconds = 5f;
            spell.attackSpeed = 0.2f;
            spell.bonusByRank = new[] { 20f, 30f, 40f, 50f, 60f };
            spell.splashEvery = 3;
            spell.splashRadius = 2f;
            return Saved(spell);
        }

        static StealthSpell Vanish()
        {
            var spell = Shop<StealthSpell>("Vanish", "Vanish",
                "Ambush and escape: turn invisible to enemies and move faster; your first hit out of stealth deals more and slows.",
                600, SpellTags.Movement | SpellTags.Duration, false,
                PerType("Smokescreen", "Frost Mist", "Camouflage", "Flicker", "Vanish", "Fade"),
                Spread(24f, 18f), new[] { 70f });
            spell.targeting = AbilityTargeting.Instant;
            spell.range = 0f;
            spell.secondsByRank = new[] { 3f, 3.25f, 3.5f, 3.75f, 4f };
            spell.moveSpeed = 0.25f;
            spell.ambushBonus = 0.3f;
            spell.ambushSlow = 0.4f;
            spell.ambushSlowSeconds = 1.5f;
            return Saved(spell);
        }
    }
}
