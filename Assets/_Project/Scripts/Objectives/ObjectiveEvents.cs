using System;

namespace Moba.Objectives
{
    public enum ObjectiveEventKind : byte { Spawned, Taken }

    // Match-wide objective news ("The Juggernaut has appeared", "Blue took the Juggernaut"), for the HUD's banner.
    // Raised on the server (or offline) and sent to game-server clients through NetworkMatch.
    public static class ObjectiveEvents
    {
        // (what happened, the objective's spot index in ObjectiveSpawner, the team that took it or Neutral)
        public static event Action<ObjectiveEventKind, int, Team> Raised;

        // Every objective taken, for match history (game#51): (spot index, team, the hero who took it or null for the
        // whole team, the objective's id). Raised only where the match runs (the server, or offline).
        public static event Action<int, Team, Unit, string> Recorded;

        // `by`: the unit that landed the last hit or opened it (match history keeps it when it's a hero).
        public static void Raise(ObjectiveEventKind kind, int spot, Team team, bool broadcast = true, Unit by = null)
        {
            if (broadcast) Net.NetworkMatch.Instance?.BroadcastObjective(kind, spot, team);
            Raised?.Invoke(kind, spot, team);
            if (kind == ObjectiveEventKind.Taken && broadcast) Record(spot, team, by, IdOf(spot));
        }

        // A take with no banner (an Essence Shard picked up).
        public static void Record(int spot, Team team, Unit by, string id) => Recorded?.Invoke(spot, team, by, id);

        public static string IdOf(int spot)
        {
            ObjectiveSpawner spawner = ObjectiveSpawner.Instance;
            return spawner != null && spot >= 0 && spot < spawner.spots.Length && !string.IsNullOrEmpty(spawner.spots[spot].id)
                ? spawner.spots[spot].id
                : "objective";
        }
    }
}
