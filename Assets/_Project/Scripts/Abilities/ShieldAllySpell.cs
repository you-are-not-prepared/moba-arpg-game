using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // Shields allied heroes: one (a unit-targeted ally, or yourself) or every one within `radius` (Instant). Optionally
    // cleanses them first and speeds them up. Calla's Purifying Bloom (cleanse + shield) and Petal Storm (shield + haste).
    [CreateAssetMenu(menuName = "MOBA/Spells/Shield Ally Spell", fileName = "ShieldAllySpell")]
    public class ShieldAllySpell : AbilityDefinition
    {
        public override bool DealsDamage => false;
        public override SpellTraits Traits => SpellTraits.Shields;

        public float[] shieldByRank = { 60f, 80f, 100f, 120f, 140f };
        public float shieldSeconds = 2.5f;
        public bool cleanse;
        [Tooltip("Every allied hero within this of the caster (Instant spells).")] public float radius = 10f;
        [Tooltip("0.2 = 20% faster for moveSeconds.")] public float moveSpeed;
        public float moveSeconds = 4f;
        [Tooltip("Talent hook that adds metres to the cast range (e.g. \"bloom_range\").")] public string rangeHook;
        [Tooltip("Heals each a part of their missing health (0.15 = 15%), Second Wind.")] public float[] missingHealByRank = { };
        [Tooltip("Talent hook added to the missing-health part (\"secondwind_more\").")] public string missingHealHook;
        [Tooltip("Talent hook that adds seconds to the speed (\"petal_speed_seconds\").")] public string speedHook = "petal_speed_seconds";

        public float ShieldAt(int rank) => ValueAt(shieldByRank, rank);

        public override float RangeFor(Unit caster) =>
            range + (string.IsNullOrEmpty(rangeHook) ? 0f : HeroAscension.Hook(caster, rangeHook));

        public override bool IsValidTarget(Unit caster, Unit target) =>
            base.IsValidTarget(caster, target) && target.kind == UnitKind.Hero;

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            SpellModifiers m = context.Modifiers;
            float shield = m.Heal(ShieldAt(context.Rank) * m.damageMultiplier);
            var targets = new List<Unit>();
            if (targeting == AbilityTargeting.Unit) targets.Add(context.Target != null ? context.Target : caster);
            else
                foreach (Unit u in Unit.All)
                    if (u.kind == UnitKind.Hero && u.IsAlive && !u.IsEnemyOf(caster) && caster.EdgeDistanceTo(u) <= m.Radius(radius)) targets.Add(u);
            if (targeting != AbilityTargeting.Unit)
                SpellLook.Play(SpellLookKind.Pulse, m.damageType, caster, caster.transform.position, Vector3.zero, m.Radius(radius), 0f);
            float moveFor = moveSeconds + (string.IsNullOrEmpty(speedHook) ? 0f : HeroAscension.Hook(caster, speedHook));
            float missing = ValueAt(missingHealByRank, context.Rank);
            if (missing > 0f && !string.IsNullOrEmpty(missingHealHook)) missing += HeroAscension.Hook(caster, missingHealHook);
            foreach (Unit u in targets)
            {
                if (u == null || !u.IsAlive) continue;
                if (cleanse)
                {
                    int removed = CrowdControl.Cleanse(u);
                    RenewalPassive.Cleansed(caster, u, removed);
                    SpellLook.Play(SpellLookKind.Burst, m.damageType, caster, u.transform.position, Vector3.zero, u.radius + 0.8f, 0f);
                }
                if (shield > 0f) Shield.Apply(u, caster, shield, shieldSeconds, m.damageType);
                if (missing > 0f) u.Heal(m.Heal((u.maxHealth - u.Health) * missing) * RenewalPassive.Multiplier(caster, u));
                if (moveSpeed > 0f)
                    TimedBuff.Apply(u, "shield_ally_speed", moveFor, new TimedBuff.Stats { MoveSpeed = moveSpeed });
                AllyMods.Touched(u, m);
            }
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m)
        {
            var parts = new List<string>();
            string who = targeting == AbilityTargeting.Unit ? $"an allied hero within {range:0.#}m (or yourself)" : $"every allied hero within {radius:0.#}m";
            if (cleanse) parts.Add($"cleanses {who} (removes stuns, roots, slows, silences, taunts, Chill, burns and bleeds)");
            if (ShieldAt(rank) > 0f)
                parts.Add($"{(cleanse ? "then shields them" : "shields " + who)} for {m.Heal(ShieldAt(rank) * m.damageMultiplier):0} for {shieldSeconds:0.#}s");
            float missing = ValueAt(missingHealByRank, rank);
            if (missing > 0f) parts.Add($"heals {who} for {missing * 100f:0}% of their missing health");
            if (moveSpeed > 0f) parts.Add($"+{moveSpeed * 100f:0}% movement speed for {moveSeconds:0.#}s");
            return string.Join(" · ", parts);
        }
    }
}
