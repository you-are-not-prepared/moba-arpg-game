using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Live Wire (Halvard): his spell hits on an enemy hero tether him to it. If the tether holds (the hero stays within
    // range) for its time, the hero takes Lightning damage and is stunned. While a tether holds his attacks are faster.
    // High Voltage (his ultimate, a "highvoltage" marker) makes tethers stun sooner.
    // Talent hooks: livewire_range, livewire_stun, livewire_sooner.
    [RequireComponent(typeof(Unit))]
    public class LiveWirePassive : MonoBehaviour
    {
        public const string Key = "livewire";
        public const string HighVoltage = "highvoltage";

        public float seconds = 2.5f;
        public float range = 6f;
        public float damage = 40f;
        public float damagePerLevel = 5f;
        public float stun = 0.75f;
        public float attackSpeed = 0.15f;
        public float highVoltageSeconds = 1.25f;

        Unit _unit;
        HeroProgression _progression;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _progression = GetComponent<HeroProgression>();
        }

        void OnEnable() => SpellEvents.Hit += OnSpellHit;
        void OnDisable() => SpellEvents.Hit -= OnSpellHit;

        void OnSpellHit(Unit caster, Unit target, float dealt)
        {
            if (caster != _unit || target == null || !target.IsAlive || target.kind != UnitKind.Hero || !target.IsEnemyOf(_unit)) return;
            // Another hit on the hero already on the tether doesn't restart it (Stormbreak's static pulses).
            if (Tether.TargetOf(_unit, Key) == target) return;
            float time = seconds - HeroAscension.Hook(_unit, "livewire_sooner");
            if (TimedBuff.Has(_unit, HighVoltage)) time = Mathf.Min(time, highVoltageSeconds);
            Tether.Apply(target, _unit, Key, range + HeroAscension.Hook(_unit, "livewire_range"), time, Held);
        }

        void Held(Unit target)
        {
            if (_unit == null || !_unit.IsAlive || target == null || !target.IsAlive) return;
            int level = _progression != null ? _progression.Level : 1;
            SpellLook.Play(SpellLookKind.Arc, DamageType.Lightning, _unit, _unit.AimPoint, target.AimPoint - _unit.AimPoint, 0f, 0f);
            target.TakeDamage(damage + damagePerLevel * level, _unit, DamageType.Lightning);
            if (target.IsAlive) Stun.Apply(target, stun + HeroAscension.Hook(_unit, "livewire_stun"));
        }

        void Update()
        {
            if (Tether.TargetOf(_unit, Key) == null) return;
            if (TimedBuff.Has(_unit, HighVoltage)) Tether.Hasten(_unit, Key, highVoltageSeconds);
            TimedBuff.Apply(_unit, "livewire_speed", 0.25f, new TimedBuff.Stats { AttackSpeed = attackSpeed }, showRing: false);
        }
    }
}
