using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // A timed buff on the caster (Buff): attack speed, attack range, movement speed, less damage taken, more Heat.
    // E.g. Kael's Hawk Eye, Torvald's Unbreakable, Oren's Phoenix Form. Ascension adds duration.
    [CreateAssetMenu(menuName = "MOBA/Spells/Buff Spell", fileName = "BuffSpell")]
    public class BuffSpell : AbilityDefinition
    {
        public override bool DealsDamage => false;

        public float[] durationByRank = { 6f };
        [Tooltip("0.4 = 40% more attack speed.")] public float attackSpeed;
        [Tooltip("Metres added to attack range.")] public float attackRange;
        [Tooltip("0.2 = 20% faster.")] public float moveSpeed;
        [Tooltip("Per rank: 0.4 = takes 40% less damage.")] public float[] damageReductionByRank = { 0f };
        [Tooltip("Extra Heat per attack (Kindled Blade).")] public int heatPerAttack;
        [Tooltip("Unstoppable while it lasts (Unstoppable Force).")] public bool unstoppable;
        [Tooltip("Extras on the caster's attacks while it lasts (pushes, slows, cleaves, chains).")]
        public AttackRiders.Spec riders;
        [Tooltip("Per rank: damage dealt back to every enemy attack that lands (Thornhide). Empty = none.")]
        public float[] thornsByRank = { };
        [Tooltip("The thorns heal the hero for what they deal (Thornhide; not Spiked Guard).")] public bool thornsHeal = true;
        [Tooltip("A TimedBuff key the hero's passive looks for while it lasts (High Voltage). Empty = none.")]
        public string marker;

        void Reset()
        {
            targeting = AbilityTargeting.Instant;
            range = 0f;
        }

        static float ByRank(float[] values, int rank) =>
            values is { Length: > 0 } ? values[Mathf.Clamp(rank - 1, 0, values.Length - 1)] : 0f;

        public float Duration(int rank) => ByRank(durationByRank, rank);
        public float DamageReduction(int rank) => ByRank(damageReductionByRank, rank);

        public override void Execute(in AbilityCastContext context)
        {
            Buff.Apply(context.Caster, Duration(context.Rank) + HeroAscension.DurationBonusOf(context.Caster), new Buff.Stats
            {
                AttackSpeed = attackSpeed,
                AttackRange = attackRange,
                MoveSpeed = moveSpeed,
                DamageReduction = DamageReduction(context.Rank),
                HeatPerAttack = heatPerAttack,
            });
            float seconds = Duration(context.Rank) + HeroAscension.DurationBonusOf(context.Caster);
            if (unstoppable) Unstoppable.Apply(context.Caster, seconds);
            AttackRiders.Spec spec = riders;
            spec.thorns = ByRank(thornsByRank, context.Rank) * context.Modifiers.damageMultiplier;
            spec.thornsType = context.Modifiers.damageType != DamageType.None ? context.Modifiers.damageType : damageType;
            spec.thornsNoHeal = !thornsHeal;
            AttackRiders.Apply(context.Caster, seconds, spec);
            if (!string.IsNullOrEmpty(marker))
                TimedBuff.Apply(context.Caster, marker, seconds, default, showRing: false);
        }

        static string Ordinal(int n) => n switch { 2 => "2nd", 3 => "3rd", _ => $"{n}th" };

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers modifiers)
        {
            var parts = new List<string>();
            if (attackSpeed != 0f) parts.Add($"+{attackSpeed * 100f:0}% attack speed");
            if (attackRange != 0f) parts.Add($"+{attackRange:0.#}m attack range");
            if (moveSpeed != 0f) parts.Add($"+{moveSpeed * 100f:0}% movement speed");
            if (DamageReduction(rank) > 0f) parts.Add($"{DamageReduction(rank) * 100f:0}% less damage taken");
            if (heatPerAttack > 0) parts.Add($"+{heatPerAttack} Heat per attack");
            if (unstoppable) parts.Add("Unstoppable");
            if (riders.push > 0f) parts.Add($"attacks push {riders.push:0.#}m");
            if (riders.slow > 0f) parts.Add($"attacks slow {riders.slow * 100f:0}%");
            if (riders.cleaveEvery > 0) parts.Add($"every {(riders.cleaveEvery == 1 ? "" : Ordinal(riders.cleaveEvery) + " ")}attack also hits everything within {riders.cleaveRadius:0.#}m");
            if (riders.chain > 0) parts.Add($"attacks arc to {riders.chain} more enemies for {riders.chainFraction * 100f:0}%");
            if (ByRank(thornsByRank, rank) > 0f) parts.Add($"enemy attacks on you take {ByRank(thornsByRank, rank) * modifiers.damageMultiplier:0} {DamageWord(modifiers)} back" + (thornsHeal ? ", healing you" : ""));
            return $"For {Duration(rank):0.#}s: " + string.Join(" · ", parts);
        }
    }
}
