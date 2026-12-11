using System;
using UnityEngine;

namespace Moba
{
    // A block stance (Riposte): for its duration the unit takes no damage. It counts what it blocked from enemy heroes
    // and, when it ends, tells the spell (blocked hero damage, whether a hero hit it at all).
    [DisallowMultipleComponent]
    public class Parry : MonoBehaviour, IDamageAbsorber
    {
        Unit _unit;
        float _remaining;
        float _blocked;
        bool _heroHit;
        bool _fromServer;
        Action<float, bool> _ended;
        StatusRing _ring;

        public static void Apply(Unit unit, float duration, Action<float, bool> ended)
        {
            if (unit == null || !unit.IsAlive || duration <= 0f) return;
            Parry p = Get(unit);
            p._fromServer = false;
            p._remaining = duration;
            p._blocked = 0f;
            p._heroHit = false;
            p._ended = ended;
            p.enabled = true;
        }

        public static bool IsParrying(Unit unit) =>
            unit != null && unit.TryGetComponent(out Parry p) && p.enabled && p._remaining > 0f;

        // Game-server clients: shown for as long as the server says.
        public static void SetFromServer(Unit unit, bool parrying)
        {
            if (!parrying && !unit.TryGetComponent(out Parry _)) return;
            Parry p = Get(unit);
            p._fromServer = true;
            p._ended = null;
            p._remaining = parrying ? float.PositiveInfinity : 0f;
            p.enabled = parrying;
        }

        static Parry Get(Unit unit) => unit.TryGetComponent(out Parry p) ? p : unit.gameObject.AddComponent<Parry>();

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _ring = new StatusRing(_unit, "Parry", new Color(0.95f, 0.95f, 1f, 1f), 1.2f, pulse: 0.35f);
            enabled = false;
        }

        void OnEnable()
        {
            if (!_fromServer) _unit.AddAbsorber(this);
            _ring?.Show(true);
        }

        void OnDisable()
        {
            _unit.RemoveAbsorber(this);
            _ring?.Show(false);
        }

        public float Absorb(float amount, Unit source)
        {
            if (!enabled || _fromServer) return amount;
            if (source != null && source.kind == UnitKind.Hero && source.IsEnemyOf(_unit))
            {
                _blocked += amount;
                _heroHit = true;
            }
            return 0f;
        }

        void Update()
        {
            _ring.Tick();
            if (_fromServer) return;
            _remaining -= Time.deltaTime;
            if (_remaining > 0f && _unit.IsAlive) return;
            enabled = false;
            Action<float, bool> ended = _ended;
            _ended = null;
            if (_unit.IsAlive) ended?.Invoke(_blocked, _heroHit);
        }
    }
}
