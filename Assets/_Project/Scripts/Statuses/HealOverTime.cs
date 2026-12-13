using UnityEngine;

namespace Moba
{
    // A heal over time (Lifeline): `ticks` heals of `perTick`, one a second, each doubled while the unit is below
    // `lowHealth` of its max health. One per key on a unit: a new one replaces it. A green ring shows while it lasts.
    // Runs where the match is simulated; heals reach game-server clients through health, the ring through a status bit.
    public class HealOverTime : MonoBehaviour
    {
        string _key;
        float _perTick, _lowHealth, _nextTick;
        int _ticksLeft;
        Unit _unit;
        StatusRing _ring;
        bool _fromServer;

        public static bool Has(Unit unit)
        {
            if (unit == null) return false;
            foreach (HealOverTime h in unit.GetComponents<HealOverTime>()) if (h.enabled) return true;
            return false;
        }

        // Game-server clients: the ring shows for as long as the server says.
        public static void SetFromServer(Unit unit, bool on)
        {
            if (on == Has(unit)) return;
            if (!on)
            {
                foreach (HealOverTime h in unit.GetComponents<HealOverTime>()) h.enabled = false;
                return;
            }
            HealOverTime hot = unit.TryGetComponent(out HealOverTime existing) ? existing : unit.gameObject.AddComponent<HealOverTime>();
            hot._fromServer = true;
            hot.enabled = true;
        }

        public static void Apply(Unit target, Unit source, float perTick, int ticks, float lowHealth, string key)
        {
            if (target == null || !target.IsAlive || perTick <= 0f || ticks <= 0) return;
            HealOverTime hot = null;
            foreach (HealOverTime h in target.GetComponents<HealOverTime>()) if (h._key == key) hot = h;
            if (hot == null) hot = target.gameObject.AddComponent<HealOverTime>();
            hot._key = key;
            hot._perTick = perTick;
            hot._ticksLeft = ticks;
            hot._lowHealth = lowHealth;
            hot._nextTick = Time.time + 1f;
            hot.enabled = true;
        }

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _ring = new StatusRing(_unit, "Healing", new Color(0.45f, 1f, 0.55f, 1f), 0.35f, pulse: 0.1f);
        }

        void OnEnable() => _ring?.Show(true);
        void OnDisable() => _ring?.Show(false);

        void Update()
        {
            _ring.Tick();
            if (_fromServer) return;
            if (_unit == null || !_unit.IsAlive || _ticksLeft <= 0)
            {
                enabled = false;
                return;
            }
            if (Time.time < _nextTick) return;
            _nextTick += 1f;
            _ticksLeft--;
            bool low = _unit.Health < _unit.maxHealth * _lowHealth;
            _unit.Heal(low ? _perTick * 2f : _perTick);
        }
    }
}
