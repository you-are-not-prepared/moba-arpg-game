using UnityEngine;

namespace Moba
{
    // Unstoppable (Dagna): no stuns, roots, slows, taunts, silences, Chill, tethers, pushes or pulls while it lasts, and
    // the ones already on the unit end when it starts. Damage, burns and weaken still land. A bronze ring shows it.
    // Re-applying keeps the longer duration.
    [DisallowMultipleComponent]
    public class Unstoppable : MonoBehaviour
    {
        float _remaining;
        StatusRing _ring;

        public static void Apply(Unit target, float duration)
        {
            if (target == null || !target.IsAlive || duration <= 0f || target.IsStructure) return;
            Unstoppable u = Get(target);
            u._remaining = Mathf.Max(u._remaining, duration);
            u.enabled = true;
            CrowdControl.ClearCrowdControl(target);
        }

        public static bool IsUnstoppable(Unit unit) =>
            unit != null && unit.TryGetComponent(out Unstoppable u) && u.enabled && u._remaining > 0f;

        // Ends it early (a buff that ends).
        public static void End(Unit unit)
        {
            if (unit != null && unit.TryGetComponent(out Unstoppable u)) u.enabled = false;
        }

        // Game-server clients: shown for as long as the server says.
        public static void SetFromServer(Unit unit, bool unstoppable)
        {
            if (!unstoppable && !unit.TryGetComponent(out Unstoppable _)) return;
            Unstoppable u = Get(unit);
            u._remaining = unstoppable ? float.PositiveInfinity : 0f;
            u.enabled = unstoppable;
        }

        static Unstoppable Get(Unit unit) =>
            unit.TryGetComponent(out Unstoppable u) ? u : unit.gameObject.AddComponent<Unstoppable>();

        void Awake()
        {
            _ring = new StatusRing(GetComponent<Unit>(), "Unstoppable", new Color(1f, 0.7f, 0.3f, 1f), 0.7f, pulse: 0.1f);
            enabled = false;
        }

        void OnEnable() => _ring?.Show(true);

        void OnDisable()
        {
            _remaining = 0f;
            _ring?.Show(false);
        }

        void Update()
        {
            _ring.Tick();
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f) enabled = false;
        }
    }
}
