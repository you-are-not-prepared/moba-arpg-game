using UnityEngine;

namespace Moba
{
    // Withered units get less from heals, shields and lifesteal (the Wither shop spell). Not crowd control, so
    // Unstoppable doesn't block it, but the cleanse removes it.
    public class Wither : TimedStatus<Wither>
    {
        public const float HealingTaken = 0.5f;

        protected override string RingName => "Withered";
        protected override Color RingColor => new Color(0.45f, 0.55f, 0.2f, 1f);

        public static void Apply(Unit target, float seconds) => Put(target, seconds, crowdControl: false);

        // What `unit` gets from a heal or shield (1 = all of it).
        public static float HealingMultiplier(Unit unit) => Has(unit) ? HealingTaken : 1f;
    }
}
