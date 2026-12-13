using UnityEngine;
using UnityEngine.AI;

namespace Moba
{
    // Feared units run straight away from where the fear came from: they can't attack (Attacker) or cast
    // (AbilityCaster), and their orders are ignored (HeroController, BotBrain, CreepAI and NeutralAI steer them with
    // FleePoint). Crowd control: Unstoppable blocks it, the cleanse removes it. Game-server clients see the ring only.
    public class Fear : TimedStatus<Fear>
    {
        Vector3 _away;

        protected override string RingName => "Feared";
        protected override Color RingColor => new Color(0.55f, 0.2f, 0.75f, 1f);

        // Fears `target` away from `from` (a new fear points the unit away from the newest source).
        public static void Apply(Unit target, Vector3 from, float seconds)
        {
            Fear fear = Put(target, seconds, crowdControl: true);
            if (fear == null) return;
            Vector3 away = target.transform.position - from;
            away.y = 0f;
            fear._away = away.sqrMagnitude > 0.01f ? away.normalized : -target.transform.forward;
        }

        // Its last flee point is dropped, so the unit doesn't keep walking away once the fear is over (the server or
        // offline game moves units; clients only mirror).
        protected override void Ended()
        {
            if (!Net.NetSession.IsRemoteClient && TryGetComponent(out NavMeshAgent agent) && agent.isOnNavMesh) agent.ResetPath();
        }

        // Where a feared unit walks this frame: a few metres further away (the agent slides along walls).
        public static Vector3 FleePoint(Unit unit)
        {
            Vector3 away = unit.TryGetComponent(out Fear fear) ? fear._away : -unit.transform.forward;
            Vector3 point = unit.transform.position + away * 3f;
            return NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas) ? hit.position : point;
        }
    }
}
