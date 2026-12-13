using System;
using System.Collections.Generic;
using Moba.Abilities;
using UnityEngine;
using UnityEngine.AI;

namespace Moba.Objectives
{
    // A neutral objective's brain (game#51). It stands at home until hit, then fights whoever hits it, preferring
    // the closest. Pulled more than `leashRange` from home, or left without anyone to fight for `calmSeconds`, it
    // walks home healing, and is back to full health when it gets there. Its abilities are ordinary spell assets
    // (a BurstSpell for a slam), cast with no caster stats. Runs on the server (or offline) only.
    [RequireComponent(typeof(Unit), typeof(Attacker), typeof(NavMeshAgent))]
    public class NeutralAI : MonoBehaviour
    {
        [Serializable]
        public class Ability
        {
            public AbilityDefinition spell;
            [Tooltip("Seconds between casts (the first comes this long after the fight starts).")]
            public float interval = 6f;
            [Tooltip("Cast only with at least `minHeroes` enemy heroes within this distance (edge to edge).")]
            public float triggerRange = 3f;
            public int minHeroes = 1;
            [Tooltip("Centred on the neutral itself (a slam); otherwise on its target.")]
            public bool atSelf = true;
            [Tooltip("Hits push enemies this far from the centre (negative: pull).")]
            public float knockback;
            public float damage = 1f;
        }

        public float leashRange = 12f;
        public float calmSeconds = 4f;
        [Tooltip("Fraction of max health healed per second while walking home.")]
        public float resetHealPerSecond = 0.3f;
        [Tooltip("Attackers count as foes for this long after their last hit.")]
        public float grudgeSeconds = 6f;
        public Ability[] abilities = Array.Empty<Ability>();
        [Tooltip("Below this fraction of health it attacks faster (0 = never).")]
        public float enrageBelow;
        public float enrageAttackSpeed = 0.25f;
        [Tooltip("Neutrals that fight together: hitting one provokes them all (the Reliquary's keepers). Set at runtime.")]
        [NonSerialized] public List<NeutralAI> group;

        Unit _unit;
        Attacker _attacker;
        NavMeshAgent _agent;
        Vector3 _home;
        Unit _target;
        bool _resetting, _fighting, _enraged;
        float _noTargetSince;
        float[] _nextCast;
        readonly Dictionary<Unit, float> _foes = new();
        static readonly List<Unit> s_Stale = new();

        public bool IsResetting => _resetting;
        public bool IsEnraged => _enraged;
        public Vector3 Home => _home;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _attacker = GetComponent<Attacker>();
            _agent = GetComponent<NavMeshAgent>();
            _nextCast = new float[abilities.Length];
            Unit.AnyDamaged += OnAnyDamaged;
        }

        void Start() => _home = transform.position;

        void OnDestroy() => Unit.AnyDamaged -= OnAnyDamaged;

        void OnAnyDamaged(Unit victim, Unit source, float amount)
        {
            if (victim != _unit || source == null || source.team == _unit.team || !enabled) return;
            Provoke(source);
            if (group == null) return;
            foreach (NeutralAI other in group)
                if (other != null && other != this) other.Provoke(source);
        }

        // `source` becomes a foe (it hit this neutral or one of its group).
        public void Provoke(Unit source)
        {
            if (_resetting || source == null || !_unit.IsAlive) return;
            _foes[source] = Time.time;
            if (_fighting) return;
            _fighting = true;
            for (int i = 0; i < abilities.Length; i++) _nextCast[i] = Time.time + abilities[i].interval * 0.5f;
        }

        void Update()
        {
            if (!_unit.IsAlive) return;
            // A wind-up (Cleave) holds it in place too, so the hit lands where the warning was drawn.
            bool stunned = Stun.IsStunned(_unit) || Leap.IsLeaping(_unit) || Channel.IsChanneling(_unit);
            if (_agent.isOnNavMesh) _agent.isStopped = stunned || Root.IsRooted(_unit);
            if (stunned) return;
            if (Fear.Has(_unit))
            {
                MoveTo(Fear.FleePoint(_unit));
                return;
            }

            if (!_enraged && enrageBelow > 0f && _unit.Health < _unit.maxHealth * enrageBelow && !_resetting)
            {
                _enraged = true;
                _attacker.attackSpeedMultiplier *= 1f + enrageAttackSpeed;
            }

            if (_resetting)
            {
                _unit.Heal(_unit.maxHealth * resetHealPerSecond * Time.deltaTime, ignoreWither: true);
                if (FlatDistance(transform.position, _home) > 1f)
                {
                    MoveTo(_home);
                    return;
                }
                _unit.Heal(_unit.maxHealth, ignoreWither: true);
                _resetting = false;
                if (_enraged)
                {
                    _enraged = false;
                    _attacker.attackSpeedMultiplier /= 1f + enrageAttackSpeed;
                }
                if (_agent.isOnNavMesh && _agent.hasPath) _agent.ResetPath();
                return;
            }

            if (FlatDistance(transform.position, _home) > leashRange)
            {
                StartReset();
                return;
            }

            if (!IsValid(_target)) _target = PickTarget();
            if (_target == null)
            {
                if (_fighting && Time.time - _noTargetSince > calmSeconds) StartReset();
                else if (!_fighting && FlatDistance(transform.position, _home) > 1f) MoveTo(_home);
                return;
            }
            _noTargetSince = Time.time;

            CastAbilities();
            if (_attacker.InRange(_target))
            {
                if (_agent.isOnNavMesh && _agent.hasPath) _agent.ResetPath();
                _attacker.TryAttack(_target);
            }
            else
            {
                MoveTo(_target.transform.position);
            }
        }

        bool IsValid(Unit u)
        {
            if (u == null || !u.IsTargetable || Stealth.IsHiddenFrom(u, _unit.team)) return false;
            if (!_foes.TryGetValue(u, out float last) || Time.time - last > grudgeSeconds) return false;
            return FlatDistance(u.transform.position, _home) - u.radius <= leashRange;
        }

        Unit PickTarget()
        {
            Unit best = null;
            float bestDistance = float.MaxValue;
            s_Stale.Clear();
            foreach (KeyValuePair<Unit, float> foe in _foes)
            {
                if (foe.Key == null || Time.time - foe.Value > grudgeSeconds)
                {
                    s_Stale.Add(foe.Key);
                    continue;
                }
                if (!IsValid(foe.Key)) continue;
                float d = _unit.EdgeDistanceTo(foe.Key);
                if (d >= bestDistance) continue;
                bestDistance = d;
                best = foe.Key;
            }
            foreach (Unit u in s_Stale) _foes.Remove(u);
            s_Stale.Clear();
            return best;
        }

        void CastAbilities()
        {
            for (int i = 0; i < abilities.Length; i++)
            {
                Ability a = abilities[i];
                if (a.spell == null || Time.time < _nextCast[i] || HeroesWithin(a.triggerRange) < a.minHeroes) continue;
                _nextCast[i] = Time.time + a.interval;
                SpellModifiers m = SpellModifiers.None;
                m.damageType = DamageType.Physical;
                m.knockback = a.knockback;
                m.damageMultiplier = a.damage;
                Vector3 point = a.atSelf ? transform.position : _target.transform.position;
                a.spell.Execute(new AbilityCastContext(_unit, null, 0, 1, point, _target, m));
            }
        }

        int HeroesWithin(float range)
        {
            int count = 0;
            foreach (Unit u in Unit.All)
                if (u.kind == UnitKind.Hero && u.IsEnemyOf(_unit) && u.IsTargetable && _unit.EdgeDistanceTo(u) <= range) count++;
            return count;
        }

        void StartReset()
        {
            _resetting = true;
            _fighting = false;
            _target = null;
            _foes.Clear();
        }

        void MoveTo(Vector3 point)
        {
            if (!_agent.isOnNavMesh) return;
            if (!_agent.hasPath || FlatDistance(_agent.destination, point) > 0.5f) _agent.SetDestination(point);
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
