using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // Eira's Shatterpoint: lunges onto an enemy hero and cuts it several times; each cut deals more to a slowed target.
    // She leaves an afterimage where she started and can cast again to snap back to it.
    [CreateAssetMenu(menuName = "MOBA/Spells/Shatterpoint Spell", fileName = "ShatterpointSpell")]
    public class ShatterpointSpell : AbilityDefinition
    {
        public float[] damageByRank = { 60f, 90f, 120f };
        public int cuts = 3;
        public float cutSeconds = 0.6f;
        [Tooltip("0.3 = each cut deals 30% more to a slowed target.")] public float slowedBonus = 0.3f;
        public float afterimageSeconds = 3f;

        public float DamageAt(int rank) => ValueAt(damageByRank, rank);

        void Reset()
        {
            tags = SpellTags.Melee | SpellTags.Movement;
            targeting = AbilityTargeting.Unit;
            unitFilter = UnitTargetFilter.Enemy;
            range = 6f;
        }

        public override bool IsValidTarget(Unit caster, Unit target) =>
            base.IsValidTarget(caster, target) && target.kind == UnitKind.Hero;

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            Unit target = context.Target;
            SpellModifiers m = context.Modifiers;
            if (target == null) return;
            Vector3 from = caster.transform.position;
            float damage = DamageAt(context.Rank) * m.damageMultiplier;
            int count = cuts + Mathf.RoundToInt(HeroAscension.Hook(caster, "shatter_cuts"));

            float imageSeconds = afterimageSeconds + HeroAscension.Hook(caster, "afterimage_seconds");
            int image = WorldLook.Show(WorldLookKind.Afterimage, m.damageType, caster, null, from, from, 0f, imageSeconds);
            bool snapped = false;
            context.Abilities.OpenRecast(context.Slot, imageSeconds, second =>
            {
                snapped = true;
                WorldLook.End(image);
                if (second.Caster != null && second.Caster.IsAlive) DashSpell.SnapTo(second.Caster, from);
            }, context);

            Vector3 d = from - target.transform.position;
            d.y = 0f;
            Vector3 to = target.transform.position + (d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward) * (target.radius + caster.radius + 0.2f);
            float gap = cutSeconds / Mathf.Max(1, count);
            Leap.Perform(caster, to, 0.2f, 0.5f, () =>
            {
                for (int i = 0; i < count; i++)
                    Delayed.Run(gap * i, () =>
                    {
                        if (snapped || caster == null || !caster.IsAlive || target == null || !target.IsTargetable || Stun.IsStunned(caster)) return;
                        if (caster.EdgeDistanceTo(target) > caster.radius + 1.5f) return;   // pushed or pulled away mid-combo
                        SpellLook.Play(SpellLookKind.Slash, m.damageType, caster, caster.transform.position, target.transform.position - caster.transform.position, 1.5f, 0f);
                        SpellHit.Deal(caster, target, damage * (Slow.IsSlowed(target) ? 1f + slowedBonus : 1f), m, caster.transform.position);
                    });
            });
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"lunge onto an enemy hero within {range:0.#}m and cut it {cuts} times for {DamageAt(rank) * m.damageMultiplier:0} {DamageWord(m)} each " +
            $"({slowedBonus * 100f:0}% more if it's slowed) · cast again within {afterimageSeconds:0.#}s to snap back to where you started";
    }
}
