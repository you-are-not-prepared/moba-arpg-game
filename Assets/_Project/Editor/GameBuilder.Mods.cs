using System.Collections.Generic;
using Moba.Abilities;
using Moba.Items;
using UnityEditor;
using UnityEngine;

namespace Moba.EditorTools
{
    // The shop's 30 mods (Version 1.0, game#49; proposal in moba-arpg-ideas spells-and-mods/mvp-mods). First numbers,
    // to be tuned. In shop order: projectile, area, melee, any damaging spell, duration, movement, ally.
    public static partial class GameBuilder
    {
        // Placeholders these replaced; their assets are deleted on rebuild.
        static readonly string[] RemovedMods = { "Mod_Searing" };

        static readonly Color ProjectileModColor = new(0.3f, 0.55f, 0.85f);
        static readonly Color AreaModColor = new(0.85f, 0.55f, 0.2f);
        static readonly Color MeleeModColor = new(0.75f, 0.3f, 0.3f);
        static readonly Color DamageModColor = new(0.6f, 0.35f, 0.75f);
        static readonly Color UtilityModColor = new(0.35f, 0.7f, 0.45f);

        const string ProjectileSpells = "projectile spells";
        const string AreaSpells = "area spells";
        const string DamagingAreaSpells = "area spells that deal damage";
        const string HittingAreaSpells = "area spells that hit (not zones or auras)";
        const string MeleeSpells = "melee spells that deal damage";
        const string DamagingSpells = "spells that hit (not zones, auras or storm clouds)";
        const string AnySpell = "any spell";

        static List<InventoryItem> ShopMods()
        {
            foreach (string id in RemovedMods)
                if (AssetDatabase.LoadAssetAtPath<ModDefinition>($"{ItemsDir}/{id}.asset") != null)
                    AssetDatabase.DeleteAsset($"{ItemsDir}/{id}.asset");

            var mods = new List<InventoryItem>
            {
                // ---------- Projectile ----------
                Mod("Volley", "Volley", 550, ProjectileModColor, "Fires two more projectiles in a fan.",
                    ProjectileRules, mod =>
                    {
                        mod.extraProjectiles = 2;
                        mod.damageMultiplier = 0.8f;
                    }),
                Mod("Fork", "Fork", 650, ProjectileModColor, "Projectiles split in two on their first hit.",
                    ProjectileRules, mod =>
                    {
                        mod.forkCount = 1;
                        mod.forkAngle = 30f;
                    }),
                Mod("Pierce", "Pierce", 450, ProjectileModColor, "Projectiles pass through every enemy in their path.",
                    ProjectileRules, mod =>
                    {
                        mod.pierce = true;
                        mod.damageMultiplier = 0.85f;
                    }),
                Mod("Chain", "Chain", 550, ProjectileModColor, "The first hit jumps on to nearby enemies.",
                    ProjectileRules, mod =>
                    {
                        mod.chainJumps = 2;
                        mod.chainFraction = 0.5f;
                        mod.chainRange = 5f;
                    }),
                Mod("Velocity", "Velocity", 350, ProjectileModColor, "Faster projectiles that fly further.",
                    ProjectileRules, mod =>
                    {
                        mod.projectileSpeedBonus = 0.4f;
                        mod.projectileRangeBonus = 0.25f;
                    }),
                Mod("HeavyShot", "Heavy Shot", 450, ProjectileModColor, "Big, slow projectiles that hit harder.",
                    ProjectileRules, mod =>
                    {
                        mod.projectileSizeBonus = 0.5f;
                        mod.damageMultiplier = 1.3f;
                        mod.projectileSpeedBonus = -0.3f;
                    }),

                // ---------- Area ----------
                Mod("Expanse", "Expanse", 350, AreaModColor, "A bigger area, a little less damage.",
                    mod =>
                    {
                        Area(mod, AreaSpells);
                        mod.radiusMultiplier = 1.3f;
                        mod.damageMultiplier = 0.9f;
                    }),
                Mod("Concentrate", "Concentrate", 350, AreaModColor, "A smaller area that hits much harder.",
                    mod =>
                    {
                        Area(mod, DamagingAreaSpells, damage: true);
                        mod.radiusMultiplier = 0.75f;
                        mod.damageMultiplier = 1.3f;
                    }),
                Mod("Echo", "Echo", 550, AreaModColor, "The spell happens a second time at the same spot.",
                    mod =>
                    {
                        Area(mod, "area spells cast on the ground that hit", damage: true);
                        mod.requiresPointTarget = true;
                        mod.requiresDirectHits = true;
                        mod.echoDelay = 0.8f;
                        mod.echoFraction = 0.5f;
                    }),
                Mod("Shockwave", "Shockwave", 450, AreaModColor, "Hits throw enemies away from the centre.",
                    mod =>
                    {
                        Area(mod, HittingAreaSpells, damage: true);
                        mod.knockback = 1.5f;
                    }),
                Mod("Implosion", "Implosion", 450, AreaModColor, "Hits drag enemies toward the centre.",
                    mod =>
                    {
                        Area(mod, HittingAreaSpells, damage: true);
                        mod.knockback = -1f;
                    }),

                // ---------- Melee ----------
                Mod("Brutal", "Brutal", 450, MeleeModColor, "Raw damage instead of your damage type's effect.",
                    mod =>
                    {
                        Melee(mod, MeleeSpells);
                        mod.damageMultiplier = 1.25f;
                        mod.noTypeEffect = true;
                    }),
                Mod("Reach", "Reach", 450, MeleeModColor, "Longer cones, slams and melee circles.",
                    mod =>
                    {
                        mod.requiredTags = SpellTags.Melee | SpellTags.AreaOfEffect;
                        mod.worksWith = "melee area spells";
                        mod.reachBonus = 1f;
                    }),
                Mod("Rupture", "Rupture", 450, MeleeModColor, "Hits leave enemies bleeding.",
                    mod =>
                    {
                        Melee(mod, MeleeSpells);
                        mod.bleedFraction = 0.4f;
                        mod.bleedSeconds = 4f;
                    }),
                Mod("Sweep", "Sweep", 550, MeleeModColor, "Single-target strikes also hit the enemies around the target.",
                    mod =>
                    {
                        Melee(mod, "single-target melee spells");
                        mod.excludedTags = SpellTags.AreaOfEffect;
                        mod.sweepFraction = 0.5f;
                        mod.sweepRadius = 2f;
                    }),
                Mod("Bloodthirst", "Bloodthirst", 450, MeleeModColor, "Hits heal you.",
                    mod =>
                    {
                        Melee(mod, MeleeSpells);
                        mod.lifesteal = 0.12f;
                    }),

                // ---------- Any damaging spell ----------
                Mod("Infused", "Infused", 550, DamageModColor, "More damage, and your damage type's effect twice as strong.",
                    mod =>
                    {
                        Damaging(mod);
                        mod.damageMultiplier = 1.15f;
                        mod.typeEffectBonus = 1f;
                    }),
                Mod("Finisher", "Finisher", 450, DamageModColor, "Much more damage to badly hurt targets.",
                    mod =>
                    {
                        Damaging(mod);
                        mod.lowHealthBonus = 0.4f;
                        mod.lowHealthBelow = 0.35f;
                    }),
                Mod("Opener", "Opener", 450, DamageModColor, "Much more damage to targets at (nearly) full health.",
                    mod =>
                    {
                        Damaging(mod);
                        mod.highHealthBonus = 0.35f;
                        mod.highHealthAbove = 0.9f;
                    }),
                Mod("Duelist", "Duelist", 450, DamageModColor, "More damage to heroes, less to everything else.",
                    mod =>
                    {
                        Damaging(mod);
                        mod.heroBonus = 0.25f;
                        mod.nonHeroBonus = -0.25f;
                    }),
                Mod("Crippling", "Crippling", 450, DamageModColor, "Hits slow.",
                    mod =>
                    {
                        Damaging(mod);
                        mod.hitSlow = 0.25f;
                        mod.hitSlowSeconds = 1.5f;
                    }),
                Mod("Concussive", "Concussive", 550, DamageModColor, "Hits stun briefly; a longer cooldown.",
                    mod =>
                    {
                        Damaging(mod);
                        mod.glyph = "CS";
                        mod.hitStun = 0.35f;
                        mod.cooldownBonus = 0.3f;
                    }),
                Mod("Weakening", "Weakening", 450, DamageModColor, "Hits make enemies take more damage.",
                    mod =>
                    {
                        Damaging(mod);
                        mod.hitWeaken = 0.1f;
                        mod.hitWeakenSeconds = 3f;
                    }),
                Mod("Quickened", "Quickened", 350, UtilityModColor, "A shorter cooldown, a little less damage.",
                    mod =>
                    {
                        mod.worksWith = AnySpell;
                        mod.cooldownBonus = -0.2f;
                        mod.damageMultiplier = 0.85f;
                    }),
                Mod("Efficient", "Efficient", 350, UtilityModColor, "Costs less mana.",
                    mod =>
                    {
                        mod.worksWith = AnySpell;
                        mod.manaBonus = -0.35f;
                    }),
                Mod("Momentum", "Momentum", 350, UtilityModColor, "A burst of speed after casting.",
                    mod =>
                    {
                        mod.worksWith = AnySpell;
                        mod.afterCastMoveSpeed = 0.25f;
                        mod.afterCastMoveSeconds = 2f;
                    }),

                // ---------- Duration, movement, ally ----------
                Mod("Prolonged", "Prolonged", 550, UtilityModColor, "Zones, damage over time, buffs, shields, stealth and taunts last longer.",
                    mod =>
                    {
                        mod.requiredTags = SpellTags.Duration;
                        mod.worksWith = "spells with a duration";
                        mod.durationBonus = 0.4f;
                    }),
                Mod("Evasive", "Evasive", 450, UtilityModColor, "Take less damage right after a dash, teleport or vanish.",
                    mod =>
                    {
                        mod.requiredTags = SpellTags.Movement;
                        mod.worksWith = "movement spells";
                        mod.afterCastDamageReduction = 0.25f;
                        mod.afterCastSeconds = 2f;
                    }),
                Mod("Bolstering", "Bolstering", 450, UtilityModColor, "Stronger heals and shields.",
                    mod =>
                    {
                        mod.requiredTags = SpellTags.Ally;
                        mod.worksWith = "heals and shields";
                        mod.healBonus = 0.3f;
                    }),
                Mod("Sanctuary", "Sanctuary", 450, UtilityModColor, "Allies you heal or shield take less damage for a while.",
                    mod =>
                    {
                        mod.requiredTags = SpellTags.Ally;
                        mod.worksWith = "heals and shields";
                        mod.allyDamageReduction = 0.15f;
                        mod.allyDamageReductionSeconds = 3f;
                    }),
            };
            // Mods 31-60 (content round 2, game#106).
            mods.AddRange(ShopMods2());
            return mods;
        }

        static void ProjectileRules(ModDefinition mod)
        {
            mod.requiredTags = SpellTags.Projectile;
            mod.worksWith = ProjectileSpells;
        }

        static void Area(ModDefinition mod, string worksWith, bool damage = false)
        {
            mod.requiredTags = SpellTags.AreaOfEffect;
            mod.requiresDamage = damage;
            mod.worksWith = worksWith;
        }

        static void Melee(ModDefinition mod, string worksWith)
        {
            mod.requiredTags = SpellTags.Melee;
            mod.requiresDamage = true;
            mod.worksWith = worksWith;
        }

        static void Damaging(ModDefinition mod)
        {
            mod.requiresDamage = true;
            mod.worksWith = DamagingSpells;
        }

        // Projectile mods: the projectile rules, then the mod's own numbers.
        static ModDefinition Mod(string id, string displayName, int cost, Color color, string description,
            System.Action<ModDefinition> rules, System.Action<ModDefinition> configure) =>
            Mod(id, displayName, cost, color, description, mod =>
            {
                rules(mod);
                configure(mod);
            });

        static ModDefinition Mod(string id, string displayName, int cost, Color color, string description,
            System.Action<ModDefinition> configure)
        {
            var mod = LoadOrCreate<ModDefinition>($"{ItemsDir}/Mod_{id}.asset");
            mod.displayName = displayName;
            mod.description = description;
            mod.cost = Price(cost);
            mod.glyph = GlyphOf(displayName);
            mod.color = TestKindColors ? TestModColor : color;
            // Only what `configure` sets, so re-running reflects the current numbers.
            mod.ResetEffects();
            configure(mod);
            EditorUtility.SetDirty(mod);
            return mod;
        }
    }
}
