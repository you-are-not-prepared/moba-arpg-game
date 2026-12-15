using System.Collections.Generic;
using UnityEngine;

namespace Moba
{
    // A ward (Sentry): a small unit that gives its team sight (Unit.sightRadius) and reveals enemy stealth and traps
    // within RevealRange (Stealth.IsHiddenFrom, WorldLook). Enemies see it when it's in their sight; any `hits` attacks
    // kill it, whatever their damage (spells do nothing to it). Nothing attacks it on its own: creeps, towers, turrets
    // and attack-move pass it by (Unit.ignoredByAutoTarget); a player orders the attack. Its owner keeps at most a few.
    // Runs where the match is simulated; on game-server clients the component is off but still counts for reveals.
    [RequireComponent(typeof(Unit))]
    public class SentryWard : MonoBehaviour, IDamageAbsorber
    {
        public const float RevealRange = 4f;

        static readonly List<SentryWard> s_All = new();

        public int hits = 2;

        Unit _unit, _owner;
        float _remaining, _placedAt, _allow;
        int _hitsLeft;
        bool _expired;

        // Alive and not on its way out (an expired ward is only destroyed at the end of the frame).
        bool Standing => _unit != null && _unit.IsAlive && !_expired;

        public Unit Owner => _owner;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _unit.fullSightAtNight = true;
            s_All.Add(this);
        }

        void OnDestroy() => s_All.Remove(this);

        void OnEnable()
        {
            _unit.AddAbsorber(this);
            Attacker.AnyLanded += OnLanded;
        }

        void OnDisable()
        {
            _unit.RemoveAbsorber(this);
            Attacker.AnyLanded -= OnLanded;
        }

        public void Init(Unit owner, float seconds)
        {
            _owner = owner;
            _remaining = seconds;
            _placedAt = Time.time;
            _hitsLeft = Mathf.Max(1, hits);
        }

        // Whether a living ward of `team` reveals a unit of `radius` at `point`.
        public static bool Reveals(Team team, Vector3 point, float radius)
        {
            foreach (SentryWard w in s_All)
            {
                if (w == null || !w.Standing || w._unit.team != team) continue;
                Vector3 d = point - w.transform.position;
                d.y = 0f;
                if (d.magnitude - radius <= RevealRange) return true;
            }
            return false;
        }

        // The owner's wards beyond `keep - 1` are removed, oldest first, to make room for a new one.
        public static void MakeRoom(Unit owner, int keep)
        {
            var mine = new List<SentryWard>();
            foreach (SentryWard w in s_All) if (w != null && w._owner == owner && w.Standing) mine.Add(w);
            mine.Sort((a, b) => a._placedAt.CompareTo(b._placedAt));
            for (int i = 0; i <= mine.Count - keep; i++) mine[i].Expire();
        }

        public static int CountOf(Unit owner)
        {
            int n = 0;
            foreach (SentryWard w in s_All) if (w != null && w._owner == owner && w.Standing) n++;
            return n;
        }

        // Damage only gets through when an attack counts as a hit (below).
        public float Absorb(float amount, Unit source) => Mathf.Min(amount, _allow);

        void OnLanded(Unit attacker, Unit target)
        {
            if (target != _unit || attacker == null || !attacker.IsEnemyOf(_unit) || !_unit.IsAlive) return;
            _hitsLeft--;
            _allow = float.MaxValue;
            // One hit takes one point of its health bar (it has `hits`); the last one kills it.
            _unit.TakeDamage(_hitsLeft <= 0 ? _unit.maxHealth * 100f : _unit.maxHealth / Mathf.Max(1, hits), attacker);
            _allow = 0f;
        }

        void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f) Expire();
        }

        void Expire()
        {
            _expired = true;
            enabled = false;
            Destroy(gameObject);
        }
    }
}
