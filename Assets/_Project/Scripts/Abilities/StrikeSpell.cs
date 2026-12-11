using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // A single melee strike on a clicked enemy (Drain Strike) that heals the caster for part of the damage dealt:
    // more against heroes than against creeps.
    [CreateAssetMenu(menuName = "MOBA/Spells/Strike Spell", fileName = "StrikeSpell")]
    public class StrikeSpell : AbilityDefinition
    {
        public float[] damageByRank = { 80f, 120f, 160f, 200f, 240f };
        [Tooltip("Healing as a share of the damage dealt to a hero.")]
        public float heroLifesteal = 0.5f;
        [Tooltip("Healing as a share of the damage dealt to anything else.")]
        public float otherLifesteal = 0.25f;

        void Reset()
        {
            tags = SpellTags.Melee;
            targeting = AbilityTargeting.Unit;
            unitFilter = UnitTargetFilter.Enemy;
            range = 2.5f;
        }

        public float DamageAt(int rank) => ValueAt(damageByRank, rank);

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            Unit target = context.Target;
            SpellModifiers m = context.Modifiers;
            if (target == null || !target.IsTargetable) return;

            Vector3 dir = target.transform.position - caster.transform.position;
            SpellLook.Play(SpellLookKind.Slash, m.damageType, caster, caster.transform.position, dir, caster.EdgeDistanceTo(target) + 1.5f, 0f);
            float damage = DamageAt(context.Rank) * m.damageMultiplier;
            if (m.typeEffects) damage *= TypeEffects.Multiplier(m.damageType, target);
            float before = target.Health;
            target.TakeDamage(damage, caster, m.damageType);
            float dealt = Mathf.Max(0f, before - target.Health);
            SpellEvents.RaiseHit(caster, target, damage);
            caster.Heal(dealt * (target.kind == UnitKind.Hero ? heroLifesteal : otherLifesteal));
            if (m.typeEffects) TypeEffects.AfterHit(caster, target, damage, m.damageType, caster.transform.position);
            if (m.burnFraction > 0f && target.IsAlive)
                Burning.Apply(target, damage * m.burnFraction / m.burnDuration, m.burnDuration, caster, m.damageType);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m)
        {
            var parts = new List<string>
            {
                $"strike an enemy within {range:0.#}m for {DamageAt(rank) * m.damageMultiplier:0} {DamageWord(m)}",
                $"heals you for {heroLifesteal * 100f:0}% of the damage against heroes, {otherLifesteal * 100f:0}% against others",
            };
            AddTypeEffect(parts, m);
            return string.Join(" · ", parts);
        }
    }
}
