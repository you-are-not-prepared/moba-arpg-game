using UnityEngine;

namespace Moba
{
    // Blinded units' attacks miss: they still swing or shoot (and their attack timer runs), but deal no damage and land
    // nothing (no on-hit effects, no thorns); "miss" shows instead of a number. Spells still hit. Crowd control:
    // Unstoppable blocks it, the cleanse removes it.
    public class Blind : TimedStatus<Blind>
    {
        protected override string RingName => "Blinded";
        protected override Color RingColor => new Color(0.95f, 0.92f, 0.6f, 1f);

        public static void Apply(Unit target, float seconds) => Put(target, seconds, crowdControl: true);
    }
}
