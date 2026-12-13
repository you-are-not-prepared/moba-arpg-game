using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // Marks a circle at a point; after a short warning everything inside takes damage. Adaptive in the shop (Burst):
    // a meteor, falling arrows, ice shards, thorns, a lightning strike or a cyclone, in the hero's colours.
    [CreateAssetMenu(menuName = "MOBA/Spells/Burst Spell", fileName = "BurstSpell")]
    public class BurstSpell : AbilityDefinition
    {
        public float radius = 2.5f;
        [Tooltip("Seconds between the cast and the hit.")]
        public float delay = 0.6f;
        public float[] damageByRank = { 80f, 110f, 140f, 170f, 200f };
        [Tooltip("More than 1: that many bursts in a line from the caster toward the point, `spacing` apart, one after another.")]
        public int count = 1;
        public float spacing = 3f;
        public float stunSeconds;
        [Range(0f, 0.9f)] public float slow;
        public float slowSeconds = 2f;
        [Tooltip("Each hit burns for this fraction of its damage over 3s.")]
        public float burnFraction;
        [Tooltip("A bullseye (Eruption): enemies within this radius of the centre are stunned for innerStun instead of slowed.")]
        public float innerRadius;
        public float innerStun = 1f;
        [Tooltip("Pulls every enemy inside to the centre before the hit (Vortex).")]
        public bool pull;
        [Tooltip("Null Field: seconds of silence by rank.")]
        public float[] silenceByRank = { 0f };
        [Tooltip("Wither: seconds the enemies hit get less from heals and shields.")]
        public float witherSeconds;
        [Tooltip("Per rank: seconds the enemies hit are blinded, their attacks missing (Blinding Flash). 0 = none.")] public float[] blindByRank = { 0f };

        void Reset()
        {
            tags = SpellTags.AreaOfEffect;
            targeting = AbilityTargeting.Point;
            range = 9f;
            areaRadius = radius;
        }

        public override SpellTraits Traits => SpellTraits.DelayedArea | SpellTraits.AreaHits;

        public float DamageAt(int rank) =>
            damageByRank is { Length: > 0 } ? damageByRank[Mathf.Clamp(rank - 1, 0, damageByRank.Length - 1)] : 0f;

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            SpellModifiers m = context.Modifiers;
            if (burnFraction > 0f && m.burnFraction <= 0f)
            {
                m.burnFraction = burnFraction;
                m.burnDuration = 3f;
            }
            float damage = DamageAt(context.Rank) * m.damageMultiplier;
            float r = m.Radius(radius);
            var effects = new SpellHitEffects
            {
                Stun = stunSeconds > 0f ? stunSeconds + HeroAscension.StunBonusOf(caster) : 0f,
                Slow = slow,
                // A Duration talent on the ultimate (Cyclone) makes its slow last longer.
                SlowSeconds = slowSeconds + (context.Slot == AbilityCaster.UltimateSlot ? HeroAscension.DurationBonusOf(caster) : 0f),
                InnerRadius = innerRadius,
                InnerStun = innerStun > 0f ? innerStun + HeroAscension.StunBonusOf(caster) : 0f,
                Silence = ValueAt(silenceByRank, context.Rank),
                Wither = m.Duration(witherSeconds),
                Blind = ValueAt(blindByRank, context.Rank),
            };
            Vector3 dir = context.Point - caster.transform.position;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : caster.transform.forward;
            for (int i = 0; i < Mathf.Max(1, count); i++)
            {
                // A line ends at the target point; each burst lands a little after the one before.
                Vector3 center = count > 1 ? context.Point - dir * spacing * (count - 1 - i) : context.Point;
                // Primed: later, and harder (its damage is in the mod's multiplier).
                float wait = delay + m.primedDelay + i * 0.25f;
                SpellLook.Play(SpellLookKind.Burst, m.damageType, caster, center, Vector3.zero, r, wait);
                SpellHitEffects fx = effects;
                fx.InnerCenter = center;
                Delayed.Run(wait, () =>
                {
                    if (pull) PullIn(caster, center, r);
                    SpellArea.Circle(caster, center, r, damage, m, fx);
                });
            }
        }

        // Drags every enemy inside toward the centre.
        static void PullIn(Unit caster, Vector3 center, float radius)
        {
            if (caster == null) return;
            foreach (Unit u in new List<Unit>(Unit.All))
            {
                if (!u.IsEnemyOf(caster) || !u.IsTargetable) continue;
                Vector3 d = u.transform.position - center;
                d.y = 0f;
                if (d.magnitude - u.radius > radius) continue;
                Vector3 to = center + (d.sqrMagnitude > 0.01f ? d.normalized * Mathf.Min(d.magnitude, 0.6f) : Vector3.zero);
                Leap.Push(u, to, 0.25f);
            }
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m)
        {
            string where = count > 1 ? $"{count} {m.Radius(radius):0.#}m circles in a line" : $"a {m.Radius(radius):0.#}m circle";
            var parts = new List<string> { $"after {delay + m.primedDelay:0.##}s, {DamageAt(rank) * m.damageMultiplier:0} {DamageWord(m)} in {where}" };
            if (pull) parts.Add("pulls enemies inside to the centre first");
            if (stunSeconds > 0f) parts.Add($"stuns for {stunSeconds:0.#}s");
            if (ValueAt(silenceByRank, rank) > 0f) parts.Add($"silences for {ValueAt(silenceByRank, rank):0.#}s");
            if (ValueAt(blindByRank, rank) > 0f) parts.Add($"blinds for {ValueAt(blindByRank, rank):0.##}s: their attacks miss");
            if (witherSeconds > 0f) parts.Add($"withers for {m.Duration(witherSeconds):0.#}s: {(1f - Wither.HealingTaken) * 100f:0}% less from heals and shields");
            if (innerRadius > 0f) parts.Add($"stuns for {innerStun:0.#}s within {innerRadius:0.#}m of the centre");
            if (slow > 0f) parts.Add(innerRadius > 0f ? $"slows the rest {slow * 100f:0}% for {slowSeconds:0.#}s" : $"slows {slow * 100f:0}% for {slowSeconds:0.#}s");
            if (burnFraction > 0f && m.burnFraction <= 0f) parts.Add("burns");
            if (m.burnFraction > 0f) parts.Add($"burns for {DamageAt(rank) * m.damageMultiplier * m.burnFraction:0} over {m.burnDuration:0.#}s");
            AddTypeEffect(parts, m);
            return string.Join(" · ", parts);
        }
    }
}
