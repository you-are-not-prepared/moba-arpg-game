using System.Collections.Generic;
using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Echo (Vesh): `delay` seconds after one of his spells hits, an echo hits the same target again for `fraction` of
    // the damage (the hit's own type; slows, stuns and other effects don't repeat, and echoes don't echo). Added by
    // HeroDefinition.ApplyTo; talents make echoes stronger and sooner.
    [RequireComponent(typeof(Unit))]
    public class EchoPassive : MonoBehaviour
    {
        [Tooltip("0.3 = the echo deals 30% of the hit's damage.")]
        public float fraction = 0.3f;
        public float delay = 1.5f;

        Unit _unit;
        // Ground zones hit several times a second: the echo's look shows at most this often per target.
        readonly Dictionary<Unit, float> _lastLook = new();

        void Awake() => _unit = GetComponent<Unit>();
        void OnEnable() => SpellEvents.Hit += OnSpellHit;
        void OnDisable() => SpellEvents.Hit -= OnSpellHit;

        void OnSpellHit(Unit caster, Unit target, float damage)
        {
            if (caster != _unit || target == null || damage <= 0f || fraction <= 0f) return;
            float echo = damage * fraction;
            DamageType type = SpellEvents.CurrentType;
            Unit self = _unit;
            Delayed.Run(Mathf.Max(0.1f, delay), () =>
            {
                if (self == null || target == null || !target.IsTargetable) return;
                float now = Time.time;
                if (!_lastLook.TryGetValue(target, out float last) || now - last >= 0.4f)
                {
                    _lastLook[target] = now;
                    if (_lastLook.Count > 64) _lastLook.Clear();
                    SpellLook.Play(SpellLookKind.Pulse, type != DamageType.None ? type : self.baseDamageType, self, target.transform.position, Vector3.zero,
                        target.radius + 0.5f, 0f);
                }
                target.TakeDamage(echo, self, type);
            });
        }
    }
}
