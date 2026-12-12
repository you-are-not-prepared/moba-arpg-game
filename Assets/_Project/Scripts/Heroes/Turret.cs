using System.Collections.Generic;
using UnityEngine;

namespace Moba
{
    // A summoned turret (Brann's Deploy Turret): it stands where it was placed and shoots the nearest enemy creep or
    // hero in range (never structures or jungle monsters) until its time runs out or it is destroyed. Enemies and
    // towers can attack it (towers treat it like a creep). Runs where the match is simulated; game-server clients get
    // it as a network object (NetworkUnit turns this off there).
    [RequireComponent(typeof(Unit), typeof(Attacker))]
    public class Turret : MonoBehaviour
    {
        static readonly List<Turret> s_All = new();

        Unit _unit;
        Attacker _attacker;
        Unit _owner;
        Unit _target;
        float _remaining;
        float _placedAt;

        public Unit Owner => _owner;

        // Who gets the credit for what `source` did: a turret's owner, otherwise the source itself (kills, assists).
        public static Unit Credit(Unit source) =>
            source != null && source.kind == UnitKind.Summon && source.TryGetComponent(out Turret t) && t._owner != null
                ? t._owner
                : source;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _attacker = GetComponent<Attacker>();
        }

        void OnEnable() => s_All.Add(this);
        void OnDisable() => s_All.Remove(this);

        public void Init(Unit owner, float seconds, float damage, DamageType type)
        {
            _owner = owner;
            _remaining = seconds;
            _placedAt = Time.time;
            _attacker.damage = damage;
            _attacker.damageType = type;
        }

        // The owner's turrets beyond `keep - 1` are removed, oldest first, to make room for a new one.
        public static void MakeRoom(Unit owner, int keep)
        {
            var mine = new List<Turret>();
            foreach (Turret t in s_All) if (t != null && t._owner == owner) mine.Add(t);
            mine.Sort((a, b) => a._placedAt.CompareTo(b._placedAt));
            for (int i = 0; i <= mine.Count - keep; i++) mine[i].Expire();
        }

        public static int CountOf(Unit owner)
        {
            int n = 0;
            foreach (Turret t in s_All) if (t != null && t._owner == owner && t._unit.IsAlive) n++;
            return n;
        }

        void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f || _owner == null)
            {
                Expire();
                return;
            }
            if (!_unit.IsAlive) return;
            if (_target == null || !_target.IsTargetable || !_attacker.InRange(_target) || Stealth.IsHiddenFrom(_target, _unit.team))
                _target = _unit.FindClosestEnemy(_attacker.range, u => u.kind == UnitKind.Creep || u.kind == UnitKind.Hero || u.kind == UnitKind.Summon);
            if (_target != null) _attacker.TryAttack(_target);
        }

        void Expire()
        {
            enabled = false;
            Destroy(gameObject);
        }
    }
}
