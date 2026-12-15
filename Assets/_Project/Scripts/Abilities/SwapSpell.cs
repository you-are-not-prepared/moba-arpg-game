using UnityEngine;

namespace Moba.Abilities
{
    // Changing Winds (Wren): swaps places with a hero within range, ally or enemy, both at once. An enemy takes damage
    // and is slowed; an ally gets a shield. An Unstoppable enemy can't be swapped with. Talent hook: winds_range.
    [CreateAssetMenu(menuName = "MOBA/Spells/Swap Spell", fileName = "SwapSpell")]
    public class SwapSpell : AbilityDefinition
    {
        public float[] damageByRank = { 50f, 70f, 90f, 110f, 130f };
        public float slow = 0.3f;
        public float slowSeconds = 1.5f;
        public float[] shieldByRank = { 60f, 80f, 100f, 120f, 140f };
        public float shieldSeconds = 3f;
        public string rangeHook = "winds_range";

        public override SpellTraits Traits => SpellTraits.Moves | SpellTraits.Controls;

        public float DamageAt(int rank) => ValueAt(damageByRank, rank);

        public override float RangeFor(Unit caster) =>
            range + (string.IsNullOrEmpty(rangeHook) ? 0f : HeroAscension.Hook(caster, rangeHook));

        public override bool IsValidTarget(Unit caster, Unit target) =>
            base.IsValidTarget(caster, target) && target != caster && target.kind == UnitKind.Hero
            && !(target.IsEnemyOf(caster) && Unstoppable.IsUnstoppable(target));

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster, target = context.Target;
            if (target == null || !IsValidTarget(caster, target)) return;
            SpellModifiers m = context.Modifiers;
            Vector3 a = caster.transform.position, b = target.transform.position;
            SpellLook.Play(SpellLookKind.Line, m.damageType, caster, a, b - a, 0.6f, 0f);
            DashSpell.SnapTo(caster, b);
            DashSpell.SnapTo(target, a);
            SpellLook.Play(SpellLookKind.Burst, m.damageType, caster, a, Vector3.zero, 1f, 0f);
            SpellLook.Play(SpellLookKind.Burst, m.damageType, caster, b, Vector3.zero, 1f, 0f);
            if (target.IsEnemyOf(caster))
            {
                SpellHit.Deal(caster, target, DamageAt(context.Rank) * m.damageMultiplier, m, a);
                if (target.IsAlive) Slow.Apply(target, slow, m.Control(slowSeconds));
            }
            else Shield.Apply(target, caster, m.Heal(ValueAt(shieldByRank, context.Rank) * m.damageMultiplier), shieldSeconds, m.damageType);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"swap places with a hero within {range:0.#}m · an enemy takes {DamageAt(rank) * m.damageMultiplier:0} {DamageWord(m)} and is slowed " +
            $"{slow * 100f:0}% for {m.Control(slowSeconds):0.##}s · an ally gets a {m.Heal(ValueAt(shieldByRank, rank) * m.damageMultiplier):0} shield for {shieldSeconds:0.#}s";
    }
}
