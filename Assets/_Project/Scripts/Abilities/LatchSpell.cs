using UnityEngine;

namespace Moba.Abilities
{
    // Latch (shop): a line; the first enemy hit (hero or creep) takes the damage and pulls the caster to it, and a hero
    // is stunned `heroStun` when the caster arrives. Hook brings the enemy to you; Latch brings you to the enemy.
    [CreateAssetMenu(menuName = "MOBA/Spells/Latch Spell", fileName = "LatchSpell")]
    public class LatchSpell : ProjectileSpell
    {
        public float pullSpeed = 22f;
        public float heroStun = 0.5f;

        public override SpellTraits Traits => base.Traits | SpellTraits.Moves | SpellTraits.Controls;

        protected override System.Action<Unit> DirectHitCallback(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            float stun = context.Modifiers.Control(heroStun + HeroAscension.StunBonusOf(caster));
            return hit =>
            {
                if (hit == null || caster == null || !caster.IsAlive || Stun.IsStunned(caster) || Root.IsRooted(caster)) return;
                Vector3 from = caster.transform.position;
                Vector3 d = hit.transform.position - from;
                d.y = 0f;
                float gap = d.magnitude - hit.radius - caster.radius - 0.2f;
                if (gap <= 0.1f) return;
                Vector3 to = from + d.normalized * gap;
                if (UnityEngine.AI.NavMesh.SamplePosition(to, out UnityEngine.AI.NavMeshHit nav, 2f, UnityEngine.AI.NavMesh.AllAreas)) to = nav.position;
                Leap.Perform(caster, to, Mathf.Clamp(gap / pullSpeed, 0.1f, 0.5f), 0.3f, () =>
                {
                    if (hit != null && hit.IsAlive && hit.kind == UnitKind.Hero && caster != null && caster.IsAlive) Stun.Apply(hit, stun);
                });
            };
        }

        public override string Describe(int rank, in SpellModifiers m) =>
            base.Describe(rank, m) + $" · pulls you to the enemy hit; a hero is stunned {m.Control(heroStun):0.##}s when you arrive";
    }
}
