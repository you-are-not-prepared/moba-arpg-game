using UnityEngine;
using UnityEngine.AI;

namespace Moba.Abilities
{
    // Blink (shop): teleports the caster up to `range` toward the aimed point, at once, over walls too as long as the
    // spot is walkable. An unwalkable spot is pulled back along the line to the furthest walkable one.
    [CreateAssetMenu(menuName = "MOBA/Spells/Blink Spell", fileName = "BlinkSpell")]
    public class BlinkSpell : AbilityDefinition
    {
        [Tooltip("How far it goes at most. `range` stays 0, so a click further away still blinks (toward it).")]
        public float distance = 6f;

        public override bool DealsDamage => false;
        public override SpellTraits Traits => SpellTraits.Moves;
        public override float IndicatorRange => distance;

        // Where a blink toward `point` lands (the caster's own spot when nothing is walkable).
        public Vector3 LandingFor(Unit caster, Vector3 point)
        {
            Vector3 from = caster.transform.position;
            Vector3 d = point - from;
            d.y = 0f;
            float length = Mathf.Min(d.magnitude, distance);
            if (length < 0.1f) return from;
            Vector3 dir = d / d.magnitude;
            for (float back = 0f; back < length; back += 0.5f)
            {
                Vector3 p = from + dir * (length - back);
                if (NavMesh.SamplePosition(p, out NavMeshHit hit, 0.6f, NavMesh.AllAreas)) return hit.position;
            }
            return from;
        }

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            Vector3 from = caster.transform.position;
            Vector3 to = LandingFor(caster, context.Point);
            if ((to - from).sqrMagnitude < 0.01f) return;
            if (caster.TryGetComponent(out NavMeshAgent agent) && agent.enabled) agent.Warp(to);
            else caster.transform.position = to;
            Vector3 face = to - from;
            face.y = 0f;
            if (face.sqrMagnitude > 0.01f) caster.transform.rotation = Quaternion.LookRotation(face);
            SpellLook.Play(SpellLookKind.Pulse, context.Modifiers.damageType, caster, from, Vector3.zero, 1f, 0f);
            SpellLook.Play(SpellLookKind.Pulse, context.Modifiers.damageType, caster, to, Vector3.zero, 1f, 0f);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"teleport up to {distance:0.#}m toward where you aim, at once; over walls too if the spot is walkable";
    }
}
