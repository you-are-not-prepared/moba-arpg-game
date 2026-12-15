using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // A hidden trap (Ottar): arms after a moment, then waits for the first enemy hero (or monster, if `monsters`) to step
    // on it. Briar: roots and deals damage over time. Deadfall: damage and a stun to everything around it. Runs where the
    // game runs (offline, or on the game server); clients get the look (WorldLook Trap: his team sees it, enemies only
    // within WorldLook.TrapRevealRange). Bots don't avoid traps: they never "see" them.
    // Rigged (a mod): a ground spell lying in wait; the spell runs when an enemy hero steps on it.
    public class Trap : MonoBehaviour
    {
        public const float TriggerRange = 0.6f;

        public enum Kind : byte { Briar, Deadfall, Rigged }

        // Rigged: how long it takes to arm.
        const float RigArmSeconds = 0.5f;

        static readonly List<Trap> s_All = new();
        static readonly List<Unit> s_Units = new();

        public Unit Owner { get; private set; }
        public Kind TrapKind { get; private set; }
        // Briar Traps placed with Q count against a cap; Killing Field's don't.
        public bool Capped { get; private set; }

        float _armIn, _remaining;
        float _damage, _seconds, _hold, _blastRadius;
        bool _monsters;
        SpellModifiers _mods;
        // Rigged: the spell that set it (one trap per spell), and what it does.
        string _spell;
        System.Action _goOff;
        int _look;

        public static int CountOf(Unit owner, Kind kind, bool cappedOnly)
        {
            int n = 0;
            foreach (Trap t in s_All)
                if (t.Owner == owner && t.TrapKind == kind && (!cappedOnly || t.Capped)) n++;
            return n;
        }

        // Removes `owner`'s oldest trap of `kind` (capped ones only, if `cappedOnly`).
        public static void RemoveOldest(Unit owner, Kind kind, bool cappedOnly)
        {
            foreach (Trap t in s_All)
                if (t.Owner == owner && t.TrapKind == kind && (!cappedOnly || t.Capped))
                {
                    Destroy(t.gameObject);
                    s_All.Remove(t);
                    return;
                }
        }

        // Briar: `damage` over `seconds`, root `hold`. Deadfall: `damage` and stun `hold` within `blastRadius`.
        public static Trap Place(Unit owner, Kind kind, Vector3 at, float armSeconds, float lifetime, float damage,
            float seconds, float hold, float blastRadius, bool monsters, bool capped, in SpellModifiers m)
        {
            var go = new GameObject($"Trap_{kind}");
            go.transform.position = at;
            Trap t = go.AddComponent<Trap>();
            t.Owner = owner;
            t.TrapKind = kind;
            t.Capped = capped;
            t._armIn = armSeconds;
            t._remaining = lifetime;
            t._damage = damage;
            t._seconds = seconds;
            t._hold = hold;
            t._blastRadius = blastRadius;
            t._monsters = monsters;
            t._mods = m;
            t._look = WorldLook.Show(WorldLookKind.Trap, m.damageType, owner, null, at, at, kind == Kind.Deadfall ? 1.6f : 1f, lifetime);
            s_All.Add(t);
            return t;
        }

        // Rigged: `spell` waits at `at` until an enemy hero steps on it. Moves the trap the same spell set before.
        public static Trap Rig(Unit owner, string spell, Vector3 at, float lifetime, DamageType type, System.Action goOff)
        {
            foreach (Trap old in s_All)
                if (old.Owner == owner && old.TrapKind == Kind.Rigged && old._spell == spell)
                {
                    Destroy(old.gameObject);
                    s_All.Remove(old);
                    break;
                }
            SpellModifiers m = SpellModifiers.None;
            m.damageType = type;
            Trap t = Place(owner, Kind.Rigged, at, RigArmSeconds, lifetime, 0f, 0f, 0f, 0f, monsters: false, capped: false, m);
            t._spell = spell;
            t._goOff = goOff;
            return t;
        }

        void OnDestroy()
        {
            s_All.Remove(this);
            WorldLook.End(_look);
        }

        void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f || Owner == null)
            {
                Destroy(gameObject);
                return;
            }
            if (_armIn > 0f)
            {
                _armIn -= Time.deltaTime;
                return;
            }
            Unit victim = FindVictim();
            if (victim != null) Spring(victim);
        }

        Unit FindVictim()
        {
            foreach (Unit u in Unit.All)
            {
                if (!u.IsTargetable || !u.IsEnemyOf(Owner)) continue;
                bool kind = u.kind == UnitKind.Hero || (_monsters && u.kind == UnitKind.Monster);
                if (!kind) continue;
                Vector3 d = u.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude - u.radius <= TriggerRange) return u;
            }
            return null;
        }

        void Spring(Unit victim)
        {
            Vector3 at = transform.position;
            switch (TrapKind)
            {
                case Kind.Briar:
                    SpellLook.Play(SpellLookKind.Burst, _mods.damageType, Owner, at, Vector3.zero, 1.2f, 0f);
                    Root.Apply(victim, _hold);
                    Affliction.Apply(victim, Owner, _mods.damageType, _damage, _seconds, "briar_trap", 3);
                    SnareMasteryPassive.Caught(Owner, victim);
                    break;
                case Kind.Deadfall:
                    SpellLook.Play(SpellLookKind.Explosion, _mods.damageType, Owner, at, Vector3.zero, _blastRadius, 0f);
                    s_Units.Clear();
                    s_Units.AddRange(Unit.All);
                    foreach (Unit u in s_Units)
                    {
                        if (u == null || !u.IsTargetable || !u.IsEnemyOf(Owner) || u.IsStructure) continue;
                        Vector3 d = u.transform.position - at;
                        d.y = 0f;
                        if (d.magnitude - u.radius > _blastRadius) continue;
                        SpellHit.Deal(Owner, u, _damage, _mods, at);
                        if (!u.IsAlive) continue;
                        Stun.Apply(u, _hold);
                        if (u.kind == UnitKind.Hero) SnareMasteryPassive.Caught(Owner, u);
                    }
                    break;
                case Kind.Rigged:
                    _goOff?.Invoke();
                    break;
            }
            Destroy(gameObject);
        }
    }
}
