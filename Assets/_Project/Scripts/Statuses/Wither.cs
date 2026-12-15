using System.Collections.Generic;
using UnityEngine;

namespace Moba
{
    // Withered units get less from heals, shields and lifesteal (the Wither shop spell; the Withering mod is a lighter
    // one). They don't add up: the strongest one still running counts. Not crowd control, so Unstoppable doesn't block
    // it, but the cleanse removes it.
    public class Wither : TimedStatus<Wither>
    {
        public const float HealingTaken = 0.5f;

        // Each strength (what's left of heals) and when it ends.
        readonly List<(float taken, float until)> _withers = new();

        protected override string RingName => "Withered";
        protected override Color RingColor => new Color(0.45f, 0.55f, 0.2f, 1f);

        // `taken` is what's left of heals and shields (0.5 = half).
        public static void Apply(Unit target, float seconds, float taken = HealingTaken)
        {
            bool had = Has(target);
            Wither w = Put(target, seconds, crowdControl: false);
            if (w == null) return;
            if (!had) w._withers.Clear();
            float until = Time.time + seconds;
            for (int i = 0; i < w._withers.Count; i++)
            {
                if (!Mathf.Approximately(w._withers[i].taken, taken)) continue;
                w._withers[i] = (taken, Mathf.Max(w._withers[i].until, until));
                return;
            }
            w._withers.Add((taken, until));
        }

        // What `unit` gets from a heal or shield (1 = all of it).
        public static float HealingMultiplier(Unit unit)
        {
            if (!Has(unit)) return 1f;
            Wither w = unit.GetComponent<Wither>();
            // Game-server clients mirror only the flag (they show heals; the server does them).
            if (w._withers.Count == 0) return HealingTaken;
            float now = Time.time, best = 1f;
            foreach ((float taken, float until) in w._withers)
                if (until > now) best = Mathf.Min(best, taken);
            return best;
        }
    }
}
