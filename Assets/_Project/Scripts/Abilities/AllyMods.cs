using UnityEngine;

namespace Moba.Abilities
{
    // The mods that act on the allies a spell heals, shields or buffs: Sanctuary (they take less damage), Hastening
    // (they move faster), Cleansing (a light cleanse), and Overflow (healing past full becomes a shield).
    public static class AllyMods
    {
        // An ally this cast healed, shielded or buffed.
        public static void Touched(Unit ally, in SpellModifiers m)
        {
            if (ally == null || !ally.IsAlive) return;
            if (m.lightCleanse) CrowdControl.LightCleanse(ally);
            if (m.allyDamageReduction > 0f)
                TimedBuff.Apply(ally, "sanctuary", m.allyDamageReductionSeconds, new TimedBuff.Stats { DamageReduction = m.allyDamageReduction });
            if (m.allyHaste > 0f)
                TimedBuff.Apply(ally, "mod_hastening", m.allyHasteSeconds, new TimedBuff.Stats { MoveSpeed = m.allyHaste }, showRing: false);
        }

        public static void Heal(Unit caster, Unit ally, float amount, in SpellModifiers m) =>
            Heal(caster, ally, amount, m.overflow, m.overflowSeconds, m.damageType);

        // Heals `ally`; with Overflow, what didn't fit becomes a shield (up to `overflow` of the heal), unless the ally
        // already has a bigger one.
        public static void Heal(Unit caster, Unit ally, float amount, float overflow, float overflowSeconds, DamageType type)
        {
            if (ally == null || !ally.IsAlive || amount <= 0f) return;
            float before = ally.Health;
            ally.Heal(amount);
            if (overflow <= 0f || overflowSeconds <= 0f) return;
            float withered = Wither.HealingMultiplier(ally);
            float extra = Mathf.Min(amount * withered - (ally.Health - before), amount * overflow);
            if (extra < 1f || extra <= Shield.AmountOf(ally)) return;
            // Shield.Apply takes Wither off again (and the caster's Renewal is already in the heal).
            Shield.Apply(ally, null, extra / Mathf.Max(0.01f, withered), overflowSeconds, type);
        }
    }
}
