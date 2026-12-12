using UnityEngine;

namespace Moba.Abilities
{
    // Turns the caster invisible to enemies with more movement speed (Vanish; see Stealth). Attacking or casting ends
    // it, and the first hit after that deals more damage and slows.
    [CreateAssetMenu(menuName = "MOBA/Spells/Stealth Spell", fileName = "StealthSpell")]
    public class StealthSpell : AbilityDefinition
    {
        public override bool DealsDamage => false;

        public float[] secondsByRank = { 3f, 3.25f, 3.5f, 3.75f, 4f };
        [Tooltip("0.25 = 25% faster while stealthed.")]
        public float moveSpeed = 0.25f;
        [Tooltip("0.3 = the first hit out of stealth deals 30% more.")]
        public float ambushBonus = 0.3f;
        public float ambushSlow = 0.4f;
        public float ambushSlowSeconds = 1.5f;

        void Reset()
        {
            tags = SpellTags.Movement | SpellTags.Duration;
            targeting = AbilityTargeting.Instant;
            range = 0f;
        }

        public float SecondsAt(int rank) => ValueAt(secondsByRank, rank);

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            float duration = context.Modifiers.Duration(SecondsAt(context.Rank) + HeroAscension.DurationBonusOf(caster));
            SpellLook.Play(SpellLookKind.Pulse, context.Modifiers.damageType, caster, caster.transform.position, Vector3.zero, 1.5f, 0f);
            Stealth.Apply(caster, duration, ambushBonus, ambushSlow, ambushSlowSeconds);
            TimedBuff.Apply(caster, Stealth.SpeedKey, duration, new TimedBuff.Stats { MoveSpeed = moveSpeed }, showRing: false);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"invisible to enemies for {m.Duration(SecondsAt(rank)):0.##}s with +{moveSpeed * 100f:0}% movement speed (enemy towers within " +
            $"{Stealth.TowerReveal:0}m reveal you) · attacking or casting ends it, and your first hit then deals " +
            $"{ambushBonus * 100f:0}% more and slows {ambushSlow * 100f:0}% for {ambushSlowSeconds:0.#}s";
    }
}
