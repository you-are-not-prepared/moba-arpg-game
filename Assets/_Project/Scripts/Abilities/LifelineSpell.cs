using UnityEngine;

namespace Moba.Abilities
{
    // Lifeline (shop): heals an allied hero (or the caster) over `seconds`, once a second; each tick is doubled while
    // the hero is below `lowHealth` of its max health. A new Lifeline on the same hero replaces the old one.
    [CreateAssetMenu(menuName = "MOBA/Spells/Lifeline Spell", fileName = "LifelineSpell")]
    public class LifelineSpell : AbilityDefinition
    {
        public float[] healByRank = { 100f, 140f, 180f, 220f, 260f };
        public float seconds = 4f;
        public float lowHealth = 0.4f;

        public override bool DealsDamage => false;
        public override SpellTraits Traits => SpellTraits.Heals;

        public float HealAt(int rank) => ValueAt(healByRank, rank);

        public override bool IsValidTarget(Unit caster, Unit target) =>
            base.IsValidTarget(caster, target) && target.kind == UnitKind.Hero && target.IsAlive;

        public override void Execute(in AbilityCastContext context)
        {
            Unit target = context.Target != null ? context.Target : context.Caster;
            float total = context.Modifiers.Heal(HealAt(context.Rank) * context.Modifiers.damageMultiplier);
            float duration = context.Modifiers.Duration(seconds);
            int ticks = Mathf.Max(1, Mathf.RoundToInt(duration));
            SpellModifiers m = context.Modifiers;
            HealOverTime.Apply(target, context.Caster, total / ticks, ticks, lowHealth, name, m.overflow, m.overflowSeconds, m.damageType);
            AllyMods.Touched(target, m);
            SpellLook.Play(SpellLookKind.Pulse, context.Modifiers.damageType, context.Caster, target.transform.position, Vector3.zero, 1.2f, 0f);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"an allied hero (or you) heals {HealAt(rank) * m.damageMultiplier:0} over {m.Duration(seconds):0.#}s, once a second; " +
            $"each heal is doubled while they're below {lowHealth * 100f:0}% health";
    }
}
