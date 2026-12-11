using UnityEngine;

namespace Moba.Objectives
{
    // The Juggernaut (game#51): a neutral brute that, once killed, rises on the killing team's side and walks the
    // nearest lane as a siege unit (allyPrefab: a CreepAI with StructureDamage that ignores heroes unless they hit
    // it). The killing team's heroes each get `teamGold` and `teamXp`. Its spot respawns once the ally falls too.
    [RequireComponent(typeof(Unit))]
    public class Juggernaut : MonoBehaviour, IObjective
    {
        public CreepAI allyPrefab;
        public int teamGold = 100;
        public float teamXp = 100f;

        public int Spot { get; set; } = -1;

        void Awake() => GetComponent<Unit>().Died += OnDied;

        void OnDied(Unit victim, Unit killer)
        {
            if (Net.NetSession.IsRemoteClient) return;
            Team team = killer != null ? killer.team : Team.Neutral;
            if (team == Team.Neutral) return;

            ObjectiveRewards.PayTeam(team, teamGold, teamXp);
            if (allyPrefab != null)
            {
                CreepAI ally = Instantiate(allyPrefab, transform.position, transform.rotation);
                ally.name = $"{allyPrefab.name}_{team}";
                ally.GetComponent<Unit>().team = team;
                if (ally.TryGetComponent(out TeamColors colors)) colors.Apply(team);
                Vector3[] lane = ObjectiveRewards.NearestLane(transform.position, team, out int first);
                ally.Init(lane, first);
                if (Net.NetSession.IsNetworked && ally.TryGetComponent(out Unity.Netcode.NetworkObject networkObject))
                    networkObject.Spawn(destroyWithScene: true);
                ObjectiveSpawner.Instance?.Replace(Spot, ally.gameObject);
            }
            ObjectiveEvents.Raise(ObjectiveEventKind.Taken, Spot, team, by: killer);
        }
    }
}
