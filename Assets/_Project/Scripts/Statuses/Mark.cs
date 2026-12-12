using UnityEngine;

namespace Moba
{
    // Hunter's Mark (Kael): a marked hero is seen by the marking team through fog and brush (not through stealth) and
    // takes more damage from the hero that marked it (HuntersMarkPassive). Re-applying refreshes the duration.
    [DisallowMultipleComponent]
    public class Mark : MonoBehaviour
    {
        Unit _unit;
        Team _by;
        float _remaining;

        public static void Apply(Unit target, Team by, float duration)
        {
            if (target == null || !target.IsAlive || duration <= 0f || target.team == by) return;
            if (!target.TryGetComponent(out Mark mark)) mark = target.gameObject.AddComponent<Mark>();
            mark._by = by;
            mark._remaining = Mathf.Max(mark._remaining, duration);
            mark.enabled = true;
        }

        public static bool IsMarked(Unit unit) =>
            unit != null && unit.TryGetComponent(out Mark mark) && mark.enabled && mark._remaining > 0f;

        public static bool IsMarkedBy(Unit unit, Team team) =>
            unit != null && unit.TryGetComponent(out Mark mark) && mark.enabled && mark._remaining > 0f && mark._by == team;

        // Game-server clients: marked (by the unit's enemies) for as long as the server says.
        public static void SetFromServer(Unit unit, bool marked)
        {
            if (!unit.TryGetComponent(out Mark mark))
            {
                if (!marked) return;
                mark = unit.gameObject.AddComponent<Mark>();
            }
            mark._by = unit.team == Team.Blue ? Team.Red : Team.Blue;
            mark._remaining = marked ? float.PositiveInfinity : 0f;
            mark.enabled = marked;
        }

        void Awake() => _unit = GetComponent<Unit>();

        void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining > 0f && _unit != null && _unit.IsAlive) return;
            _remaining = 0f;
            enabled = false;
        }
    }
}
