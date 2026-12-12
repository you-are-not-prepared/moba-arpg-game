using UnityEngine;

namespace Moba.Abilities
{
    // Storm Orbs (Corvin): orbs circle the caster for a few seconds; each hits the first enemy it touches, then is gone
    // (OrbitingOrbs). One cast for Static Charge: when charged, the first orb hit chains.
    [CreateAssetMenu(menuName = "MOBA/Spells/Storm Orbs Spell", fileName = "StormOrbsSpell")]
    public class StormOrbsSpell : AbilityDefinition
    {
        public float[] damageByRank = { 40f, 55f, 70f, 85f, 100f };
        public int orbs = 3;
        public float seconds = 4f;
        [Tooltip("Metres from the caster's centre to the orbs.")]
        public float orbitRadius = 2.2f;
        [Tooltip("Full turns per second.")]
        public float turnsPerSecond = 0.45f;
        public float orbSize = 0.45f;

        void Reset() => targeting = AbilityTargeting.Instant;

        public float DamageAt(int rank) =>
            damageByRank is { Length: > 0 } ? damageByRank[Mathf.Clamp(rank - 1, 0, damageByRank.Length - 1)] : 0f;

        public int OrbsWith(in SpellModifiers m) => Mathf.Max(1, orbs + m.extraOrbs);
        public float SecondsWith(in SpellModifiers m) => m.Duration(seconds + m.orbSecondsBonus);

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            bool charged = caster.TryGetComponent(out StaticCharge charge) && charge.NextIsCharged;
            OrbitingOrbs.Start(caster, OrbsWith(context.Modifiers), SecondsWith(context.Modifiers), orbitRadius,
                turnsPerSecond, orbSize, DamageAt(context.Rank) * context.Modifiers.damageMultiplier, context.Modifiers,
                charged ? charge : null);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"{OrbsWith(m)} orbs circle you for {SecondsWith(m):0.#}s; each hits the first enemy it touches for " +
            $"{DamageAt(rank) * m.damageMultiplier:0}";
    }
}
