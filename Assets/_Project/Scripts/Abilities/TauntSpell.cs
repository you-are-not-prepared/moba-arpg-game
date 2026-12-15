using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // A roar (Challenge): enemies around the caster are taunted (they can only attack the caster), and the caster takes
    // less damage for a while.
    [CreateAssetMenu(menuName = "MOBA/Spells/Taunt Spell", fileName = "TauntSpell")]
    public class TauntSpell : AbilityDefinition
    {
        public override bool DealsDamage => false;

        public float radius = 4f;
        public float[] tauntByRank = { 1.25f, 1.4f, 1.5f, 1.6f, 1.75f };
        [Tooltip("0.3 = the caster takes 30% less damage for damageReductionSeconds.")]
        public float damageReduction = 0.3f;
        public float damageReductionSeconds = 4f;

        public override SpellTraits Traits => SpellTraits.Controls;

        void Reset()
        {
            tags = SpellTags.Melee | SpellTags.AreaOfEffect | SpellTags.Duration;
            targeting = AbilityTargeting.Instant;
            range = 0f;
        }

        public override float IndicatorRange => radius;

        public float TauntAt(int rank) => ValueAt(tauntByRank, rank);

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            float r = context.Modifiers.Reach(radius);
            float taunt = context.Modifiers.Control(context.Modifiers.Duration(TauntAt(context.Rank)) + HeroAscension.StunBonusOf(caster));
            SpellLook.Play(SpellLookKind.Pulse, context.Modifiers.damageType, caster, caster.transform.position, Vector3.zero, r, 0f);
            foreach (Unit u in new List<Unit>(Unit.All))
            {
                if (!u.IsEnemyOf(caster) || !u.IsTargetable) continue;
                Vector3 d = u.transform.position - caster.transform.position;
                d.y = 0f;
                if (d.magnitude - u.radius <= r) Taunt.Apply(u, caster, taunt);
            }
            TimedBuff.Apply(caster, "challenge", context.Modifiers.Duration(damageReductionSeconds + HeroAscension.DurationBonusOf(caster)),
                new TimedBuff.Stats { DamageReduction = damageReduction });
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"enemies within {m.Reach(radius):0.#}m can only attack you for {m.Control(m.Duration(TauntAt(rank))):0.##}s · " +
            $"you take {damageReduction * 100f:0}% less damage for {m.Duration(damageReductionSeconds):0.#}s";
    }
}
