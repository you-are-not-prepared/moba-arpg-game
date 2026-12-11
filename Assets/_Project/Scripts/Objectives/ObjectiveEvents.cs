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

        public static void Raise(ObjectiveEventKind kind, int spot, Team team, bool broadcast = true)
        {
            if (broadcast) Net.NetworkMatch.Instance?.BroadcastObjective(kind, spot, team);
            Raised?.Invoke(kind, spot, team);
        }
    }
}
