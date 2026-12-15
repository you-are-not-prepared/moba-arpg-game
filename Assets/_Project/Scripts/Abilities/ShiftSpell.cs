using UnityEngine;

namespace Moba.Abilities
{
    // Fen's Shift: one slot, two spells. As a Bear it casts `bear` (Maul), as a Wolf `wolf` (Lunge Bite); after the
    // cast he changes form (WildShapePassive). During Primal Fury it's free, does both (Lunge Bite, then Maul where he
    // lands), and its cooldown is at most `furyCooldown`.
    [CreateAssetMenu(menuName = "MOBA/Spells/Shift Spell", fileName = "ShiftSpell")]
    public class ShiftSpell : AbilityDefinition
    {
        public MeleeSpell bear;
        public MeleeSpell wolf;
        public float furyCooldown = 2f;

        // The spell the caster casts now.
        public MeleeSpell Current(Unit caster) =>
            caster != null && caster.TryGetComponent(out WildShapePassive shape) && shape.IsWolf ? wolf : bear;

        // In Primal Fury it opens with Lunge Bite, so it has the bite's reach.
        public override float RangeFor(Unit caster) =>
            (caster != null && caster.TryGetComponent(out WildShapePassive shape) && shape.InFury ? wolf : Current(caster)) is MeleeSpell s
                ? s.RangeFor(caster) : range;

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            caster.TryGetComponent(out WildShapePassive shape);
            bool fury = shape != null && shape.InFury;
            if (fury && wolf != null && bear != null)
            {
                // Primal Fury: free, and both parts: Lunge Bite, then Maul where he lands.
                context.Abilities.RestoreManaSpent(context.Slot);
                wolf.Execute(context);
                AbilityCastContext later = context;
                Delayed.Run(wolf.lungeSeconds + 0.05f, () =>
                {
                    if (later.Caster != null && later.Caster.IsAlive && !Stun.IsStunned(later.Caster)) bear.Execute(later);
                });
            }
            else Current(caster)?.Execute(context);
            if (shape == null) return;
            shape.Shifted();
            if (fury) context.Abilities.LimitCooldown(context.Slot, furyCooldown);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"Bear: {(bear != null ? bear.Describe(rank, m) : "")}, then you become a Wolf · Wolf: {(wolf != null ? wolf.Describe(rank, m) : "")}, then you become a Bear";
    }
}
