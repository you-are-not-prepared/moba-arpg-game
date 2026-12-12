using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Ambush (Nyx): once no enemy has seen her for `unseenSeconds` (fog, brush, stealth), her next attack or spell hit
    // deals `bonus` more and silences the target. The bonus is a second hit of the same type right after. Added by
    // HeroDefinition.ApplyTo; talents shorten the wait, lengthen the silence and raise the bonus.
    [RequireComponent(typeof(Unit))]
    public class AmbushPassive : MonoBehaviour
    {
        [Tooltip("Seconds unseen by every enemy before the next hit is an ambush.")]
        public float unseenSeconds = 2f;
        [Tooltip("0.35 = the ambush hit deals 35% more.")]
        public float bonus = 0.35f;
        public float silenceSeconds = 1f;
        [Tooltip("Once ready, it stays ready this long after an enemy sees her: attacking or pouncing out of brush shows her " +
                 "before the hit lands.")]
        public float graceSeconds = 1f;

        Unit _unit;
        Attacker _attacker;
        float _lastSeen;
        float _readyUntil;
        float _nextCheck;
        bool _spending;

        // Whether the next hit is an ambush (HUD: the capsule dims while it's ready).
        public bool Ready => _unit != null && _unit.IsAlive && (Time.time - _lastSeen >= unseenSeconds || Time.time < _readyUntil);

        public static bool IsReady(Unit unit) => unit != null && unit.TryGetComponent(out AmbushPassive a) && a.enabled && a.Ready;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _attacker = GetComponent<Attacker>();
            _lastSeen = Time.time;
        }

        void OnEnable()
        {
            SpellEvents.Hit += OnSpellHit;
            if (_attacker != null) _attacker.Landed += OnAttack;
        }

        void OnDisable()
        {
            SpellEvents.Hit -= OnSpellHit;
            if (_attacker != null) _attacker.Landed -= OnAttack;
        }

        void Update()
        {
            if (Time.time < _nextCheck) return;
            _nextCheck = Time.time + 0.1f;
            if (!_unit.IsAlive)
            {
                _lastSeen = Time.time;
                _readyUntil = 0f;
                return;
            }
            if (Time.time - _lastSeen >= unseenSeconds) _readyUntil = Time.time + graceSeconds;
            if (SeenByEnemies()) _lastSeen = Time.time;
        }

        bool SeenByEnemies() => Vision.CanSee(_unit.team == Team.Blue ? Team.Red : Team.Blue, _unit);

        void OnAttack(Unit target) => Spring(target, _attacker != null ? _attacker.TotalDamage : 0f, DamageType.None);

        void OnSpellHit(Unit caster, Unit target, float damage)
        {
            // The bonus takes the hit's own type, so it is 35% of that hit after the target's resistances too.
            if (caster == _unit) Spring(target, damage, SpellEvents.CurrentType);
        }

        void Spring(Unit target, float damage, DamageType type)
        {
            if (_spending || !Ready || target == null || !target.IsEnemyOf(_unit)) return;
            _spending = true;
            _lastSeen = Time.time;
            _readyUntil = 0f;
            if (target.IsTargetable && damage > 0f) target.TakeDamage(damage * bonus, _unit, type);
            if (target.IsAlive) Silence.Apply(target, silenceSeconds);
            SpellLook.Play(SpellLookKind.Burst, _unit.baseDamageType, _unit, target.transform.position, target.transform.forward,
                target.radius + 0.4f, 0f);
            _spending = false;
        }
    }
}
