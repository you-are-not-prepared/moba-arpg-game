using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Moba.Abilities
{
    // Rush forward (Charge). The caster stops at the first enemy hero it reaches, which takes the damage and is stunned;
    // creeps in the way are pushed aside and take the same damage. The caster takes less damage while charging.
    // With passThrough (Thessa's Gale Step) the caster dashes the full distance through everything, hitting each enemy
    // it passes once; it usually has charges (AbilityDefinition.charges).
    [CreateAssetMenu(menuName = "MOBA/Spells/Charge Spell", fileName = "ChargeSpell")]
    public class ChargeSpell : AbilityDefinition
    {
        public float[] damageByRank = { 70f, 95f, 120f, 145f, 170f };
        [Tooltip("Always the full distance toward the click (shorter where walkable ground ends).")]
        public float distance = 8f;
        [Tooltip("Metres per second.")]
        public float speed = 20f;
        public float stunSeconds = 1f;
        [Tooltip("0.3 = takes 30% less damage while charging.")]
        public float damageReduction = 0.3f;
        [Tooltip("Dash through every enemy instead of stopping at the first hero; each one passed is hit once.")]
        public bool passThrough;
        [Tooltip("How close (edge to edge) a unit has to be to the caster to be hit.")]
        public float hitRadius = 0.6f;

        public override SpellTraits Traits => SpellTraits.Moves | (stunSeconds > 0f ? SpellTraits.Controls : SpellTraits.None);

        void Reset()
        {
            tags = SpellTags.Melee | SpellTags.Movement;
            targeting = AbilityTargeting.Point;
            range = 0f;
        }

        public float DamageAt(int rank) => ValueAt(damageByRank, rank);

        public override float IndicatorRange => distance;

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            SpellModifiers m = context.Modifiers;
            float damage = DamageAt(context.Rank) * m.damageMultiplier;
            float stun = stunSeconds > 0f ? stunSeconds + HeroAscension.StunBonusOf(caster) : 0f;

            Vector3 from = caster.transform.position;
            Vector3 dir = context.Point - from;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : caster.transform.forward;
            Vector3 to = from + dir * distance;
            if (NavMesh.Raycast(from, to, out NavMeshHit wall, NavMesh.AllAreas)) to = wall.position;
            float seconds = Mathf.Max(0.1f, (to - from).magnitude / speed);

            if (damageReduction > 0f)
                TimedBuff.Apply(caster, "charge", seconds + 0.1f, new TimedBuff.Stats { DamageReduction = damageReduction }, showRing: false);
            var struck = new HashSet<Unit>();
            Unit hero = null;
            SpellLook.Play(SpellLookKind.Line, m.damageType, caster, from, to - from, 0.6f, 0f);

            bool Stop()
            {
                if (caster == null || !caster.IsAlive) return true;
                foreach (Unit u in new List<Unit>(Unit.All))
                {
                    if (!u.IsEnemyOf(caster) || !u.IsTargetable || struck.Contains(u)) continue;
                    if (u.IsStructure) continue;
                    if (caster.EdgeDistanceTo(u) > hitRadius) continue;
                    struck.Add(u);
                    if (passThrough)
                    {
                        Hit(caster, u, damage, m, stun);
                        continue;
                    }
                    if (u.kind == UnitKind.Hero)
                    {
                        hero = u;
                        return true;
                    }
                    Hit(caster, u, damage, m, 0f);
                    // Aside: to whichever side of the charge it's on.
                    Vector3 side = Vector3.Cross(Vector3.up, dir);
                    if (Vector3.Dot(u.transform.position - caster.transform.position, side) < 0f) side = -side;
                    Leap.Push(u, u.transform.position + side * 1.5f, 0.15f, replacePush: true);
                }
                return false;
            }

            Leap.Perform(caster, to, seconds, 0f, () =>
            {
                TimedBuff.Remove(caster, "charge");
                if (hero == null || caster == null || !caster.IsAlive) return;
                SpellLook.Play(SpellLookKind.Explosion, m.damageType, caster, hero.transform.position, dir, 1.5f, 0f);
                Hit(caster, hero, damage, m, stun);
            }, Stop);
        }

        static void Hit(Unit caster, Unit target, float damage, in SpellModifiers m, float stun)
        {
            if (target == null || !target.IsTargetable) return;
            SpellHit.Deal(caster, target, damage, m, caster.transform.position);
            if (stun > 0f && target.IsAlive) Stun.Apply(target, m.Control(stun));
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m)
        {
            var parts = new List<string>();
            if (passThrough)
            {
                parts.Add($"dash {distance:0.#}m through enemies; each one passed takes {DamageAt(rank) * m.damageMultiplier:0} {DamageWord(m)}");
                if (stunSeconds > 0f) parts.Add($"and is stunned for {m.Control(stunSeconds):0.##}s");
            }
            else
            {
                parts.Add($"charge {distance:0.#}m; the first enemy hero reached takes {DamageAt(rank) * m.damageMultiplier:0} {DamageWord(m)} and is stunned for {m.Control(stunSeconds):0.##}s");
                parts.Add("creeps in the way are pushed aside and take the same damage");
            }
            if (damageReduction > 0f) parts.Add($"{damageReduction * 100f:0}% less damage taken while charging");
            if (charges > 1) parts.Add($"{charges} charges, each recharging on its own");
            AddTypeEffect(parts, m);
            return string.Join(" · ", parts);
        }
    }
}
