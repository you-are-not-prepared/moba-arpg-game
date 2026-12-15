using UnityEngine;

namespace Moba.Abilities
{
    // Soul Link (shop): links the caster to an allied hero in range for `seconds` (SoulLink): `share` of the damage
    // enemies deal the ally goes to the caster instead. It breaks past `breakRange`; held to the end, both heal.
    [CreateAssetMenu(menuName = "MOBA/Spells/Soul Link Spell", fileName = "SoulLinkSpell")]
    public class SoulLinkSpell : AbilityDefinition
    {
        public float seconds = 4f;
        public float breakRange = 10f;
        public float share = 0.3f;
        public float[] healByRank = { 40f, 60f, 80f, 100f, 120f };

        public override bool DealsDamage => false;
        public override SpellTraits Traits => SpellTraits.Heals;

        public override bool IsValidTarget(Unit caster, Unit target) =>
            base.IsValidTarget(caster, target) && target != caster && target.kind == UnitKind.Hero;

        public override void Execute(in AbilityCastContext context)
        {
            if (context.Target == null) return;
            DamageType type = context.Modifiers.damageType != DamageType.None ? context.Modifiers.damageType : context.Caster.baseDamageType;
            SoulLink.Apply(context.Target, context.Caster, context.Modifiers.Duration(seconds), breakRange, share,
                context.Modifiers.Heal(ValueAt(healByRank, context.Rank) * context.Modifiers.damageMultiplier), type,
                context.Modifiers.overflow, context.Modifiers.overflowSeconds);
            AllyMods.Touched(context.Target, context.Modifiers);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"link to an allied hero within {range:0}m for {m.Duration(seconds):0.#}s: {share * 100f:0}% of the damage enemies deal them goes to you instead; " +
            $"it breaks past {breakRange:0}m; held to the end, you both heal {ValueAt(healByRank, rank) * m.damageMultiplier:0}";
    }
}
