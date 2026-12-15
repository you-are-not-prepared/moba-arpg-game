using UnityEngine;

namespace Moba
{
    // Damage over time. Re-applying refreshes the duration and keeps the stronger burn (they don't stack).
    // Damage is credited to the source, so a burn can land the last hit, and has the damage type of what set it.
    [DisallowMultipleComponent]
    public class Burning : MonoBehaviour
    {
        const float TickInterval = 0.5f;

        Unit _unit;
        Unit _source;
        DamageType _type;
        float _dps;
        float _remaining;
        float _tick;
        float _pending;

        public static void Apply(Unit target, float damagePerSecond, float duration, Unit source,
            DamageType type = DamageType.None)
        {
            if (target == null || !target.IsAlive || damagePerSecond <= 0f || duration <= 0f) return;
            if (!target.TryGetComponent(out Burning burn)) burn = target.gameObject.AddComponent<Burning>();
            burn.Refresh(damagePerSecond, duration, source, type);
        }

        // Game-server clients: shown burning for as long as the server says (the server deals the damage).
        public static void SetFromServer(Unit unit, bool burning)
        {
            if (!unit.TryGetComponent(out Burning burn))
            {
                if (!burning) return;
                burn = unit.gameObject.AddComponent<Burning>();
            }
            burn._dps = 0f;
            burn._remaining = burning ? float.PositiveInfinity : 0f;
            burn.enabled = burning;
        }

        public static bool Clear(Unit unit)
        {
            if (!IsBurning(unit)) return false;
            Burning burn = unit.GetComponent<Burning>();
            burn._remaining = 0f;
            burn._pending = 0f;
            burn.enabled = false;
            return true;
        }

        public static bool IsBurning(Unit unit) =>
            unit != null && unit.TryGetComponent(out Burning burn) && burn.enabled && burn._remaining > 0f;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _unit.Died += OnDied;
        }

        void OnDestroy()
        {
            if (_unit != null) _unit.Died -= OnDied;
        }

        // Contagion (mod): the rest of the burn jumps to the nearest enemy of its source.
        void OnDied(Unit victim, Unit killer)
        {
            if (_remaining <= 0.1f || float.IsPositiveInfinity(_remaining) || _source == null) return;
            float range = Contagion.RangeFor(_unit, _source);
            if (range <= 0f) return;
            Unit next = Contagion.Nearest(_unit, _source, range);
            if (next == null) return;
            Apply(next, _dps, _remaining, _source, _type);
            Abilities.SpellLook.Play(Abilities.SpellLookKind.Arc, _type, _source, _unit.AimPoint, next.AimPoint - _unit.AimPoint, 0f, 0f);
        }

        void Refresh(float dps, float duration, Unit source, DamageType type)
        {
            if (_remaining <= 0f || dps >= _dps)
            {
                _dps = dps;
                _source = source;
                _type = type;
            }
            _remaining = Mathf.Max(_remaining, duration);
            enabled = true;
        }

        void Update()
        {
            if (_remaining <= 0f || _unit == null || !_unit.IsAlive)
            {
                _remaining = 0f;
                _pending = 0f;
                _tick = 0f;
                enabled = false;
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, _remaining);
            _remaining -= dt;
            _pending += _dps * dt;
            _tick += dt;
            if (_tick < TickInterval && _remaining > 0f) return;

            _tick = 0f;
            float damage = _pending;
            _pending = 0f;
            float before = _unit.Health;
            _unit.TakeDamage(damage, _source, _type);
            // Cauterize: the burn's source heals from what it dealt.
            if (_source != null && _source.TryGetComponent(out CauterizePassive cauterize))
                cauterize.BurnDealt(_unit, before - _unit.Health);
        }
    }
}
