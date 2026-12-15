using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Moba
{
    // A hero's ascension tree. At level 6 the player picks a path (one card per path: A, B, C...), which is also
    // the hero's ultimate; that pick decides the later choices, two talents each at levels 11 and 16 that shape the
    // ultimate and the passive: A -> A1/A2 -> A3/A4, C -> C1/C2 -> C3/C4.
    [Serializable]
    public class AscensionTree
    {
        public const int MinPaths = 2;
        // Letters A-D; four cards is also what fits on screen.
        public const int MaxPaths = 4;

        [Tooltip("2-4 paths. Level 6 offers one card per path; the chosen path decides the cards at 11 and 18.")]
        public List<AscensionPath> paths = new();

        public int PathCount => paths?.Count ?? 0;

        public bool IsComplete =>
            PathCount is >= MinPaths and <= MaxPaths && paths.TrueForAll(p => p != null && p.IsComplete);

        public AscensionPath Path(int index) => paths[index];

        public static string Letter(int index) => ((char)('A' + index)).ToString();
    }

    [Serializable]
    public class AscensionPath
    {
        [Tooltip("The ultimate this path gives: picking the path at level 6 puts it in R.")]
        public Abilities.AbilityDefinition ultimate;
        // Picked at level 6; choosing it commits to this path.
        public Talent root = new();
        // Level 11 options.
        public Talent[] second = { new(), new() };
        // Level 16 options.
        public Talent[] third = { new(), new() };

        public bool IsComplete =>
            root.IsSet && second is { Length: 2 } && second[0].IsSet && second[1].IsSet
            && third is { Length: 2 } && third[0].IsSet && third[1].IsSet;
    }

    [Serializable]
    public struct TalentHook
    {
        public string key;
        public float value;
        // Shown with the talent's effects when the flavour text doesn't already say it ("+2m leap").
        public string label;
    }

    // One talent: a name, optional flavour text, and the stat changes it applies when picked (all stack).
    [Serializable]
    public class Talent
    {
        public string id;
        public string name;
        [TextArea] public string flavor;

        [Header("Stats")]
        public float maxHealth;
        public float maxMana;
        public float attackDamage;
        [Tooltip("0.15 = 15% more attack speed.")] public float attackSpeed;
        [Tooltip("0.1 = 10% faster.")] public float moveSpeed;
        [Tooltip("0.1 = all cooldowns 10% shorter.")] public float cooldownReduction;
        [Tooltip("0.2 = the ultimate's cooldown 20% shorter.")] public float ultimateCooldownReduction;
        [Tooltip("0.2 = the ultimate deals (and heals) 20% more.")] public float ultimateDamage;
        [Tooltip("0.2 = the ultimate's area is 20% wider.")] public float ultimateRadius;
        [Tooltip("0.15 = spells deal 15% more damage.")] public float spellDamage;
        [Tooltip("Extra projectiles on projectile spells.")] public int extraProjectiles;
        [Tooltip("Added to the item stat multiplier (0.1 = items give 10% more).")] public float itemStats;

        [Header("Passive and ultimate hooks")]
        [Tooltip("Extra max health gained on each later level-up.")] public float healthPerLevel;
        [Tooltip("Added to an isolation passive's bonus (0.1 = +10% damage to isolated targets).")] public float isolationDamage;
        [Tooltip("Seconds added to timed ultimates (shield wall, haste, zones, buffs, auras).")] public float ultimateDuration;
        [Tooltip("Seconds added to every stun and freeze the hero's spells cause.")] public float stunDuration;
        [Tooltip("Added to a Tailwind passive's speed (0.1 = +10% movement speed).")] public float tailwindSpeed;
        [Tooltip("Seconds added to a Tailwind passive.")] public float tailwindDuration;
        [Tooltip("Attack speed while Tailwind lasts (0.2 = +20%).")] public float tailwindAttackSpeed;
        [Tooltip("Added to a Heat burst's damage.")] public float heatBurstDamage;
        [Tooltip("Added to the slow of a hero's spell hits (0.1 = 10% stronger).")] public float spellSlow;
        [Tooltip("Seconds added to the slow of a hero's spell hits.")] public float spellSlowSeconds;
        [Tooltip("Added to the healing from spell damage (0.1 = 10% more of the damage).")] public float allyHeal;
        [Tooltip("More enemies a charged spell's hit jumps to.")] public int chainJumps;
        [Tooltip("Charged spells come this many casts sooner (every 4th -> every 3rd).")] public int chargeSooner;
        [Tooltip("Permafrost: this many fewer Chill stacks to freeze.")] public int freezeSooner;
        [Tooltip("Charges added to spells with charges (Gale Step).")] public int extraCharges;
        [Tooltip("Bulwark: added to the share of allies' damage taken (0.05 = 5%).")] public float bulwarkShare;
        [Tooltip("Bulwark: metres added to its range.")] public float bulwarkRange;
        [Tooltip("Ambush: seconds off the wait.")] public float ambushSooner;
        [Tooltip("Ambush: added to the bonus (0.1 = +10% damage).")] public float ambushBonus;
        [Tooltip("Ambush: seconds added to the silence.")] public float silenceSeconds;
        [Tooltip("Hunter's Mark: seconds added to marks.")] public float markSeconds;
        [Tooltip("Hunter's Mark: added to the damage bonus on marked heroes (0.05 = +5%).")] public float markDamage;
        [Tooltip("Echo: added to the echo's share of the damage (0.1 = +10%).")] public float echoDamage;
        [Tooltip("Echo: seconds off the echo's delay.")] public float echoSooner;
        [Tooltip("Cauterize: added to the share of burn damage healed (0.15 = +15%).")] public float cauterize;
        [Tooltip("Storm Orbs: orbs added.")] public int extraOrbs;
        [Tooltip("Storm Orbs: seconds added.")] public float orbSeconds;
        [Tooltip("Deploy Turret: turrets that can stand at once, added.")] public int extraTurrets;
        [Tooltip("Deploy Turret: seconds added to turrets.")] public float turretSeconds;
        [Tooltip("Deploy Turret: added to turret damage (0.3 = +30%).")] public float turretDamage;
        [Tooltip("Second Bloom: seconds added to blessings.")] public float blessSeconds;
        [Tooltip("Hero-specific values (a key and an amount each) that the hero's own passive and spells read through " +
                 "HeroAscension.Hook, e.g. \"ironwill_seconds\" = 1. The flavour text says what they do.")]
        public List<TalentHook> hooks = new();

        public void AddHook(string key, float value, string label = null) =>
            hooks.Add(new TalentHook { key = key, value = value, label = label });

        public bool IsSet => !string.IsNullOrEmpty(name);

        // "+150 max health · +15% attack speed", for the choice cards and tooltips.
        public List<string> EffectLines()
        {
            var lines = new List<string>();
            void Flat(float v, string what) { if (v != 0f) lines.Add($"{Signed(v)} {what}"); }
            void Pct(float v, string what) { if (v != 0f) lines.Add($"{Signed(v * 100f)}% {what}"); }
            void Secs(float v, string what) { if (v != 0f) lines.Add($"{Signed(v)}s {what}"); }

            Flat(maxHealth, "max health");
            Flat(healthPerLevel, "max health per level");
            Flat(maxMana, "max mana");
            Flat(attackDamage, "attack damage");
            Pct(attackSpeed, "attack speed");
            Pct(moveSpeed, "movement speed");
            if (cooldownReduction != 0f) lines.Add($"{cooldownReduction * 100f:0.#}% shorter cooldowns");
            if (ultimateCooldownReduction != 0f) lines.Add($"{ultimateCooldownReduction * 100f:0.#}% shorter ultimate cooldown");
            Pct(ultimateDamage, "ultimate damage and healing");
            Pct(ultimateRadius, "ultimate area");
            Pct(spellDamage, "spell damage");
            if (extraProjectiles != 0) lines.Add($"{Signed(extraProjectiles)} projectile{(Math.Abs(extraProjectiles) == 1 ? "" : "s")} on projectile spells");
            Pct(itemStats, "stats from items");
            Pct(isolationDamage, "damage to isolated targets");
            Secs(ultimateDuration, "ultimate duration");
            Secs(stunDuration, "stun duration");
            Pct(tailwindSpeed, "Tailwind movement speed");
            Secs(tailwindDuration, "Tailwind duration");
            Pct(tailwindAttackSpeed, "attack speed during Tailwind");
            Flat(heatBurstDamage, "Heat burst damage");
            Pct(spellSlow, "slow from spell hits");
            Secs(spellSlowSeconds, "slow duration");
            Pct(allyHeal, "of spell damage healed to allies");
            if (chainJumps != 0) lines.Add($"{Signed(chainJumps)} chain jump{(Math.Abs(chainJumps) == 1 ? "" : "s")} on charged spells");
            if (chargeSooner != 0) lines.Add($"charged spells {chargeSooner} cast{(chargeSooner == 1 ? "" : "s")} sooner");
            if (freezeSooner != 0) lines.Add($"freeze at {freezeSooner} fewer Chill");
            if (extraCharges != 0) lines.Add($"{Signed(extraCharges)} charge{(Math.Abs(extraCharges) == 1 ? "" : "s")} on spells with charges");
            Pct(bulwarkShare, "of allies' damage taken by Bulwark");
            if (bulwarkRange != 0f) lines.Add($"{Signed(bulwarkRange)}m Bulwark range");
            if (ambushSooner != 0f) lines.Add($"Ambush ready {ambushSooner:0.##}s sooner");
            Pct(ambushBonus, "Ambush damage");
            Secs(silenceSeconds, "silence duration");
            Secs(markSeconds, "mark duration");
            Pct(markDamage, "damage to marked heroes");
            Pct(echoDamage, "Echo damage");
            if (echoSooner != 0f) lines.Add($"echoes {echoSooner:0.##}s sooner");
            Pct(cauterize, "of burn damage healed by Cauterize");
            if (extraOrbs != 0) lines.Add($"{Signed(extraOrbs)} Storm Orb{(Math.Abs(extraOrbs) == 1 ? "" : "s")}");
            Secs(orbSeconds, "Storm Orbs duration");
            if (extraTurrets != 0) lines.Add($"{Signed(extraTurrets)} turret{(Math.Abs(extraTurrets) == 1 ? "" : "s")} at once");
            Secs(turretSeconds, "turret duration");
            Pct(turretDamage, "turret damage");
            Secs(blessSeconds, "blessing duration");
            if (hooks != null)
                foreach (TalentHook h in hooks)
                    if (!string.IsNullOrEmpty(h.label)) lines.Add(h.label);
            return lines;
        }

        static string Signed(float v) =>
            (v > 0f ? "+" : "") + v.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
