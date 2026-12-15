using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // Halvard's Storm Anchor: damage round the caster, and every enemy hero hit is tethered to the spot. Those still
    // within `holdRange` of it when the tether ends are pulled toward it and stunned.
    [CreateAssetMenu(menuName = "MOBA/Spells/Storm Anchor Spell", fileName = "StormAnchorSpell")]
    public class StormAnchorSpell : AbilityDefinition
    {
        public float[] damageByRank = { 120f, 180f, 240f };
        public float radius = 4f;
        public float tetherSeconds = 2f;
        public float holdRange = 7f;
        public float pull = 2f;
        public float stunSeconds = 1f;

        public override SpellTraits Traits => SpellTraits.Controls;

        public float DamageAt(int rank) => ValueAt(damageByRank, rank);

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            SpellModifiers m = context.Modifiers;
            Vector3 center = caster.transform.position;
            float r = m.Radius(radius);
            float damage = DamageAt(context.Rank) * m.damageMultiplier;
            float stun = m.Control(stunSeconds + HeroAscension.StunBonusOf(caster));
            SpellLook.Play(SpellLookKind.Burst, m.damageType, caster, center, Vector3.zero, r, 0f);
            var hit = new List<Unit>();
            foreach (Unit u in Unit.All)
                if (u.IsEnemyOf(caster) && u.IsTargetable && !u.IsStructure && caster.EdgeDistanceTo(u) <= r) hit.Add(u);
            foreach (Unit u in hit)
            {
                SpellHit.Deal(caster, u, damage, m, center);
                if (u.kind != UnitKind.Hero || !u.IsAlive) continue;
                Tether.Apply(u, caster, "anchor" + u.GetInstanceID(), holdRange, tetherSeconds, target =>
                {
                    Vector3 d = center - target.transform.position;
                    d.y = 0f;
                    float step = Mathf.Min(pull, Mathf.Max(0f, d.magnitude - 0.5f));
                    if (step > 0.05f) Leap.Push(target, target.transform.position + d.normalized * step, 0.15f, replacePush: true);
                    Stun.Apply(target, stun);
                }, center, toPoint: true, type: m.damageType);
            }
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"{DamageAt(rank) * m.damageMultiplier:0} {DamageWord(m)} within {radius:0.#}m · every enemy hero hit is tethered to the spot for {tetherSeconds:0.#}s: " +
            $"if still within {holdRange:0.#}m it is pulled {pull:0.#}m in and stunned {m.Control(stunSeconds):0.##}s";
    }
}
