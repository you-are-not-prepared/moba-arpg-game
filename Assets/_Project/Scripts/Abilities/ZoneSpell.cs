using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // Places an area on the ground at a point (GroundZone): after an optional warning delay it can freeze the enemies
    // inside, then for a while slows and damages enemies and heals and speeds up allied heroes inside. One spell type
    // for many effects: Ilsa's Glacial Prison (freeze + slowing field), Maela's Sanctuary (healing grove).
    [CreateAssetMenu(menuName = "MOBA/Spells/Zone Spell", fileName = "ZoneSpell")]
    public class ZoneSpell : AbilityDefinition
    {
        public override bool DealsDirectHits => false;

        public float radius = 3.5f;
        [Tooltip("Seconds of warning before the zone takes effect.")]
        public float delay;
        [Tooltip("Seconds the zone lasts once active, per rank (last entry repeats).")]
        public float[] durationByRank = { 3f };
        [Tooltip("Seconds enemies inside are frozen (stunned) when the zone takes effect, per rank. 0 = none.")]
        public float[] freezeByRank = { 0f };
        [Tooltip("0.3 = enemies inside move 30% slower.")]
        [Range(0f, 0.9f)] public float enemySlow;
        public float enemyDamagePerSecond;
        [Tooltip("Per rank, overrides enemyDamagePerSecond when set (shop spells).")]
        public float[] enemyDamagePerSecondByRank = { };
        [Tooltip("Allied heroes inside heal this fraction of max health per second, per rank (0.04 = 4%).")]
        public float[] allyHealByRank = { 0f };
        [Tooltip("0.2 = allied heroes inside move 20% faster.")]
        public float allyMoveSpeed;
        public Material zoneMaterial;
        [Tooltip("Shown during the delay (defaults to the zone material).")]
        public Material warningMaterial;

        void Reset()
        {
            targeting = AbilityTargeting.Point;
            range = 9f;
            areaRadius = radius;
        }

        static float ByRank(float[] values, int rank) =>
            values is { Length: > 0 } ? values[Mathf.Clamp(rank - 1, 0, values.Length - 1)] : 0f;

        public float Duration(int rank) => ByRank(durationByRank, rank);
        public float Freeze(int rank) => ByRank(freezeByRank, rank);
        public float AllyHeal(int rank) => ByRank(allyHealByRank, rank);
        public float DamagePerSecond(int rank) =>
            enemyDamagePerSecondByRank is { Length: > 0 } ? ByRank(enemyDamagePerSecondByRank, rank) : enemyDamagePerSecond;
        public bool Offensive => freezeByRank is { Length: > 0 } && freezeByRank[0] > 0f || DamagePerSecond(1) > 0f || enemySlow > 0f && AllyHeal(1) <= 0f;

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            float freeze = Freeze(context.Rank);
            if (freeze > 0f) freeze += HeroAscension.StunBonusOf(caster);
            float damage = DamagePerSecond(context.Rank) * context.Modifiers.damageMultiplier;
            float r = context.Modifiers.Radius(radius);
            float duration = context.Modifiers.Duration(Duration(context.Rank) + HeroAscension.DurationBonusOf(caster));
            // Adaptive zones are drawn in the caster's colours (SpellLook) instead of the zone's materials.
            if (adaptive) SpellLook.Play(SpellLookKind.Zone, context.Modifiers.damageType, caster, context.Point, Vector3.zero, r, delay + duration);
            GroundZone.Create(caster, context.Point, r, delay, duration,
                freeze, enemySlow, damage, AllyHeal(context.Rank), allyMoveSpeed, warningMaterial, zoneMaterial,
                context.Modifiers.damageType, shown: !adaptive);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers modifiers)
        {
            var parts = new List<string>();
            if (Freeze(rank) > 0f) parts.Add($"after {delay:0.##}s freezes enemies for {Freeze(rank):0.##}s");
            if (enemySlow > 0f) parts.Add($"slows enemies {enemySlow * 100f:0}%");
            if (DamagePerSecond(rank) > 0f) parts.Add($"{DamagePerSecond(rank) * modifiers.damageMultiplier:0} {DamageWord(modifiers)}/s to enemies");
            if (AllyHeal(rank) > 0f) parts.Add($"allies heal {AllyHeal(rank) * 100f:0}% max health/s");
            if (allyMoveSpeed > 0f) parts.Add($"+{allyMoveSpeed * 100f:0}% ally movement speed");
            return $"{modifiers.Radius(radius):0.#}m area for {modifiers.Duration(Duration(rank)):0.#}s: " + string.Join(" · ", parts);
        }
    }
}
