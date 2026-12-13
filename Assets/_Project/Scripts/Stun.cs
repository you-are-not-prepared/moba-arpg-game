using UnityEngine;

namespace Moba
{
    // Stunned units can't move, attack or cast. Structures are immune. Re-applying keeps the longer duration.
    [DisallowMultipleComponent]
    public class Stun : MonoBehaviour
    {
        float _remaining;

        public static void Apply(Unit target, float duration)
        {
            if (target == null || !target.IsAlive || duration <= 0f) return;
            if (target.IsStructure) return;
            duration = CrowdControl.Duration(target, duration);
            if (duration <= 0f) return;
            if (!target.TryGetComponent(out Stun stun)) stun = target.gameObject.AddComponent<Stun>();
            stun._remaining = Mathf.Max(stun._remaining, duration);
            stun.enabled = true;
        }

        // Game-server clients: stunned for as long as the server says (no timer of its own).
        public static void SetFromServer(Unit unit, bool stunned)
        {
            if (!unit.TryGetComponent(out Stun stun))
            {
                if (!stunned) return;
                stun = unit.gameObject.AddComponent<Stun>();
            }
            stun._remaining = stunned ? float.PositiveInfinity : 0f;
            stun.enabled = stunned;
        }

        // Cleanse and Unstoppable: ends it. True if it was on.
        public static bool Clear(Unit unit)
        {
            if (!IsStunned(unit)) return false;
            Stun stun = unit.GetComponent<Stun>();
            stun._remaining = 0f;
            stun.enabled = false;
            return true;
        }

        public static bool IsStunned(Unit unit) =>
            unit != null && unit.TryGetComponent(out Stun stun) && stun.enabled && stun._remaining > 0f;

        void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f)
            {
                _remaining = 0f;
                enabled = false;
            }
        }
    }
}
