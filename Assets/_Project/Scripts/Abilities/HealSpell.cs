using UnityEngine;

namespace Moba.Abilities
{
    // Heals an allied hero (unit-targeted, Maela's Mending Seed), or with `area` every allied hero around the caster.
    // With `blessSecondsByRank` it also blesses the target (Second Bloom, see Blessing). Spell damage bonuses (and
    // ultimate talents) raise the healing too.
    [CreateAssetMenu(menuName = "MOBA/Spells/Heal Spell", fileName = "HealSpell")]
    public class HealSpell : AbilityDefinition
    {
        public override bool DealsDamage => false;

        public float[] healByRank = { 80f, 110f, 140f, 170f, 200f };
        [Tooltip("Heal every allied hero within `radius` of the caster instead of one target.")]
        public bool area;
        public float radius = 12f;
        [Tooltip("Second Bloom: seconds the target is blessed (a killing hit leaves it at 1 health and heals it). Empty = none.")]
        public float[] blessSecondsByRank;
        [Tooltip("Of max health, healed when the blessing saves the target.")]
        public float blessHeal = 0.3f;

        void Reset()
        {
            targeting = AbilityTargeting.Unit;
            unitFilter = UnitTargetFilter.Ally;
            range = 7f;
        }

        public float HealAt(int rank) =>
            healByRank is { Length: > 0 } ? healByRank[Mathf.Clamp(rank - 1, 0, healByRank.Length - 1)] : 0f;

        public override bool IsValidTarget(Unit caster, Unit target) =>
            base.IsValidTarget(caster, target) && target.kind == UnitKind.Hero;

        public float BlessSecondsAt(int rank, in SpellModifiers m) =>
            blessSecondsByRank is { Length: > 0 }
                ? m.Duration(blessSecondsByRank[Mathf.Clamp(rank - 1, 0, blessSecondsByRank.Length - 1)]) + BlessTalent(m)
                : 0f;

        static float BlessTalent(in SpellModifiers m) => m.blessBonusSeconds;

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            float bless = BlessSecondsAt(context.Rank, context.Modifiers);
            if (bless > 0f && context.Target != null)
                Blessing.Apply(context.Target, bless + HeroAscension.DurationBonusOf(caster), blessHeal, caster);
            float heal = context.Modifiers.Heal(HealAt(context.Rank) * context.Modifiers.damageMultiplier);
            if (!area)
            {
                Heal(caster, context.Target, heal, context.Modifiers);
                return;
            }
            float r = context.Modifiers.Radius(radius);
            foreach (Unit u in Unit.All)
            {
                if (u.kind != UnitKind.Hero || u.IsEnemyOf(caster) || !u.IsAlive) continue;
                Vector3 d = u.transform.position - caster.transform.position;
                d.y = 0f;
                if (d.magnitude <= r) Heal(caster, u, heal, context.Modifiers);
            }
        }

        static void Heal(Unit caster, Unit target, float amount, in SpellModifiers m)
        {
            if (target == null || !target.IsAlive) return;
            target.Heal(amount * RenewalPassive.Multiplier(caster, target));
            if (m.allyDamageReduction > 0f)
                TimedBuff.Apply(target, "sanctuary", m.allyDamageReductionSeconds, new TimedBuff.Stats { DamageReduction = m.allyDamageReduction });
            SpellLook.Play(SpellLookKind.Explosion, m.damageType, caster, target.transform.position, Vector3.zero, 1.2f, 0f);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            blessSecondsByRank is { Length: > 0 }
                ? $"blesses an allied hero for {BlessSecondsAt(rank, m):0.#}s: a killing hit leaves them at 1 health and heals {blessHeal * 100f:0}% of their max health"
                    + (HealAt(rank) > 0f ? $", and heals them for {HealAt(rank) * m.damageMultiplier:0} now" : "")
                : area
                ? $"heals every allied hero within {m.Radius(radius):0.#}m for {HealAt(rank) * m.damageMultiplier:0}"
                : $"heals an allied hero for {HealAt(rank) * m.damageMultiplier:0}";
    }
}
