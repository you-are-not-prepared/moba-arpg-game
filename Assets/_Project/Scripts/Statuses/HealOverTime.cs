using System.Collections.Generic;
using UnityEngine;

namespace Moba
{
    // A heal over time (Lifeline): `ticks` heals of `perTick`, one a second, each doubled while the unit is below
    // `lowHealth` of its max health. One per key on a unit: a new one replaces it. A green ring shows while it lasts.
    // Runs where the match is simulated; heals reach game-server clients through health, the ring through a status bit.
    public class HealOverTime : MonoBehaviour
    {
        string _key;
        float _perTick, _lowHealth, _nextTick, _overflow, _overflowSeconds;
        Unit _source;
        DamageType _type;
        int _ticksLeft;
        Unit _unit;
        StatusRing _ring;
        bool _fromServer;

        // How many enabled heals each unit has (NetworkUnit asks every frame, so no component lookups).
        static readonly Dictionary<Unit, int> s_Active = new();
        static readonly List<HealOverTime> s_Found = new();

        public static bool Has(Unit unit) => unit != null && s_Active.TryGetValue(unit, out int n) && n > 0;

        // Game-server clients: the ring shows for as long as the server says.
        public static void SetFromServer(Unit unit, bool on)
        {
            if (on == Has(unit)) return;
            if (!on)
            {
                unit.GetComponents(s_Found);
                foreach (HealOverTime h in s_Found) h.enabled = false;
                return;
            }
            HealOverTime hot = unit.TryGetComponent(out HealOverTime existing) ? existing : unit.gameObject.AddComponent<HealOverTime>();
            hot._fromServer = true;
            hot.enabled = true;
        }

        // `overflow`: the Overflow mod's share of each heal that becomes a shield past full health.
        public static void Apply(Unit target, Unit source, float perTick, int ticks, float lowHealth, string key,
            float overflow = 0f, float overflowSeconds = 0f, DamageType type = DamageType.None)
        {
            if (target == null || !target.IsAlive || perTick <= 0f || ticks <= 0) return;
            HealOverTime hot = null;
            target.GetComponents(s_Found);
            foreach (HealOverTime h in s_Found) if (h._key == key) hot = h;
            if (hot == null) hot = target.gameObject.AddComponent<HealOverTime>();
            hot._key = key;
            hot._perTick = perTick;
            hot._ticksLeft = ticks;
            hot._lowHealth = lowHealth;
            hot._nextTick = Time.time + 1f;
            hot._source = source;
            hot._overflow = overflow;
            hot._overflowSeconds = overflowSeconds;
            hot._type = type;
            hot.enabled = true;
        }

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _ring = new StatusRing(_unit, "Healing", new Color(0.45f, 1f, 0.55f, 1f), 0.35f, pulse: 0.1f);
        }

        void OnEnable()
        {
            _ring?.Show(true);
            if (_unit != null) s_Active[_unit] = (s_Active.TryGetValue(_unit, out int n) ? n : 0) + 1;
        }

        void OnDisable()
        {
            _ring?.Show(false);
            if (_unit == null || !s_Active.TryGetValue(_unit, out int n)) return;
            if (n <= 1) s_Active.Remove(_unit);
            else s_Active[_unit] = n - 1;
        }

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
            Abilities.AllyMods.Heal(_source, _unit, low ? _perTick * 2f : _perTick, _overflow, _overflowSeconds, _type);
        }
    }
}
