using UnityEngine;

namespace Moba
{
    // What a team can see, beyond plain sight circles (game#50): walls block sight (MapTerrain), and a unit in brush
    // is hidden from enemies outside it unless one of them is in the same patch or within BrushPeek metres of it.
    // Attacking or casting shows a unit in brush for ExposeSeconds. Towers don't see into brush.
    // FogOfWar uses it for the player's team; bots use CanSee.
    public static class Vision
    {
        public const float BrushPeek = 3f;
        public const float ExposeSeconds = 1.5f;

        public static MapTerrain Terrain => MapTerrain.Instance;

        public static bool HasLineOfSight(Vector3 from, Vector3 to) =>
            MapTerrain.Instance == null || MapTerrain.Instance.HasLineOfSight(from, to);

        // Attacker and AbilityCaster call it as a unit attacks or casts.
        public static void Expose(Unit unit)
        {
            if (unit != null) unit.ExposedUntil = Time.time + ExposeSeconds;
        }

        public static bool IsExposed(Unit unit) => unit.ExposedFromServer || Time.time < unit.ExposedUntil;

        // Whether brush hides `target` from `team` (sight range and walls aside).
        public static bool HiddenInBrush(Unit target, Team team)
        {
            MapTerrain terrain = MapTerrain.Instance;
            if (terrain == null || target.team == team || target.kind == UnitKind.Tower || target.kind == UnitKind.Core) return false;
            int patch = terrain.BrushAt(target.transform.position);
            if (patch < 0 || IsExposed(target)) return false;
            foreach (Unit u in Unit.All)
            {
                if (u.team != team || !u.IsAlive || u.kind == UnitKind.Tower || u.kind == UnitKind.Core) continue;
                if (u.EdgeDistanceTo(target) <= BrushPeek || terrain.BrushAt(u.transform.position) == patch) return false;
            }
            return true;
        }

        // Whether any living unit of `team` sees `target`: in its sight radius with no wall between, not hidden in
        // brush and not stealthed. A team always sees its own units and every tower and core.
        public static bool CanSee(Team team, Unit target)
        {
            if (target == null) return false;
            if (target.team == team || target.kind == UnitKind.Tower || target.kind == UnitKind.Core) return true;
            if (!target.IsAlive || Stealth.IsHiddenFrom(target, team)) return false;
            // Hunter's Mark: seen through fog and brush.
            if (Mark.IsMarkedBy(target, team)) return true;
            if (HiddenInBrush(target, team)) return false;
            Vector3 p = target.transform.position;
            foreach (Unit u in Unit.All)
            {
                if (u.team != team || !u.IsAlive || u.sightRadius <= 0f) continue;
                Vector3 d = p - u.transform.position;
                d.y = 0f;
                if (d.magnitude - target.radius > u.sightRadius) continue;
                if (HasLineOfSight(u.transform.position, p)) return true;
            }
            // Vision that isn't a unit's (a held Shrine).
            foreach (IVisionArea a in FogOfWar.Areas)
            {
                if (a.VisionTeam != team || a.VisionRadius <= 0f) continue;
                Vector3 d = p - a.VisionCenter;
                d.y = 0f;
                if (d.magnitude - target.radius <= a.VisionRadius && HasLineOfSight(a.VisionCenter, p)) return true;
            }
            return false;
        }
    }
}
