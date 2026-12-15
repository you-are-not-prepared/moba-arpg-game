using System.Collections.Generic;
using UnityEngine;

namespace Moba
{
    // The Shred mod: a hero hit loses part of its resistance to the hit's damage type for a while, up to MaxStacks hits
    // of each type (whoever dealt them). Unit.Resistance reads it. Not crowd control, so Unstoppable doesn't block it;
    // the cleanse removes it.
    public class Shred : TimedStatus<Shred>
    {
        public const int MaxStacks = 2;

        // Per damage type: what each stack takes off, how many there are, and when they end.
        readonly Dictionary<DamageType, (float amount, int stacks, float until)> _types = new();

        protected override string RingName => "Shredded";
        protected override Color RingColor => new Color(0.8f, 0.5f, 0.85f, 1f);

        // `amount`: 0.1 = 10 points of resistance per stack. Every hit renews the stacks of its type.
        public static void Apply(Unit target, DamageType type, float amount, float seconds)
        {
            if (target == null || target.kind != UnitKind.Hero || type == DamageType.None || amount <= 0f) return;
            bool had = Has(target);
            Shred s = Put(target, seconds, crowdControl: false);
            if (s == null) return;
            if (!had) s._types.Clear();
            int stacks = 0;
            if (s._types.TryGetValue(type, out var old) && old.until > Time.time)
            {
                stacks = old.stacks;
                amount = Mathf.Max(amount, old.amount);
            }
            s._types[type] = (amount, Mathf.Min(MaxStacks, stacks + 1), Time.time + seconds);
        }

        // How much resistance to `type` the unit has lost (0.2 = 20 points).
        public static float Lost(Unit unit, DamageType type)
        {
            if (!Has(unit) || !unit.GetComponent<Shred>()._types.TryGetValue(type, out var t)) return 0f;
            return t.until > Time.time ? t.amount * t.stacks : 0f;
        }
    }
}
