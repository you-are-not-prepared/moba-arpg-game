using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Moba.Abilities
{
    // Teleport behind an enemy (Shadowstep), then the next attack within a few seconds deals bonus damage plus a share of
    // the target's missing health. The caster starts attacking the target right away.
    [CreateAssetMenu(menuName = "MOBA/Spells/Blink Strike Spell", fileName = "BlinkStrikeSpell")]
    public class BlinkStrikeSpell : AbilityDefinition
    {
        public float[] bonusByRank = { 60f, 90f, 120f, 150f, 180f };
        [Tooltip("Extra damage: this fraction of the target's missing health.")]
        public float missingHealth = 0.1f;
        [Tooltip("Seconds the empowered attack waits.")]
        public float window = 3f;

        public override SpellTraits Traits => SpellTraits.Moves;

        void Reset()
        {
            tags = SpellTags.Melee | SpellTags.Movement;
            targeting = AbilityTargeting.Unit;
            unitFilter = UnitTargetFilter.Enemy;
            range = 7f;
        }

        public float BonusAt(int rank) => ValueAt(bonusByRank, rank);

        public override bool IsValidTarget(Unit caster, Unit target) =>
            base.IsValidTarget(caster, target) && !target.IsStructure;

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            Unit target = context.Target;
            SpellModifiers m = context.Modifiers;
            if (target == null) return;

            Vector3 from = caster.transform.position;
            Vector3 away = target.transform.position - from;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : caster.transform.forward;
            Vector3 behind = target.transform.position + away * (target.radius + caster.radius + 0.3f);
            if (!NavMesh.SamplePosition(behind, out NavMeshHit hit, 2f, NavMesh.AllAreas)
                && !NavMesh.SamplePosition(target.transform.position, out hit, 3f, NavMesh.AllAreas)) return;

            SpellLook.Play(SpellLookKind.Explosion, m.damageType, caster, from, Vector3.zero, 1f, 0f);
            if (caster.TryGetComponent(out NavMeshAgent agent) && agent.enabled) agent.Warp(hit.position);
            else caster.transform.position = hit.position;
            Vector3 facing = target.transform.position - hit.position;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.001f) caster.transform.rotation = Quaternion.LookRotation(facing);
            SpellLook.Play(SpellLookKind.Explosion, m.damageType, caster, hit.position, Vector3.zero, 1f, 0f);

            AttackBonus.Apply(caster, "shadowstep", window, BonusAt(context.Rank) * m.damageMultiplier, m.damageType,
                attacks: 1, missingHealth: missingHealth, typeEffects: m.typeEffects, mods: m);
            if (caster.TryGetComponent(out HeroController hero)) hero.OrderAttack(target);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m)
        {
            var parts = new List<string>
            {
                $"teleport behind an enemy within {range:0.#}m",
                $"your next attack within {window:0.#}s deals {BonusAt(rank) * m.damageMultiplier:0} more {DamageWord(m)} + {missingHealth * 100f:0}% of its missing health",
            };
            AddTypeEffect(parts, m);
            return string.Join(" · ", parts);
        }
    }
}
