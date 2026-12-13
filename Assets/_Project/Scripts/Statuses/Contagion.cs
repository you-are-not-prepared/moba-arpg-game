using UnityEngine;

namespace Moba
{
    // The Contagion mod: a unit hit by a spell with it is tagged for a while, so that when it dies the tagging caster's
    // damage over time on it (afflictions, bleeds, burns) jumps, with its remaining time, to the nearest enemy of the
    // caster within the range. Affliction and Burning ask here on death. Server-side only; nothing to show.
    [DisallowMultipleComponent]
    public class Contagion : MonoBehaviour
    {
        // How long a hit keeps the tag (longer than any damage over time).
        const float TagSeconds = 10f;

        Unit _source;
        float _range;
        float _until;

        public static void Tag(Unit target, Unit source, float range)
        {
            if (target == null || source == null || range <= 0f) return;
            if (!target.TryGetComponent(out Contagion c)) c = target.gameObject.AddComponent<Contagion>();
            c._source = source;
            c._range = range;
            c._until = Time.time + TagSeconds;
        }

        // How far `source`'s damage over time on `unit` jumps when it dies (0 = it doesn't).
        public static float RangeFor(Unit unit, Unit source) =>
            unit != null && source != null && unit.TryGetComponent(out Contagion c) && c._source == source && Time.time < c._until
                ? c._range : 0f;

        // The nearest targetable enemy of `source` within `range` of `from` (not `from` itself), or null.
        public static Unit Nearest(Unit from, Unit source, float range)
        {
            Unit next = null;
            float best = range;
            foreach (Unit u in Unit.All)
            {
                if (u == from || !u.IsEnemyOf(source) || !u.IsTargetable) continue;
                float d = from.EdgeDistanceTo(u);
                if (d > best) continue;
                best = d;
                next = u;
            }
            return next;
        }
    }
}
