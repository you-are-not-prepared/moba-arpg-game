using System;
using System.Collections.Generic;
using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // A tether (Halvard): a crackling line from a source (a hero, or a fixed point) to a unit. It holds while the unit
    // stays within `range`; if it holds for its whole time, `held` runs (a stun). If the unit gets further away, the
    // source dies, the unit is cleansed or becomes Unstoppable, it snaps and nothing happens. Lives on the tethered
    // unit; one per source and key (a new one from the same source and key replaces it, wherever it was).
    [DisallowMultipleComponent]
    public class Tether : MonoBehaviour
    {
        sealed class Entry
        {
            public Unit Source;
            public Vector3 Anchor;
            public bool ToPoint;
            public string Key;
            public float Range, Remaining;
            public Action<Unit> Held;
            public int Look;
        }

        static readonly List<Tether> s_All = new();

        Unit _unit;
        readonly List<Entry> _entries = new();

        // Tethers `target` to `source` (or to `anchor` when `toPoint`).
        public static void Apply(Unit target, Unit source, string key, float range, float seconds, Action<Unit> held,
            Vector3 anchor = default, bool toPoint = false, DamageType type = DamageType.Lightning)
        {
            if (target == null || !target.IsAlive || source == null || seconds <= 0f || target.IsStructure) return;
            if (Unstoppable.IsUnstoppable(target)) return;
            if (!toPoint) Break(source, key);
            Tether t = target.TryGetComponent(out Tether existing) ? existing : target.gameObject.AddComponent<Tether>();
            t._entries.RemoveAll(e => e.Source == source && e.Key == key && End(e));
            var entry = new Entry { Source = source, Anchor = anchor, ToPoint = toPoint, Key = key, Range = range, Remaining = seconds, Held = held };
            entry.Look = WorldLook.Show(WorldLookKind.Link, type, toPoint ? null : source, target, anchor, anchor, 0f, seconds + 0.2f);
            t._entries.Add(entry);
            t.enabled = true;
        }

        // Whether `source` has a tether with `key` on `target` right now.
        public static bool IsTetheredBy(Unit target, Unit source, string key = null) =>
            target != null && target.TryGetComponent(out Tether t) && t.enabled
            && t._entries.Exists(e => e.Source == source && (key == null || e.Key == key));

        // The unit `source` holds with `key` (null if none).
        public static Unit TargetOf(Unit source, string key)
        {
            foreach (Tether t in s_All)
                if (t._entries.Exists(e => e.Source == source && e.Key == key)) return t._unit;
            return null;
        }

        // Every tether from `source` with `key` holds for at most `seconds` more (High Voltage).
        public static void Hasten(Unit source, string key, float seconds)
        {
            foreach (Tether t in s_All)
                foreach (Entry e in t._entries)
                    if (e.Source == source && e.Key == key) e.Remaining = Mathf.Min(e.Remaining, seconds);
        }

        // Ends `source`'s tethers with `key` without effect.
        public static void Break(Unit source, string key)
        {
            foreach (Tether t in s_All.ToArray())
                t._entries.RemoveAll(e => e.Source == source && e.Key == key && End(e));
        }

        // Cleanse and Unstoppable: every tether on the unit snaps. True if there was one.
        public static bool ClearOn(Unit unit)
        {
            if (unit == null || !unit.TryGetComponent(out Tether t) || t._entries.Count == 0) return false;
            t._entries.RemoveAll(End);
            return true;
        }

        static bool End(Entry e)
        {
            WorldLook.End(e.Look);
            return true;
        }

        void Awake() => _unit = GetComponent<Unit>();
        void OnEnable() => s_All.Add(this);
        void OnDisable() => s_All.Remove(this);

        void OnDestroy()
        {
            foreach (Entry e in _entries) End(e);
            _entries.Clear();
        }

        void Update()
        {
            if (Net.NetSession.IsRemoteClient) return;
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                Entry e = _entries[i];
                bool sourceGone = !e.ToPoint && (e.Source == null || !e.Source.IsAlive);
                Vector3 from = e.ToPoint || e.Source == null ? e.Anchor : e.Source.transform.position;
                Vector3 d = _unit.transform.position - from;
                d.y = 0f;
                if (sourceGone || !_unit.IsAlive || d.magnitude > e.Range)
                {
                    End(e);
                    _entries.RemoveAt(i);
                    continue;
                }
                e.Remaining -= Time.deltaTime;
                if (e.Remaining > 0f) continue;
                End(e);
                _entries.RemoveAt(i);
                e.Held?.Invoke(_unit);
            }
            if (_entries.Count == 0) enabled = false;
        }
    }
}
