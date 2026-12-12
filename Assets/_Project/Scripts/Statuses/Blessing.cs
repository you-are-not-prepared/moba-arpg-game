using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Second Bloom (Maela): while blessed, a hit that would kill the unit leaves it at 1 health instead, then heals it
    // for `healFraction` of its max health, and the blessing is used up. Shown as a ring of petals under the unit.
    [DisallowMultipleComponent]
    public class Blessing : MonoBehaviour
    {
        static readonly Color PetalColor = new(0.55f, 0.95f, 0.5f, 1f);

        Unit _unit;
        Unit _caster;
        float _remaining;
        float _healFraction;
        bool _fromServer;
        StatusRing _ring;

        public static void Apply(Unit target, float duration, float healFraction, Unit caster)
        {
            if (target == null || !target.IsAlive || duration <= 0f) return;
            Blessing b = Get(target);
            b._fromServer = false;
            b._caster = caster;
            b._remaining = Mathf.Max(b._remaining, duration);
            b._healFraction = Mathf.Max(b._healFraction, healFraction);
            b.enabled = true;
        }

        public static bool IsBlessed(Unit unit) =>
            unit != null && unit.TryGetComponent(out Blessing b) && b.enabled && b._remaining > 0f;

        // Called by Unit just before a hit lands. Returns the damage to deal: if it would kill a blessed unit, just
        // enough to leave it at 1 health (after the heal).
        public static float Save(Unit unit, float amount)
        {
            if (amount < unit.Health || !unit.TryGetComponent(out Blessing b) || !b.enabled || b._fromServer
                || b._remaining <= 0f) return amount;
            float healFraction = b._healFraction;
            b._remaining = 0f;
            b.enabled = false; // (clears _healFraction)
            unit.Heal(unit.maxHealth * healFraction);
            SpellLook.Play(SpellLookKind.Explosion, DamageType.Nature, b._caster != null ? b._caster : unit,
                unit.transform.position, Vector3.zero, 2f, 0f);
            float target = Mathf.Min(unit.maxHealth, 1f + unit.maxHealth * healFraction);
            return Mathf.Max(0f, unit.Health - target);
        }

        // Game-server clients: shown for as long as the server says.
        public static void SetFromServer(Unit unit, bool blessed)
        {
            if (!blessed && !unit.TryGetComponent(out Blessing _)) return;
            Blessing b = Get(unit);
            b._fromServer = true;
            b._remaining = blessed ? float.PositiveInfinity : 0f;
            b.enabled = blessed;
        }

        static Blessing Get(Unit unit) => unit.TryGetComponent(out Blessing b) ? b : unit.gameObject.AddComponent<Blessing>();

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _ring = new StatusRing(_unit, "Blessed", PetalColor, 1.4f, pulse: 0.15f);
            enabled = false;
        }

        void OnEnable() => _ring?.Show(true);

        void OnDisable()
        {
            _ring?.Show(false);
            _healFraction = 0f;
        }

        void Update()
        {
            _ring.Tick();
            if (_fromServer) return;
            _remaining -= Time.deltaTime;
            if (_remaining > 0f && _unit.IsAlive) return;
            _remaining = 0f;
            enabled = false;
        }
    }
}
