using System;
using System.Collections.Generic;
using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Timed extras on a hero's attacks, from an ultimate (BuffSpell.riders), when each attack lands:
    //   push (Unstoppable Force), slow (Deep Winter), a cleave round the hero every Nth attack (Deep Winter), a chain to
    //   more enemies near the target (High Voltage); and thorns: enemy attacks on the hero deal damage back, healing
    //   the hero for it (Thornhide). Casting again replaces them. Runs where the damage is dealt (offline or the server).
    [DisallowMultipleComponent]
    public class AttackRiders : MonoBehaviour
    {
        [Serializable]
        public struct Spec
        {
            [Tooltip("Metres each attack pushes the target away.")] public float push;
            [Tooltip("0.2 = attacks slow 20%.")] public float slow;
            public float slowSeconds;
            [Tooltip("Every this-many attacks also hit everything within cleaveRadius of the hero. 0 = none.")]
            public int cleaveEvery;
            public float cleaveRadius;
            [Tooltip("Attacks jump to this many more enemies within chainRadius of the target, for chainFraction.")]
            public int chain;
            public float chainRadius;
            public float chainFraction;
            [Tooltip("Damage dealt back to every enemy whose attack lands on the hero; the hero heals for it.")]
            public float thorns;
            [Tooltip("The thorns' damage type (None = Nature).")] public DamageType thornsType;
            [Tooltip("Spiked Guard: the thorns don't heal the hero.")] public bool thornsNoHeal;

            public bool IsEmpty => push <= 0f && slow <= 0f && cleaveEvery <= 0 && chain <= 0 && thorns <= 0f;
        }

        Unit _unit;
        Attacker _attacker;
        Spec _spec;
        float _remaining;
        int _attacks;
        static readonly List<Unit> s_Hit = new();

        public static void Apply(Unit unit, float seconds, in Spec spec)
        {
            if (unit == null || !unit.IsAlive || seconds <= 0f || spec.IsEmpty) return;
            AttackRiders r = unit.TryGetComponent(out AttackRiders existing) ? existing : unit.gameObject.AddComponent<AttackRiders>();
            r._spec = spec;
            r._remaining = seconds;
            r._attacks = 0;
            r.enabled = true;
        }

        public static bool IsActive(Unit unit) => unit != null && unit.TryGetComponent(out AttackRiders r) && r.enabled;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _attacker = GetComponent<Attacker>();
        }

        void OnEnable()
        {
            if (_attacker != null) _attacker.Landed += OnLanded;
            Attacker.AnyLanded += OnAnyLanded;
        }

        void OnDisable()
        {
            if (_attacker != null) _attacker.Landed -= OnLanded;
            Attacker.AnyLanded -= OnAnyLanded;
        }

        void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f || !_unit.IsAlive) enabled = false;
        }

        void OnLanded(Unit target)
        {
            if (Net.NetSession.IsRemoteClient || target == null) return;
            DamageType type = _unit.baseDamageType;
            float damage = _attacker != null ? _attacker.TotalDamage : 0f;
            _attacks++;
            if (target.IsAlive && !target.IsStructure)
            {
                if (_spec.push > 0f)
                {
                    Vector3 dir = target.transform.position - _unit.transform.position;
                    dir.y = 0f;
                    if (dir.sqrMagnitude > 0.01f) Leap.Push(target, target.transform.position + dir.normalized * _spec.push, 0.15f);
                }
                if (_spec.slow > 0f) Slow.Apply(target, _spec.slow, _spec.slowSeconds);
            }
            int every = Mathf.Max(0, _spec.cleaveEvery - Mathf.RoundToInt(HeroAscension.Hook(_unit, "cleave_sooner")));
            if (every > 0 && _attacks % Mathf.Max(1, every) == 0)
            {
                s_Hit.Clear();
                foreach (Unit u in Unit.All)
                    if (u != target && u.IsEnemyOf(_unit) && u.IsTargetable && _unit.EdgeDistanceTo(u) <= _spec.cleaveRadius) s_Hit.Add(u);
                SpellLook.Play(SpellLookKind.Pulse, type, _unit, _unit.transform.position, Vector3.zero, _spec.cleaveRadius, 0f);
                foreach (Unit u in s_Hit)
                {
                    u.TakeDamage(damage, _unit, type);
                    if (_spec.slow > 0f && u.IsAlive) Slow.Apply(u, _spec.slow, _spec.slowSeconds);
                }
            }
            if (_spec.chain > 0)
            {
                s_Hit.Clear();
                int chain = _spec.chain + Mathf.RoundToInt(HeroAscension.Hook(_unit, "chain_more"));
                Unit from = target;
                for (int i = 0; i < chain; i++)
                {
                    Unit next = null;
                    float best = _spec.chainRadius;
                    foreach (Unit u in Unit.All)
                    {
                        if (u == target || s_Hit.Contains(u) || !u.IsEnemyOf(_unit) || !u.IsTargetable || u.team == Team.Neutral) continue;
                        float d = from.EdgeDistanceTo(u);
                        if (d <= best) { best = d; next = u; }
                    }
                    if (next == null) break;
                    s_Hit.Add(next);
                    SpellLook.Play(SpellLookKind.Arc, DamageType.Lightning, _unit, from.AimPoint, next.AimPoint - from.AimPoint, 0f, 0f);
                    next.TakeDamage(damage * _spec.chainFraction, _unit, DamageType.Lightning);
                    from = next;
                }
            }
            s_Hit.Clear();
        }

        // Thorns: an enemy's attack landed on this hero.
        void OnAnyLanded(Unit attacker, Unit target)
        {
            if (target != _unit || _spec.thorns <= 0f || attacker == null || !attacker.IsEnemyOf(_unit)) return;
            if (Net.NetSession.IsRemoteClient || !attacker.IsTargetable || attacker.IsStructure) return;
            float before = attacker.Health;
            attacker.TakeDamage(_spec.thorns, _unit, _spec.thornsType != DamageType.None ? _spec.thornsType : DamageType.Nature);
            if (!_spec.thornsNoHeal) _unit.Heal(before - attacker.Health);
        }
    }
}
