using UnityEngine;

namespace Moba.Abilities
{
    // Dread (shop): a roar. Every enemy within `radius` (structures aside) takes the damage and is feared: it runs
    // straight away from the caster for the rank's time, unable to attack or cast.
    [CreateAssetMenu(menuName = "MOBA/Spells/Dread Spell", fileName = "DreadSpell")]
    public class DreadSpell : AbilityDefinition
    {
        public float radius = 3.5f;
        public float[] damageByRank = { 40f, 60f, 80f, 100f, 120f };
        public float[] fearByRank = { 1f, 1.1f, 1.2f, 1.3f, 1.5f };

        public override float IndicatorRange => radius;
        public float DamageAt(int rank) => ValueAt(damageByRank, rank);

        public override SpellTraits Traits => SpellTraits.AreaHits | SpellTraits.Controls;

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            SpellModifiers m = context.Modifiers;
            Vector3 center = caster.transform.position;
            float r = m.Radius(radius);
            float damage = DamageAt(context.Rank) * m.damageMultiplier;
            float fear = m.Control(ValueAt(fearByRank, context.Rank) + HeroAscension.StunBonusOf(caster));
            SpellLook.Play(SpellLookKind.Pulse, m.damageType, caster, center, Vector3.zero, caster.radius + r, 0f);
            foreach (Unit u in new System.Collections.Generic.List<Unit>(Unit.All))
            {
                if (u == null || !u.IsTargetable || !u.IsEnemyOf(caster) || u.IsStructure) continue;
                Vector3 d = u.transform.position - center;
                d.y = 0f;
                if (d.magnitude - u.radius - caster.radius > r) continue;
                // Epicentre: enemies close to the caster take more.
                bool core = m.epicentreBonus > 0f && d.magnitude - caster.radius <= r * m.epicentreInner;
                SpellHit.Deal(caster, u, core ? damage * (1f + m.epicentreBonus) : damage, m, center);
                if (u.IsAlive) Fear.Apply(u, center, fear);
            }
            SpellArea.Aftermath(caster, center, caster.radius + r, m);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m)
        {
            var parts = new System.Collections.Generic.List<string>
            {
                $"enemies within {radius:0.#}m take {DamageAt(rank) * m.damageMultiplier:0} {DamageWord(m)} and flee from you for {m.Control(ValueAt(fearByRank, rank)):0.##}s (no attacks or spells)",
            };
            AddTypeEffect(parts, m);
            return string.Join(" · ", parts);
        }
    }
}
