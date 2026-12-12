using System.Collections.Generic;
using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Bonus typed damage on the unit's basic attacks for a while (Empower), or on the next few (Shadowstep). The
    // attack itself stays untyped; the bonus is a separate hit of the spell's type, landing with the attack (a ranged
    // attack's bonus lands when its shot would). Optionally every Nth attack also splashes the enemies around the
    // target. One entry per key; casting again refreshes it.
    [DisallowMultipleComponent]
    public class AttackBonus : MonoBehaviour
    {
        sealed class Entry
        {
            public string Key;
            public DamageType Type;
            public float Damage;
            // Extra damage: this fraction of the target's missing health.
            public float MissingHealth;
            // Attacks left (-1 = every attack until it runs out).
            public int AttacksLeft;
            public float Remaining;
            public int SplashEvery;
            public float SplashRadius;
            public int Count;
            public bool TypeEffects;
            // The cast's modifiers (Shadowstep): its hit goes through SpellHit with them.
            public SpellModifiers Mods;
        }

        Unit _unit;
        Attacker _attacker;
        readonly List<Entry> _entries = new();

        public static void Apply(Unit unit, string key, float duration, float damage, DamageType type, int attacks = -1,
            float missingHealth = 0f, int splashEvery = 0, float splashRadius = 0f, bool typeEffects = false,
            SpellModifiers? mods = null)
        {
            if (unit == null || !unit.IsAlive || duration <= 0f) return;
            if (!unit.TryGetComponent(out AttackBonus bonus)) bonus = unit.gameObject.AddComponent<AttackBonus>();
            Entry e = bonus._entries.Find(x => x.Key == key);
            if (e == null) bonus._entries.Add(e = new Entry { Key = key });
            e.Type = type;
            e.Damage = damage;
            e.MissingHealth = missingHealth;
            e.AttacksLeft = attacks;
            e.Remaining = duration;
            e.SplashEvery = splashEvery;
            e.SplashRadius = splashRadius;
            e.Count = 0;
            e.TypeEffects = typeEffects;
            SpellModifiers m = mods ?? SpellModifiers.None;
            m.damageType = type;
            m.typeEffects = typeEffects;
            e.Mods = m;
            bonus.enabled = true;
        }

        public static bool IsActive(Unit unit) =>
            unit != null && unit.TryGetComponent(out AttackBonus b) && b.enabled && b._entries.Count > 0;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _attacker = GetComponent<Attacker>();
            if (_attacker != null) _attacker.Hit += OnAttack;
        }

        void OnDestroy()
        {
            if (_attacker != null) _attacker.Hit -= OnAttack;
        }

        void Update()
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                _entries[i].Remaining -= Time.deltaTime;
                if (_entries[i].Remaining <= 0f || !_unit.IsAlive) _entries.RemoveAt(i);
            }
            if (_entries.Count == 0) enabled = false;
        }

        void OnAttack(Unit target)
        {
            if (!enabled || target == null) return;
            float delay = _attacker.projectileSpeed > 0f
                ? Mathf.Max(0f, _unit.EdgeDistanceTo(target)) / _attacker.projectileSpeed
                : 0f;
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                Entry e = _entries[i];
                e.Count++;
                bool splash = e.SplashEvery > 0 && e.Count % e.SplashEvery == 0;
                Entry hit = e;
                if (delay > 0f) Delayed.Run(delay, () => Land(hit, target, splash));
                else Land(hit, target, splash);
                if (e.AttacksLeft > 0 && --e.AttacksLeft == 0) _entries.RemoveAt(i);
            }
            if (_entries.Count == 0) enabled = false;
        }

        void Land(Entry e, Unit target, bool splash)
        {
            if (_unit == null || target == null || !target.IsTargetable) return;
            float damage = e.Damage + (e.MissingHealth > 0f ? (target.maxHealth - target.Health) * e.MissingHealth : 0f);
            SpellHit.Deal(_unit, target, damage, e.Mods, transform.position);
            if (!splash || e.SplashRadius <= 0f) return;
            SpellLook.Play(SpellLookKind.Pulse, e.Type, _unit, target.transform.position, Vector3.zero, e.SplashRadius, 0f);
            Vector3 center = target.transform.position;
            foreach (Unit u in new List<Unit>(Unit.All))
            {
                if (u == target || !u.IsEnemyOf(_unit) || !u.IsTargetable) continue;
                Vector3 d = u.transform.position - center;
                d.y = 0f;
                if (d.magnitude - u.radius > e.SplashRadius) continue;
                u.TakeDamage(e.Damage, _unit, e.Type);
                SpellEvents.RaiseHit(_unit, u, e.Damage, e.Type);
            }
        }
    }
}
