using UnityEngine;

namespace Moba.Abilities
{
    // For a while the caster's basic attacks are faster and deal bonus damage of its type, and every few attacks also
    // hit the enemies around the target (Empower).
    [CreateAssetMenu(menuName = "MOBA/Spells/Empower Spell", fileName = "EmpowerSpell")]
    public class EmpowerSpell : AbilityDefinition
    {
        public override bool DealsDamage => false;

        public float seconds = 5f;
        [Tooltip("0.2 = 20% more attack speed.")]
        public float attackSpeed = 0.2f;
        public float[] bonusByRank = { 20f, 30f, 40f, 50f, 60f };
        [Tooltip("Every this many attacks, the bonus also hits enemies within splashRadius of the target.")]
        public int splashEvery = 3;
        public float splashRadius = 2f;

        void Reset()
        {
            tags = SpellTags.Duration;
            targeting = AbilityTargeting.Instant;
            range = 0f;
        }

        public float BonusAt(int rank) => ValueAt(bonusByRank, rank);

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            float duration = context.Modifiers.Duration(seconds + HeroAscension.DurationBonusOf(caster));
            SpellLook.Play(SpellLookKind.Pulse, context.Modifiers.damageType, caster, caster.transform.position, Vector3.zero, 1.5f, 0f);
            TimedBuff.Apply(caster, "empower", duration, new TimedBuff.Stats { AttackSpeed = attackSpeed });
            AttackBonus.Apply(caster, "empower", duration, BonusAt(context.Rank) * context.Modifiers.damageMultiplier,
                context.Modifiers.damageType, splashEvery: splashEvery, splashRadius: splashRadius);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"for {m.Duration(seconds):0.#}s: +{attackSpeed * 100f:0}% attack speed, attacks deal {BonusAt(rank) * m.damageMultiplier:0} more " +
            $"{DamageWord(m)} · every {splashEvery}rd attack also hits enemies within {splashRadius:0.#}m of the target";
    }
}
