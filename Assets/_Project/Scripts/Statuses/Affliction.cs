using System.Collections.Generic;
using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Damage over time of any type (Blight's curse, Rend's bleeds). Unlike Burning, afflictions can stack: each comes
    // with a key (the spell) and a stack limit. With a limit of 1 a new one replaces the old one (keeping the stronger
    // damage and the longer time); otherwise up to that many run side by side, and a new one replaces the oldest.
    // Damage is credited to the source and has its type. A spreading affliction jumps, with its remaining time, to
    // the nearest enemy of its source within SpreadRange when the unit dies. With the Contagion mod any affliction of
    // that source jumps (within its range; a spreading one twice as far).
    [DisallowMultipleComponent]
    public class Affliction : MonoBehaviour
    {
        public const float TickInterval = 0.5f;
        public const float SpreadRange = 5f;

        sealed class Entry
        {
            public string Key;
            public Unit Source;
            public DamageType Type;
            public float Dps;
            public float Remaining;
            public bool Spreads;
            public int MaxStacks = 1;
            public float Pending;
        }

        Unit _unit;
        readonly List<Entry> _entries = new();
        readonly List<(Unit source, float damage, DamageType type)> _hits = new();
        float _tick;
        bool _fromServer;

        // `total` damage over `duration` seconds.
        public static void Apply(Unit target, Unit source, DamageType type, float total, float duration, string key,
            int maxStacks = 1, bool spreads = false)
        {
            if (target == null || !target.IsAlive || total <= 0f || duration <= 0f) return;
            Affliction a = Get(target);
            a._fromServer = false;
            float dps = total / duration;
            int count = 0;
            Entry oldest = null;
            foreach (Entry e in a._entries)
            {
                if (e.Key != key) continue;
                count++;
                if (oldest == null || e.Remaining < oldest.Remaining) oldest = e;
            }
            if (oldest != null && count >= Mathf.Max(1, maxStacks))
            {
                if (maxStacks <= 1 && oldest.Dps > dps) dps = oldest.Dps; // keep the stronger one
                oldest.Source = source;
                oldest.Type = type;
                oldest.Dps = dps;
                oldest.Remaining = Mathf.Max(duration, maxStacks <= 1 ? oldest.Remaining : 0f);
                oldest.Spreads = spreads;
                oldest.MaxStacks = maxStacks;
            }
            else
            {
                a._entries.Add(new Entry { Key = key, Source = source, Type = type, Dps = dps, Remaining = duration, Spreads = spreads, MaxStacks = maxStacks });
            }
            a.enabled = true;
        }

        public static bool Clear(Unit unit)
        {
            if (!IsAfflicted(unit) || unit.GetComponent<Affliction>()._fromServer) return false;
            Affliction a = unit.GetComponent<Affliction>();
            a._entries.Clear();
            a.enabled = false;
            return true;
        }

        // How many stacks of `key` the unit has.
        public static int Stacks(Unit unit, string key)
        {
            if (unit == null || !unit.TryGetComponent(out Affliction a) || !a.enabled) return 0;
            int n = 0;
            foreach (Entry e in a._entries) if (e.Key == key) n++;
            return n;
        }

        public static bool IsAfflicted(Unit unit) =>
            unit != null && unit.TryGetComponent(out Affliction a) && a.enabled && (a._fromServer || a._entries.Count > 0);

        // Game-server clients: shown for as long as the server says (the server deals the damage).
        public static void SetFromServer(Unit unit, bool afflicted)
        {
            if (!afflicted && !unit.TryGetComponent(out Affliction _)) return;
            Affliction a = Get(unit);
            a._entries.Clear();
            a._fromServer = afflicted;
            a.enabled = afflicted;
        }

        static Affliction Get(Unit unit) =>
            unit.TryGetComponent(out Affliction a) ? a : unit.gameObject.AddComponent<Affliction>();

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _unit.Died += OnDied;
            enabled = false;
        }

        void OnDestroy()
        {
            if (_unit != null) _unit.Died -= OnDied;
        }

        void Update()
        {
            if (_fromServer) return;
            if (_entries.Count == 0 || !_unit.IsAlive)
            {
                _entries.Clear();
                _tick = 0f;
                enabled = false;
                return;
            }

            float dt = Time.deltaTime;
            _tick += dt;
            bool tick = _tick >= TickInterval;
            if (tick) _tick = 0f;
            _hits.Clear();
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                Entry e = _entries[i];
                float step = Mathf.Min(dt, e.Remaining);
                e.Remaining -= step;
                e.Pending += e.Dps * step;
                bool done = e.Remaining <= 0f;
                if ((tick || done) && e.Pending > 0f)
                {
                    _hits.Add((e.Source, e.Pending, e.Type));
                    e.Pending = 0f;
                }
                if (done) _entries.RemoveAt(i);
            }
            // Dealt after the loop: a killing tick clears the list (OnDied).
            foreach ((Unit source, float damage, DamageType type) in _hits)
            {
                if (!_unit.IsAlive) break;
                _unit.TakeDamage(damage, source, type);
            }
            _hits.Clear();
        }

        void OnDied(Unit victim, Unit killer)
        {
            var spreading = new List<(Entry e, float range)>();
            foreach (Entry e in _entries)
            {
                if (e.Remaining <= 0.1f || e.Source == null) continue;
                float contagion = Contagion.RangeFor(_unit, e.Source);
                float range = contagion > 0f ? (e.Spreads ? contagion * 2f : contagion) : e.Spreads ? SpreadRange : 0f;
                if (range > 0f) spreading.Add((e, range));
            }
            _entries.Clear();
            foreach ((Entry e, float range) in spreading)
            {
                Unit next = Contagion.Nearest(_unit, e.Source, range);
                if (next == null) continue;
                Apply(next, e.Source, e.Type, e.Dps * e.Remaining, e.Remaining, e.Key, e.MaxStacks, e.Spreads);
                SpellLook.Play(SpellLookKind.Arc, e.Type, e.Source, _unit.AimPoint, next.AimPoint - _unit.AimPoint, 0f, 0f);
            }
        }
    }
}
