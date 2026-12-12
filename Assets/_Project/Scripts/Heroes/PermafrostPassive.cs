using System.Collections.Generic;
using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Permafrost (Ilsa): her attacks and spell hits add Chill to enemies; enough Chill freezes them (see Chill). Some
    // spells add more (Frozen Strike, Frost Nova: SpellHitEffects.Chill is their total, the spell hit's own stack
    // included). Added by HeroDefinition.ApplyTo; talents raise the numbers (fewer stacks to freeze, a longer freeze).
    [RequireComponent(typeof(Unit))]
    public class PermafrostPassive : MonoBehaviour
    {
        [Tooltip("0.06 = each stack slows by 6%.")]
        public float slowPerStack = 0.06f;
        [Tooltip("Seconds the stacks last; every new stack refreshes them.")]
        public float seconds = 3f;
        public int freezeAt = 5;
        public float freezeSeconds = 1f;
        [Tooltip("Seconds after a freeze when the target can't be chilled.")]
        public float immuneSeconds = 4f;
        [Tooltip("A target gets at most one stack from spell hits this often (ground zones hit several times a second).")]
        public float spellHitInterval = 0.4f;

        Unit _unit;
        Attacker _attacker;
        readonly Dictionary<Unit, float> _lastSpellChill = new();
        // The target and frame of the last spell-hit stack, so a spell's own Chill total counts it (TryChill).
        Unit _hitTarget;
        int _hitFrame = -1;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _attacker = GetComponent<Attacker>();
        }

        void OnEnable()
        {
            SpellEvents.Hit += OnSpellHit;
            if (_attacker != null) _attacker.Hit += OnAttack;
        }

        void OnDisable()
        {
            SpellEvents.Hit -= OnSpellHit;
            if (_attacker != null) _attacker.Hit -= OnAttack;
        }

        void OnAttack(Unit target) => AddTo(target, 1);

        void OnSpellHit(Unit caster, Unit target, float damage)
        {
            if (caster != _unit || target == null) return;
            float now = Time.time;
            if (_lastSpellChill.TryGetValue(target, out float last) && now - last < spellHitInterval) return;
            _lastSpellChill[target] = now;
            if (_lastSpellChill.Count > 64) _lastSpellChill.Clear();
            _hitTarget = target;
            _hitFrame = Time.frameCount;
            AddTo(target, 1);
        }

        public bool AddTo(Unit target, int stacks) =>
            target != null && target.IsEnemyOf(_unit)
            && Chill.Add(target, _unit, stacks, seconds, slowPerStack, freezeAt,
                freezeSeconds + HeroAscension.StunBonusOf(_unit), immuneSeconds);

        // A spell hit that adds `total` Chill: the spell hit's own stack (if it just landed) counts toward it. Returns
        // true if the caster has Permafrost (whether or not it took), so the spell's plain slow is used only by others.
        public static bool TryChill(Unit caster, Unit target, int total)
        {
            if (caster == null || !caster.TryGetComponent(out PermafrostPassive permafrost) || !permafrost.enabled) return false;
            bool counted = permafrost._hitTarget == target && permafrost._hitFrame == Time.frameCount;
            permafrost.AddTo(target, total - (counted ? 1 : 0));
            return true;
        }
    }
}
