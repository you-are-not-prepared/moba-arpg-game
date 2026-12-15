using UnityEngine;

namespace Moba
{
    // Rules shared by every crowd-control status (stun, root, slow, taunt, silence, Chill, hex, pushes and pulls):
    //  - Unstoppable units (Dagna) take none of them.
    //  - Still Mind (Wren) shortens them on her and allies near her (StillMindPassive.MultiplierFor).
    // And the cleanse (Calla): one call that removes every crowd-control status and damage over time from a unit.
    // A new status has to be added here (Clear and, if it's crowd control, Duration) to be cleansed and blocked.
    public static class CrowdControl
    {
        // How long a crowd-control status of `seconds` lasts on `target` (0 = it doesn't land).
        public static float Duration(Unit target, float seconds)
        {
            if (target == null || Unstoppable.IsUnstoppable(target)) return 0f;
            return seconds * StillMindPassive.MultiplierFor(target);
        }

        // Unstoppable starting: the crowd control already on the unit ends (damage over time stays).
        public static int ClearCrowdControl(Unit unit)
        {
            if (unit == null) return 0;
            int removed = 0;
            if (Stun.Clear(unit)) removed++;
            if (Root.Clear(unit)) removed++;
            if (Slow.Clear(unit)) removed++;
            if (Taunt.Clear(unit)) removed++;
            if (Silence.Clear(unit)) removed++;
            if (Chill.Clear(unit)) removed++;
            if (Tether.ClearOn(unit)) removed++;
            if (Hex.Clear(unit)) removed++;
            if (Fear.Clear(unit)) removed++;
            if (Blind.Clear(unit)) removed++;
            return removed;
        }

        // The cleanse: crowd control and damage over time (burns, bleeds and curses, weaken). Returns how many
        // effects it removed. Damage already dealt stays dealt.
        public static int Cleanse(Unit unit)
        {
            if (unit == null || !unit.IsAlive) return 0;
            int removed = ClearCrowdControl(unit);
            if (Burning.Clear(unit)) removed++;
            if (Affliction.Clear(unit)) removed++;
            if (Weaken.Clear(unit)) removed++;
            if (Wither.Clear(unit)) removed++;
            if (Shred.Clear(unit)) removed++;
            return removed;
        }

        // The Cleansing mod's lighter cleanse: slows, roots, Chill and damage over time (not stuns, silences, hexes,
        // fears or the rest).
        public static int LightCleanse(Unit unit)
        {
            if (unit == null || !unit.IsAlive) return 0;
            int removed = 0;
            if (Chill.Clear(unit)) removed++;
            if (Slow.Clear(unit)) removed++;
            if (Root.Clear(unit)) removed++;
            if (Burning.Clear(unit)) removed++;
            if (Affliction.Clear(unit)) removed++;
            return removed;
        }

        // Whether anything a cleanse removes is on the unit (bots).
        public static bool HasCrowdControl(Unit unit) =>
            Stun.IsStunned(unit) || Root.IsRooted(unit) || Taunt.IsTaunted(unit) || Silence.IsSilenced(unit) || Hex.Has(unit) || Fear.Has(unit) || Blind.Has(unit);
    }
}
