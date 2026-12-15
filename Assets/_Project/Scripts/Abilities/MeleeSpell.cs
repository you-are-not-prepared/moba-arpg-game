using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Moba.Abilities
{
    // A melee spell: a swing at everything in a cone in front of the caster (Rend), a slam along a line (Sunder), or,
    // with a lunge, a quick dash to a point that hits everything around where it lands. Adaptive in the shop: the
    // swing and the impact take the hero's damage type and colours.
    [CreateAssetMenu(menuName = "MOBA/Spells/Melee Spell", fileName = "MeleeSpell")]
    public class MeleeSpell : AbilityDefinition
    {
        public float[] damageByRank = { 70f, 100f, 130f, 160f, 190f };

        [Header("Swing (no lunge)")]
        [Tooltip("How far the cone reaches past the caster's edge.")]
        public float reach = 3f;
        [Tooltip("Width of the cone in degrees.")]
        public float coneAngle = 120f;

        [Header("Line (instead of a cone)")]
        [Tooltip("More than 0: hits a strip this long in front of the caster instead of the cone.")]
        public float lineLength;
        public float lineWidth = 1.5f;
        [Tooltip("Seconds the caster stands still before the hit, for a line or a cone (a stun cancels it).")]
        public float windup;

        [Header("Lunge")]
        public bool lunge;
        public float lungeSeconds = 0.25f;
        public float lungeHeight = 0.8f;
        [Tooltip("Hits everything within this radius of where the caster lands.")]
        public float landingRadius = 2.2f;

        [Header("On hit")]
        public float stunSeconds;
        [Tooltip("Seconds the targets can't move (Lunge Bite).")] public float rootSeconds;
        [Tooltip("Killing an enemy hero with it resets its cooldown (Reap).")] public bool resetOnHeroKill;
        [Tooltip("Killing anything else gives back this much of its cooldown (Reap: 0.3).")] public float killRefund;
        [Tooltip("Bonus damage: this fraction of the target's missing health.")]
        public float executeFraction;
        [Tooltip("Heat the caster gains when the spell hits anything (Kindled Blade).")]
        public int heatStacks;
        [Tooltip("Chill stacks each hit adds in all, from a caster with Permafrost (Frozen Strike, Frost Nova).")]
        public int chillStacks;
        [Tooltip("0.3 = enemies hit are 30% slower for slowSeconds (with chillStacks: only from a caster without Permafrost).")]
        public float slow;
        public float slowSeconds = 1.5f;
        [Tooltip("0.15 = enemies hit take 15% more damage of every type for weakenSeconds.")]
        public float weaken;
        public float weakenSeconds = 4f;
        [Tooltip("Per rank: damage over time on enemies hit, over afflictSeconds, stacking up to afflictStacks (Rend).")]
        public float[] afflictByRank = { 0f };
        public float afflictSeconds = 4f;
        public int afflictStacks = 1;

        void Reset()
        {
            tags = SpellTags.Melee | SpellTags.AreaOfEffect;
            targeting = AbilityTargeting.Point;
            range = 0f;
        }

        public override SpellTraits Traits =>
            SpellTraits.AreaHits | (!lunge && lineLength <= 0f && coneAngle < 360f ? SpellTraits.Cone : SpellTraits.None)
            | (resetOnHeroKill ? SpellTraits.KillReset : SpellTraits.None)
            | (ValueAt(afflictByRank, 1) > 0f ? SpellTraits.DamageOverTime : SpellTraits.None)
            | (stunSeconds > 0f || rootSeconds > 0f || slow > 0f ? SpellTraits.Controls : SpellTraits.None)
            | (lunge ? SpellTraits.Moves : SpellTraits.None);

        public override float IndicatorRange => lunge ? range : lineLength > 0f ? lineLength : reach;

        public float DamageAt(int rank) =>
            damageByRank is { Length: > 0 } ? damageByRank[Mathf.Clamp(rank - 1, 0, damageByRank.Length - 1)] : 0f;

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            SpellModifiers m = context.Modifiers;
            float damage = DamageAt(context.Rank) * m.damageMultiplier;
            Vector3 dir = context.Point - caster.transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = caster.transform.forward;
            var effects = new SpellHitEffects
            {
                Stun = stunSeconds > 0f ? stunSeconds + HeroAscension.StunBonusOf(caster) : 0f,
                Root = rootSeconds,
                Execute = executeFraction,
                Weaken = weaken,
                WeakenSeconds = weakenSeconds,
                AfflictTotal = m.Duration(ValueAt(afflictByRank, context.Rank)),
                AfflictSeconds = m.Duration(afflictSeconds),
                AfflictStacks = afflictStacks,
                AfflictKey = name,
                Chill = chillStacks,
                Slow = slow,
                SlowSeconds = slowSeconds,
            };
            int heat = heatStacks;
            AbilityCaster abilities = context.Abilities;
            int slot = context.Slot;
            bool watchKills = resetOnHeroKill || killRefund > 0f;
            int heroKills = 0, otherKills = 0;
            void OnDied(Unit dead, Unit killer)
            {
                if (killer != caster || dead == null || !dead.IsEnemyOf(caster)) return;
                if (dead.kind == UnitKind.Hero) heroKills++;
                else otherKills++;
            }
            // Counts what the hit itself kills (not burns or bleeds later), then resets or refunds the cooldown.
            int Watched(System.Func<int> hit)
            {
                if (!watchKills) return hit();
                heroKills = otherKills = 0;
                Unit.AnyDied += OnDied;
                int count;
                try { count = hit(); }
                finally { Unit.AnyDied -= OnDied; }
                if (abilities != null && slot >= 0)
                {
                    if (resetOnHeroKill && heroKills > 0) abilities.LimitCooldown(slot, 0f);
                    else if (killRefund > 0f && otherKills > 0) abilities.RefundCooldown(slot, killRefund);
                }
                return count;
            }

            if (lineLength > 0f)
            {
                float length = m.Reach(lineLength);
                Vector3 forward = dir.normalized;
                void Slam()
                {
                    if (caster == null || !caster.IsAlive || Stun.IsStunned(caster)) return;
                    Vector3 origin = caster.transform.position;
                    SpellLook.Play(SpellLookKind.Line, m.damageType, caster, origin, forward * (caster.radius + length), lineWidth, 0f);
                    if (Watched(() => SpellArea.Line(caster, origin, forward, caster.radius + length, lineWidth, damage, m, effects)) > 0)
                        AddHeat(caster, heat);
                }
                if (windup <= 0f)
                {
                    Slam();
                    return;
                }
                Channel.Begin(caster, windup);
                Delayed.Run(windup, Slam);
                return;
            }

            if (!lunge)
            {
                float r = m.Reach(reach);
                void Swing()
                {
                    if (caster == null || !caster.IsAlive || Stun.IsStunned(caster)) return;
                    // A full circle (Frost Nova) bursts out from the caster; a cone is a swing.
                    if (coneAngle >= 360f)
                        SpellLook.Play(SpellLookKind.Explosion, m.damageType, caster, caster.transform.position, dir, caster.radius + r, 0f);
                    else
                        SpellLook.Play(SpellLookKind.Slash, m.damageType, caster, caster.transform.position, dir, caster.radius + r, 0f);
                    if (Watched(() => SpellArea.Cone(caster, dir, r, coneAngle, damage, m, effects)) > 0) AddHeat(caster, heat);
                }
                if (windup <= 0f)
                {
                    Swing();
                    return;
                }
                // A wind-up (the Guardian's Cleave): a warning disc over most of the cone, then the swing.
                Vector3 centre = caster.transform.position + dir.normalized * (caster.radius + r * 0.5f);
                SpellLook.Play(SpellLookKind.Zone, m.damageType, caster, centre, dir, r * 0.55f, windup);
                Channel.Begin(caster, windup);
                Delayed.Run(windup, Swing);
                return;
            }

            Vector3 to = context.Point;
            to = NavMesh.SamplePosition(to, out NavMeshHit hit, 3f, NavMesh.AllAreas) ? hit.position : caster.transform.position;
            float radius = m.Radius(landingRadius);
            Leap.Perform(caster, to, lungeSeconds, lungeHeight, () =>
            {
                if (caster == null || !caster.IsAlive) return;
                Vector3 center = caster.transform.position;
                SpellLook.Play(SpellLookKind.Explosion, m.damageType, caster, center, dir, radius, 0f);
                if (Watched(() => SpellArea.Circle(caster, center, radius, damage, m, effects)) > 0) AddHeat(caster, heat);
            });
        }

        static void AddHeat(Unit caster, int stacks)
        {
            if (stacks > 0 && caster.TryGetComponent(out KindledBlade blade)) blade.AddStacks(stacks);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m)
        {
            string hit = $"{DamageAt(rank) * m.damageMultiplier:0} {DamageWord(m)}";
            var parts = new List<string>
            {
                lunge ? $"dash up to {range:0.#}m, then {hit} within {m.Radius(landingRadius):0.#}m"
                : lineLength > 0f ? $"{hit} in a {m.Reach(lineLength):0.#}m line"
                : coneAngle >= 360f ? $"{hit} to everything within {m.Reach(reach):0.#}m"
                : $"{hit} in a {SpellArea.WithArc(coneAngle, m):0}° cone, {m.Reach(reach):0.#}m",
            };
            if (windup > 0f) parts.Add($"{windup:0.##}s wind-up");
            if (stunSeconds > 0f) parts.Add($"stuns for {m.Control(stunSeconds):0.##}s");
            if (rootSeconds > 0f) parts.Add($"roots for {m.Control(rootSeconds):0.##}s");
            if (executeFraction > 0f) parts.Add($"+{executeFraction * 100f:0}% of the target's missing health");
            if (heatStacks > 0) parts.Add($"+{heatStacks} Heat on hit");
            if (chillStacks > 0) parts.Add($"+{chillStacks} Chill (Permafrost; otherwise slows {slow * 100f:0}% for {m.Control(slowSeconds):0.##}s)");
            else if (slow > 0f) parts.Add($"slows {slow * 100f:0}% for {m.Control(slowSeconds):0.##}s");
            if (weaken > 0f) parts.Add($"enemies hit take {weaken * 100f:0}% more damage for {weakenSeconds:0.#}s");
            if (ValueAt(afflictByRank, rank) > 0f)
                parts.Add($"then {ValueAt(afflictByRank, rank) * m.damageMultiplier:0} over {afflictSeconds:0.#}s"
                          + (afflictStacks > 1 ? $", stacking {afflictStacks} times" : ""));
            if (m.burnFraction > 0f) parts.Add($"burns for {DamageAt(rank) * m.damageMultiplier * m.burnFraction:0} over {m.burnDuration:0.#}s");
            AddTypeEffect(parts, m);
            return string.Join(" · ", parts);
        }
    }
}
