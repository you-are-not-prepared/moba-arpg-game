using UnityEngine;

namespace Moba
{
    // Weakened units take more damage of every type (0.15 = 15% more). Re-applying keeps the stronger one and the
    // longer duration.
    [DisallowMultipleComponent]
    public class Weaken : MonoBehaviour
    {
        Unit _unit;
        float _remaining;
        float _amount;
        float _applied = 1f;
        bool _fromServer;

        public static void Apply(Unit target, float amount, float duration)
        {
            if (target == null || !target.IsAlive || amount <= 0f || duration <= 0f) return;
            Weaken weaken = Get(target);
            if (weaken._remaining <= 0f || amount >= weaken._amount) weaken._amount = amount;
            weaken._remaining = Mathf.Max(weaken._remaining, duration);
            weaken.SetMultiplier(1f + weaken._amount);
            weaken.enabled = true;
        }

        public static bool Clear(Unit unit)
        {
            if (!IsWeakened(unit) || unit.GetComponent<Weaken>()._fromServer) return false;
            Weaken w = unit.GetComponent<Weaken>();
            w._remaining = 0f;
            w.enabled = false;
            return true;
        }

        public static bool IsWeakened(Unit unit) =>
            unit != null && unit.TryGetComponent(out Weaken w) && w.enabled && w._remaining > 0f;

        // Game-server clients: shown for as long as the server says (the server applies the damage).
        public static void SetFromServer(Unit unit, bool weakened)
        {
            if (!weakened && !unit.TryGetComponent(out Weaken _)) return;
            Weaken w = Get(unit);
            w._fromServer = true;
            w._remaining = weakened ? float.PositiveInfinity : 0f;
            w.enabled = weakened;
        }

        static Weaken Get(Unit unit) => unit.TryGetComponent(out Weaken w) ? w : unit.gameObject.AddComponent<Weaken>();

        void Awake()
        {
            _unit = GetComponent<Unit>();
            enabled = false;
        }

        void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining > 0f && _unit.IsAlive) return;
            _remaining = 0f;
            enabled = false;
        }

        void OnDisable()
        {
            _amount = 0f;
            SetMultiplier(1f);
        }

        void SetMultiplier(float multiplier)
        {
            if (_fromServer || _unit == null) return;
            _unit.incomingDamageMultiplier = _unit.incomingDamageMultiplier / _applied * multiplier;
            _applied = multiplier;
        }
    }
}
