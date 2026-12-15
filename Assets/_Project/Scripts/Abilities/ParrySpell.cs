using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // A block stance (Riposte): for a moment the caster takes no damage and moves at half speed. If an enemy hero hit
    // it meanwhile, it slashes everything around it when the stance ends (damage plus a share of what it blocked, and a
    // stun). If nothing hit it, part of the cooldown comes back.
    [CreateAssetMenu(menuName = "MOBA/Spells/Parry Spell", fileName = "ParrySpell")]
    public class ParrySpell : AbilityDefinition
    {
        public float[] damageByRank = { 80f, 120f, 160f, 200f, 240f };

        public override SpellTraits Traits => SpellTraits.AreaHits | SpellTraits.Controls;
        public float stanceSeconds = 1f;
        [Tooltip("0.5 = half speed during the stance.")]
        public float slowDuringStance = 0.5f;
        public float radius = 3f;
        [Tooltip("Share of the blocked hero damage added to the counter.")]
        public float blockedFraction = 0.25f;
        public float stunSeconds = 1f;
        [Tooltip("Share of the cooldown given back when nothing hit the stance.")]
        public float refund = 0.5f;

        void Reset()
        {
            tags = SpellTags.Melee | SpellTags.AreaOfEffect;
            targeting = AbilityTargeting.Instant;
            range = 0f;
        }

        public override float IndicatorRange => radius;

        public float DamageAt(int rank) => ValueAt(damageByRank, rank);

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            SpellModifiers m = context.Modifiers;
            AbilityCaster abilities = context.Abilities;
            int slot = context.Slot;
            float damage = DamageAt(context.Rank) * m.damageMultiplier;
            float r = m.Reach(radius);
            float stun = stunSeconds + HeroAscension.StunBonusOf(caster);

            TimedBuff.Apply(caster, "parry", stanceSeconds, new TimedBuff.Stats { MoveSpeed = -slowDuringStance }, showRing: false);
            Parry.Apply(caster, stanceSeconds, (blocked, heroHit) =>
            {
                if (caster == null || !caster.IsAlive) return;
                if (!heroHit)
                {
                    if (abilities != null) abilities.ScaleCooldown(slot, 1f - refund);
                    return;
                }
                SpellLook.Play(SpellLookKind.Slash, m.damageType, caster, caster.transform.position, caster.transform.forward, r, 0f);
                SpellLook.Play(SpellLookKind.Pulse, m.damageType, caster, caster.transform.position, Vector3.zero, r, 0f);
                SpellArea.Circle(caster, caster.transform.position, r, damage + blocked * blockedFraction, m,
                    new SpellHitEffects { Stun = stun });
            });
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m)
        {
            var parts = new List<string>
            {
                $"for {stanceSeconds:0.#}s you block all damage and move at half speed",
                $"if an enemy hero hit you, then {DamageAt(rank) * m.damageMultiplier:0} {DamageWord(m)} + {blockedFraction * 100f:0}% of what you blocked within {m.Reach(radius):0.#}m, stunning for {m.Control(stunSeconds):0.##}s",
                $"otherwise {refund * 100f:0}% of the cooldown comes back",
            };
            AddTypeEffect(parts, m);
            return string.Join(" · ", parts);
        }
    }
}
