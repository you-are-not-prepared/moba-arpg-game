using UnityEngine;

namespace Moba
{
    // Taunted units can only attack the unit that taunted them: no walking away, no spells (HeroController, CreepAI and
    // AbilityCaster ask SourceOf). Structures are immune. A new taunt replaces the old one.
    [DisallowMultipleComponent]
    public class Taunt : MonoBehaviour
    {
        float _remaining;
        Unit _source;
        StatusRing _ring;

        public static void Apply(Unit target, Unit source, float duration)
        {
            if (target == null || !target.IsAlive || source == null || duration <= 0f) return;
            if (target.IsStructure) return;
            duration = CrowdControl.Duration(target, duration);
            if (duration <= 0f) return;
            Taunt taunt = Get(target);
            taunt._source = source;
            taunt._remaining = duration;
            taunt.enabled = true;
        }

        public static bool Clear(Unit unit)
        {
            if (!IsTaunted(unit)) return false;
            Taunt taunt = unit.GetComponent<Taunt>();
            taunt._remaining = 0f;
            taunt.enabled = false;
            return true;
        }

        public static bool IsTaunted(Unit unit) =>
            unit != null && unit.TryGetComponent(out Taunt taunt) && taunt.enabled && taunt._remaining > 0f;

        // Who `unit` has to attack, or null when it isn't taunted (or its taunter is gone this frame).
        public static Unit SourceOf(Unit unit)
        {
            if (!IsTaunted(unit)) return null;
            Unit source = unit.GetComponent<Taunt>()._source;
            return source != null && source.IsTargetable ? source : null;
        }

        // Game-server clients: shown for as long as the server says (the server forces the attacks).
        public static void SetFromServer(Unit unit, bool taunted)
        {
            if (!taunted && !unit.TryGetComponent(out Taunt _)) return;
            Taunt taunt = Get(unit);
            taunt._remaining = taunted ? float.PositiveInfinity : 0f;
            taunt.enabled = taunted;
        }

        static Taunt Get(Unit unit) => unit.TryGetComponent(out Taunt t) ? t : unit.gameObject.AddComponent<Taunt>();

        void Awake()
        {
            _ring = new StatusRing(GetComponent<Unit>(), "Taunted", new Color(1f, 0.2f, 0.15f, 1f), 0.4f, pulse: 0.15f);
            enabled = false;
        }

        void OnEnable() => _ring?.Show(true);

        void OnDisable()
        {
            _ring?.Show(false);
            _source = null;
        }

        void Update()
        {
            _ring.Tick();
            _remaining -= Time.deltaTime;
            // Ends early when the taunter dies or can't be targeted (on game-server clients the server decides).
            bool sourceGone = !float.IsPositiveInfinity(_remaining) && (_source == null || !_source.IsTargetable);
            if (_remaining > 0f && !sourceGone) return;
            _remaining = 0f;
            enabled = false;
        }
    }
}
