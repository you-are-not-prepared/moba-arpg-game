using UnityEngine;

namespace Moba.Objectives
{
    // Objective rewards go to a whole team: every hero on it gets the full amount, dead or alive, wherever they are.
    public static class ObjectiveRewards
    {
        public static void PayTeam(Team team, int gold, float xp)
        {
            GameManager game = GameManager.Instance;
            if (game == null || team == Team.Neutral) return;
            foreach (HeroController hero in game.heroes)
            {
                if (hero == null || hero.Unit.team != team || !hero.TryGetComponent(out HeroProgression progression)) continue;
                if (gold > 0) progression.AddGold(gold);
                if (xp > 0f) progression.AddXp(xp);
            }
        }

        // The lane an objective's ally walks (the Juggernaut): the one passing closest to `position`, oriented from
        // `team`'s core toward the enemy's, starting at the first waypoint past the closest point.
        public static Vector3[] NearestLane(Vector3 position, Team team, out int firstWaypoint)
        {
            firstWaypoint = 0;
            MapLayout layout = MapLayout.Current;
            if (layout == null || layout.info.lanes == null || layout.info.lanes.Length == 0) return new[] { position };
            Vector3[] best = null;
            float bestDistance = float.MaxValue;
            foreach (LanePath lane in layout.info.lanes)
            {
                Vector3[] points = (Vector3[])lane.points.Clone();
                if (team == Team.Red) System.Array.Reverse(points);
                for (int i = 0; i < points.Length - 1; i++)
                {
                    float d = DistanceToSegment(position, points[i], points[i + 1]);
                    if (d >= bestDistance) continue;
                    bestDistance = d;
                    best = points;
                    firstWaypoint = i + 1;
                }
            }
            return best;
        }

        static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a, ap = p - a;
            ab.y = ap.y = 0f;
            float t = Mathf.Clamp01(Vector3.Dot(ap, ab) / Mathf.Max(ab.sqrMagnitude, 0.0001f));
            return (ap - ab * t).magnitude;
        }
    }
}
