using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Hunter's Mark (Kael): every `attacksPerMark`-th attack in a row landing on the same hero and every spell hit on a
    // hero marks it (Mark): his
    // team sees it through fog and brush, and it takes `damageBonus` more from him. Added by HeroDefinition.ApplyTo;
    // talents lengthen the mark and raise the bonus.
    [RequireComponent(typeof(Unit))]
    public class HuntersMarkPassive : MonoBehaviour, IOutgoingDamageModifier
    {
        public int attacksPerMark = 3;
        public float markSeconds = 4f;
        [Tooltip("0.12 = marked heroes take 12% more damage from Kael.")]
        public float damageBonus = 0.12f;

        Unit _unit;
        Attacker _attacker;
        int _attacks;
        Unit _lastTarget;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _attacker = GetComponent<Attacker>();
        }

        void OnEnable()
        {
            SpellEvents.Hit += OnSpellHit;
            if (_attacker != null) _attacker.Landed += OnAttack;
            _unit.AddDamageModifier(this);
        }

        void OnDisable()
        {
            SpellEvents.Hit -= OnSpellHit;
            if (_attacker != null) _attacker.Landed -= OnAttack;
            _unit.RemoveDamageModifier(this);
        }

        void OnAttack(Unit target)
        {
            if (target == null || target.kind != UnitKind.Hero || !target.IsEnemyOf(_unit)) return;
            // The count is per target: switching to another hero starts it again.
            if (target != _lastTarget)
            {
                _lastTarget = target;
                _attacks = 0;
            }
            if (++_attacks < Mathf.Max(1, attacksPerMark)) return;
            _attacks = 0;
            Mark.Apply(target, _unit.team, markSeconds);
        }

        void OnSpellHit(Unit caster, Unit target, float damage)
        {
            if (caster == _unit && target != null && target.kind == UnitKind.Hero && target.IsEnemyOf(_unit))
                Mark.Apply(target, _unit.team, markSeconds);
        }

        public float ModifyOutgoingDamage(Unit target, float amount) =>
            Mark.IsMarkedBy(target, _unit.team) ? amount * (1f + damageBonus) : amount;
    }
}
