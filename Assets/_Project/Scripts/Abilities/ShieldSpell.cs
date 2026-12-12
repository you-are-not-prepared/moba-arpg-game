using UnityEngine;

namespace Moba.Abilities
{
    // Shields an allied hero, or the caster (Ward). When the shield breaks or runs out it bursts on the enemies around
    // that hero for a share of its size.
    [CreateAssetMenu(menuName = "MOBA/Spells/Shield Spell", fileName = "ShieldSpell")]
    public class ShieldSpell : AbilityDefinition
    {
        public override bool DealsDamage => false;

        public float[] shieldByRank = { 80f, 120f, 160f, 200f, 240f };
        public float seconds = 3f;
        [Tooltip("The burst deals this share of the shield's size.")]
        public float burstFraction = 0.5f;
        public float burstRadius = 2.5f;

        void Reset()
        {
            tags = SpellTags.Ally | SpellTags.Duration;
            targeting = AbilityTargeting.Unit;
            unitFilter = UnitTargetFilter.Ally;
            range = 8f;
        }

        public float ShieldAt(int rank) => ValueAt(shieldByRank, rank);

        public override bool IsValidTarget(Unit caster, Unit target) =>
            base.IsValidTarget(caster, target) && target.kind == UnitKind.Hero;

        public override void Execute(in AbilityCastContext context)
        {
            Unit target = context.Target != null ? context.Target : context.Caster;
            SpellLook.Play(SpellLookKind.Pulse, context.Modifiers.damageType, context.Caster, target.transform.position, Vector3.zero, 1.5f, 0f);
            SpellModifiers m = context.Modifiers;
            float duration = m.Duration(seconds + HeroAscension.DurationBonusOf(context.Caster));
            if (m.allyDamageReduction > 0f)
                TimedBuff.Apply(target, "sanctuary", m.allyDamageReductionSeconds, new TimedBuff.Stats { DamageReduction = m.allyDamageReduction });
            Shield.Apply(target, context.Caster, m.Heal(ShieldAt(context.Rank)), duration,
                context.Modifiers.damageType, burstFraction, burstRadius);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"shields an allied hero (or you) for {m.Heal(ShieldAt(rank)):0} for {m.Duration(seconds):0.#}s · when it breaks or ends, " +
            $"{m.Heal(ShieldAt(rank)) * burstFraction:0} {DamageWord(m)} to enemies within {burstRadius:0.#}m";
    }
}
