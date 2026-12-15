using UnityEngine;

namespace Moba.Abilities
{
    // Purify (shop): breaks free. Castable while stunned, hexed, feared, taunted, silenced or rooted (CastWhileDisabled): it
    // cleanses the caster (crowd control, burns, afflictions, weaken, wither; CrowdControl.Cleanse), then makes it
    // Unstoppable for `unstoppableSeconds` and `speed` faster for `speedSeconds`.
    [CreateAssetMenu(menuName = "MOBA/Spells/Purify Spell", fileName = "PurifySpell")]
    public class PurifySpell : AbilityDefinition
    {
        public float unstoppableSeconds = 1f;
        public float speed = 0.2f;
        public float speedSeconds = 1.5f;

        public override bool DealsDamage => false;
        public override bool CastWhileDisabled => true;

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            CrowdControl.Cleanse(caster);
            Unstoppable.Apply(caster, unstoppableSeconds);
            TimedBuff.Apply(caster, "purify", context.Modifiers.Duration(speedSeconds), new TimedBuff.Stats { MoveSpeed = speed });
            SpellLook.Play(SpellLookKind.Pulse, context.Modifiers.damageType, caster, caster.transform.position, Vector3.zero, 1.5f, 0f);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            "castable while stunned, hexed, feared, taunted, silenced or rooted: removes every stun, root, slow, taunt, silence, Chill, " +
            $"fear, hex, blind and damage over time from you, then you're Unstoppable for {unstoppableSeconds:0.#}s " +
            $"and {speed * 100f:0}% faster for {m.Duration(speedSeconds):0.#}s";
    }
}
