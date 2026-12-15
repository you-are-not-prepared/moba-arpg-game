using UnityEngine;
using UnityEngine.AI;

namespace Moba.Abilities
{
    // Sable's Updraft: a gust lifts her `distance` backwards (away from where she aims), and her next Long Draw within
    // `markSeconds` is fully drawn at once (LongDrawSpell.Updraft). Talent hook: updraft_distance.
    [CreateAssetMenu(menuName = "MOBA/Spells/Updraft Spell", fileName = "UpdraftSpell")]
    public class UpdraftSpell : AbilityDefinition
    {
        public override bool DealsDamage => false;

        public override SpellTraits Traits => SpellTraits.Moves;

        public float distance = 6f;
        public float leapSeconds = 0.35f;
        public float markSeconds = 4f;

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            Vector3 from = caster.transform.position;
            Vector3 aim = context.Point - from;
            aim.y = 0f;
            aim = aim.sqrMagnitude > 0.01f ? aim.normalized : caster.transform.forward;
            Vector3 to = from - aim * (distance + HeroAscension.Hook(caster, "updraft_distance"));
            if (NavMesh.Raycast(from, to, out NavMeshHit wall, NavMesh.AllAreas)) to = wall.position;
            SpellLook.Play(SpellLookKind.Pulse, context.Modifiers.damageType, caster, from, Vector3.zero, 1.5f, 0f);
            Leap.Perform(caster, to, leapSeconds, 1.5f, null);
            caster.transform.rotation = Quaternion.LookRotation(aim);
            TimedBuff.Apply(caster, LongDrawSpell.Updraft, markSeconds, default, showRing: false);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"a gust lifts you {distance:0.#}m back, away from where you aim · your next Long Draw within {markSeconds:0.#}s is fully drawn at once";
    }
}
