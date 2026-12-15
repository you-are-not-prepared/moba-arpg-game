using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // A soul link (Soul Link): lives on the allied hero. While it lasts, `share` of the damage enemies deal it goes to the
    // linker instead (Unit.ApplyDamage, after a Bulwark share). It breaks when they get more than `range` apart or the
    // linker dies; if it lasts its whole time, both heal `healAtEnd`. A line joins them meanwhile. One per hero: a new
    // link replaces the old one. Runs where the match is simulated.
    [DisallowMultipleComponent]
    public class SoulLink : MonoBehaviour
    {
        Unit _unit, _linker;
        float _remaining, _range, _share, _heal, _overflow, _overflowSeconds;
        DamageType _type;
        int _look;

        public static void Apply(Unit ally, Unit linker, float seconds, float range, float share, float healAtEnd, DamageType type,
            float overflow = 0f, float overflowSeconds = 0f)
        {
            if (ally == null || linker == null || ally == linker || !ally.IsAlive || !linker.IsAlive || seconds <= 0f) return;
            SoulLink link = ally.TryGetComponent(out SoulLink existing) ? existing : ally.gameObject.AddComponent<SoulLink>();
            if (link.enabled) link.End(heal: false);
            link._linker = linker;
            link._remaining = seconds;
            link._range = range;
            link._share = Mathf.Clamp01(share);
            link._heal = healAtEnd;
            link._overflow = overflow;
            link._overflowSeconds = overflowSeconds;
            link._type = type;
            link._look = WorldLook.Show(WorldLookKind.Link, type, linker, ally, default, default, 0f, seconds + 0.2f);
            link.enabled = true;
        }

        public static bool IsLinked(Unit ally) => ally != null && ally.TryGetComponent(out SoulLink l) && l.enabled;

        // Called by Unit.ApplyDamage for a hero hit by an enemy: hands the linker its share and returns the rest.
        public static float TakeShare(Unit victim, float amount, Unit source, DamageType type)
        {
            if (!victim.TryGetComponent(out SoulLink link) || !link.enabled || link._linker == null || !link._linker.IsTargetable) return amount;
            float taken = amount * link._share;
            link._linker.TakeSharedDamage(taken, source, type);
            return amount - taken;
        }

        void Awake() => _unit = GetComponent<Unit>();

        void Update()
        {
            _remaining -= Time.deltaTime;
            bool broken = _unit == null || !_unit.IsAlive || _linker == null || !_linker.IsAlive
                          || _unit.EdgeDistanceTo(_linker) > _range;
            if (broken) End(heal: false);
            else if (_remaining <= 0f) End(heal: true);
        }

        void End(bool heal)
        {
            if (heal)
            {
                Abilities.AllyMods.Heal(_linker, _unit, _heal, _overflow, _overflowSeconds, _type);
                Abilities.AllyMods.Heal(_linker, _linker, _heal, _overflow, _overflowSeconds, _type);
            }
            WorldLook.End(_look);
            _linker = null;
            enabled = false;
        }
    }
}
