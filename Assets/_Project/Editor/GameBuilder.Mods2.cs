using System.Collections.Generic;
using Moba.Abilities;
using Moba.Items;

namespace Moba.EditorTools
{
    // Mods 31-60 (content round 2, game#106; proposal in moba-arpg-ideas spells-and-mods/thirty-more-mods). First
    // numbers, to be tuned. Same shop groups as the first 30.
    public static partial class GameBuilder
    {
        static List<InventoryItem> ShopMods2() => new()
        {
            // ---------- Projectile ----------
            Mod("Detonate", "Detonate", 550, ProjectileModColor, "A projectile's first hit also explodes on everything around the target.",
                ProjectileRules, mod =>
                {
                    mod.requiresDamage = true;
                    mod.worksWith = "projectile spells that deal damage (does nothing with Pierce)";
                    mod.detonateFraction = 0.4f;
                    mod.detonateRadius = 2f;
                }),
            Mod("Farshot", "Farshot", 450, ProjectileModColor, "More damage the further the projectile has flown.",
                ProjectileRules, mod =>
                {
                    mod.requiresDamage = true;
                    mod.worksWith = "projectile spells that deal damage";
                    mod.farshotBonus = 0.3f;
                }),
            Mod("Rebound", "Rebound", 550, ProjectileModColor, "A projectile that reaches its range flies back to you.",
                ProjectileRules, mod =>
                {
                    mod.worksWith = "projectile spells, not Seeker or Glaive (they already follow or return)";
                    mod.excludedTraits = SpellTraits.Homes | SpellTraits.Returns;
                    mod.reboundFraction = 0.5f;
                }),
            Mod("Guided", "Guided", 450, ProjectileModColor, "Projectiles curve toward the nearest enemy in front of them.",
                ProjectileRules, mod =>
                {
                    mod.worksWith = "projectile spells, not Seeker (it already follows its target)";
                    mod.excludedTraits = SpellTraits.Homes;
                    mod.guideDegrees = 60f;
                }),

            // ---------- Area ----------
            Mod("Epicentre", "Epicentre", 350, AreaModColor, "Enemies in the middle of the area take more damage.",
                mod =>
                {
                    Area(mod, HittingAreaSpells, damage: true);
                    mod.requiredTraits = SpellTraits.AreaHits;
                    mod.epicentreBonus = 0.3f;
                    mod.epicentreInner = 0.4f;
                }),
            Mod("Primed", "Primed", 350, AreaModColor, "The area lands later, and harder.",
                mod =>
                {
                    Area(mod, "area spells that land after a warning (the Burst spells)", damage: true);
                    mod.requiresPointTarget = true;
                    mod.requiredTraits = SpellTraits.DelayedArea;
                    mod.primedDelay = 0.5f;
                    mod.damageMultiplier = 1.35f;
                }),
            Mod("Aftermath", "Aftermath", 450, AreaModColor, "The ground the spell hit slows enemies for a while.",
                mod =>
                {
                    Area(mod, HittingAreaSpells, damage: true);
                    mod.requiredTraits = SpellTraits.AreaHits;
                    mod.aftermathSlow = 0.25f;
                    mod.aftermathSeconds = 2f;
                }),

            // ---------- Melee ----------
            Mod("WideArc", "Wide Arc", 350, MeleeModColor, "Wider cones.",
                mod =>
                {
                    mod.requiredTraits = SpellTraits.Cone;
                    mod.worksWith = "cone spells";
                    mod.coneAngleBonus = 40f;
                }),
            Mod("FollowThrough", "Follow-through", 450, MeleeModColor, "Your next attack after the spell hits harder.",
                mod =>
                {
                    Melee(mod, MeleeSpells);
                    mod.followThrough = 0.25f;
                    mod.followThroughSeconds = 3f;
                }),
            Mod("Relentless", "Relentless", 450, MeleeModColor, "Killing with the spell gives back part of its cooldown.",
                mod =>
                {
                    Melee(mod, "melee spells that deal damage, not Reap (it already resets)");
                    mod.excludedTraits = SpellTraits.KillReset;
                    mod.relentlessHero = 0.5f;
                    mod.relentlessOther = 0.1f;
                }),

            // ---------- Channel ----------
            Mod("Nimble", "Nimble", 350, UtilityModColor, "Move while channelling.",
                mod =>
                {
                    Channelled(mod);
                    mod.channelMove = 0.6f;
                }),
            Mod("Quickdraw", "Quickdraw", 350, UtilityModColor, "Faster channels and charges.",
                mod =>
                {
                    Channelled(mod);
                    mod.channelSpeed = 0.3f;
                }),
            Mod("Focused", "Focused", 650, UtilityModColor, "Nothing stops your channel.",
                mod =>
                {
                    Channelled(mod);
                    mod.focused = true;
                    mod.focusedReduction = 0.15f;
                }),

            // ---------- Any damaging spell ----------
            Mod("Marking", "Marking", 450, DamageModColor, "Heroes you hit are revealed to your team.",
                mod =>
                {
                    Damaging(mod);
                    mod.markSeconds = 3f;
                }),
            Mod("Culling", "Culling", 550, DamageModColor, "Kills enemy heroes left nearly dead.",
                mod =>
                {
                    Damaging(mod);
                    mod.cullBelow = 0.06f;
                }),
            Mod("Withering", "Withering", 450, DamageModColor, "Enemies you hit get less from heals and shields.",
                mod =>
                {
                    Damaging(mod);
                    mod.witherSeconds = 3f;
                    mod.witherTaken = 0.7f;
                }),
            Mod("Contagion", "Contagion", 450, DamageModColor, "Your damage over time jumps on when its target dies.",
                mod =>
                {
                    mod.requiresDamage = true;
                    mod.requiredTraits = SpellTraits.DamageOverTime;
                    mod.worksWith = "spells with damage over time of their own (Blight, Rend)";
                    mod.contagionRange = 4f;
                }),
            Mod("ManaLeech", "Mana Leech", 350, DamageModColor, "Hitting a hero gives mana back.",
                mod =>
                {
                    Damaging(mod);
                    mod.manaLeech = 0.04f;
                }),
            Mod("Shieldbreaker", "Shieldbreaker", 450, DamageModColor, "Double damage to shields.",
                mod =>
                {
                    Damaging(mod);
                    mod.shieldBonus = 1f;
                }),

            // ---------- Ally ----------
            Mod("Hastening", "Hastening", 350, UtilityModColor, "Allies you heal, shield or buff move faster.",
                mod =>
                {
                    mod.requiredTags = SpellTags.Ally;
                    mod.worksWith = "heals, shields and buffs on allies";
                    mod.allyHaste = 0.25f;
                    mod.allyHasteSeconds = 2f;
                }),
            Mod("Overflow", "Overflow", 450, UtilityModColor, "Healing past full health becomes a shield.",
                mod =>
                {
                    mod.requiredTraits = SpellTraits.Heals;
                    mod.worksWith = "heals";
                    mod.overflow = 0.3f;
                    mod.overflowSeconds = 3f;
                }),
        };

        static void Channelled(ModDefinition mod)
        {
            mod.requiredTags = SpellTags.Channel;
            mod.worksWith = "spells you channel or hold (Barrage, Surge, Long Draw, Horizon Shot)";
        }
    }
}
