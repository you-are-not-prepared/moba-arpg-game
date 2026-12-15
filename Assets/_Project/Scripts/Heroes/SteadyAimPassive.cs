using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Steady Aim (Sable): after standing still for `still` seconds, +`range` attack range and +`damage` attack damage
    // until she moves.
    // Talent hooks: steady_range (metres), steady_sooner (seconds).
    [RequireComponent(typeof(Unit))]
    public class SteadyAimPassive : MonoBehaviour
    {
        public float still = 1f;
        public float range = 2f;
        [Tooltip("0.15 = 15% more attack damage.")] public float damage = 0.15f;

        Unit _unit;
        Attacker _attacker;
        Vector3 _last;
        float _stillFor;
        float _rangeAdded, _damageAdded;

        public bool Steady => _rangeAdded > 0f;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _attacker = GetComponent<Attacker>();
            _last = transform.position;
        }

        void Update()
        {
            if (_attacker == null || Net.NetSession.IsRemoteClient) return;
            Vector3 d = transform.position - _last;
            d.y = 0f;
            _last = transform.position;
            if (d.sqrMagnitude > 0.0004f || !_unit.IsAlive)
            {
                _stillFor = 0f;
                Set(false);
                return;
            }
            _stillFor += Time.deltaTime;
            if (_stillFor >= Mathf.Max(0.1f, still - HeroAscension.Hook(_unit, "steady_sooner"))) Set(true);
        }

        void Set(bool on)
        {
            if (on == Steady) return;
            if (on)
            {
                _rangeAdded = range + HeroAscension.Hook(_unit, "steady_range");
                _damageAdded = _attacker.damage * damage;
                _attacker.range += _rangeAdded;
                _attacker.damage += _damageAdded;
            }
            else
            {
                _attacker.range -= _rangeAdded;
                _attacker.damage -= _damageAdded;
                _rangeAdded = _damageAdded = 0f;
            }
        }

        void OnDisable() { if (_attacker != null) Set(false); }
    }
}
