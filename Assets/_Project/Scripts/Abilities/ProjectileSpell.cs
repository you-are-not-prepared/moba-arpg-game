using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // Fires projectile(s) toward the target point; each explodes on the first enemy it hits.
    // Mods add projectiles (fanned out), forks (two new projectiles from the hit target at a fixed angle),
    // more damage and burning. Shop spells add a wind-up (Lance), damage that grows with distance, roots (Snare),
    // damage over time (Blight), a pull (Hook) and healing allies it passes (Mending Wave).
    [CreateAssetMenu(menuName = "MOBA/Spells/Projectile Spell", fileName = "ProjectileSpell")]
    public class ProjectileSpell : AbilityDefinition
    {
        [Header("Damage")]
        public float baseDamage = 60f;
        public float damagePerRank = 25f;
        [Tooltip("Explosion radius on hit. 0 = damages only the unit hit.")]
        public float explosionRadius = 2.5f;
        [Tooltip("Keep flying through enemies, hitting each one once.")]
        public bool pierce;
        [Tooltip("Seconds each enemy hit is stunned. 0 = no stun.")]
        public float stunDuration;
        [Tooltip("Seconds added to the stun on a target the caster's team had marked before the hit (Skybreaker Arrow, Hunter's Mark).")]
        public float markedStunBonus;
        [Tooltip("0.4 = enemies hit move 40% slower for slowSeconds. 0 = no slow.")]
        [Range(0f, 0.9f)] public float slow;
        public float slowSeconds = 2f;
        [Tooltip("The first hit jumps to this many more enemies within 5m, for chainFraction of the damage each.")]
        public int chainJumps;
        public float chainFraction = 0.6f;
        public Material boltMaterial;
        [Tooltip("The first hit shortens the caster's other basic cooldowns by this many seconds.")]
        public float cooldownRefund;

        [Header("Shop spells")]
        [Tooltip("Seconds the caster stands still before it fires (it can't attack or cast meanwhile; a stun cancels it).")]
        public float windup;
        [Tooltip("Extra damage at full range: 0.4 = up to 40% more, growing with the distance flown.")]
        public float distanceBonus;
        [Tooltip("Per rank: seconds enemies hit are rooted (0 = none).")]
        public float[] rootByRank = { 0f };
        [Tooltip("Per rank: damage over time on enemies hit (Affliction), over afflictSeconds.")]
        public float[] afflictByRank = { 0f };
        public float afflictSeconds = 5f;
        [Tooltip("The damage over time jumps to the nearest enemy when its target dies.")]
        public bool afflictSpreads;
        [Tooltip("The first enemy hit is pulled to the caster.")]
        public bool pullToCaster;
        [Tooltip("Per rank: allied heroes the projectile passes are healed this much (0 = none).")]
        public float[] allyHealByRank = { 0f };

        // Hex deals none: it takes no damage mods.
        public override bool DealsDamage => baseDamage > 0f || damagePerRank > 0f || ValueAt(afflictByRank, 1) > 0f;

        public override SpellTraits Traits =>
            (ValueAt(allyHealByRank, 1) > 0f ? SpellTraits.Heals : SpellTraits.None)
            | (homingLoseRange > 0f ? SpellTraits.Homes : SpellTraits.None)
            | (returns ? SpellTraits.Returns : SpellTraits.None)
            | (ValueAt(afflictByRank, 1) > 0f ? SpellTraits.DamageOverTime : SpellTraits.None)
            | (stunDuration > 0f || slow > 0f || ValueAt(rootByRank, 1) > 0f || ValueAt(hexByRank, 1) > 0f ? SpellTraits.Controls : SpellTraits.None);
        [Tooltip("Seeker (Unit targeting): follows the target, hitting only it; lost past this distance from it (0 = off).")]
        public float homingLoseRange;
        [Tooltip("Glaive: flies back to the caster from its full distance, hitting everything again.")]
        public bool returns;
        [Tooltip("Hex, Leash: only enemy heroes are hit; creeps are passed through.")]
        public bool heroesOnly;
        [Tooltip("Hex: seconds the hero hit is hexed, by rank.")]
        public float[] hexByRank = { 0f };

        [Header("Projectile")]
        public float projectileSpeed = 18f;
        public float maxDistance = 14f;
        public float projectileSize = 0.6f;
        public float launchHeight = 1.2f;
        [Tooltip("Angle between neighbouring projectiles when firing more than one.")]
        public float spreadAngle = 15f;
        public Material projectileMaterial;
        public Material explosionMaterial;

        void Reset()
        {
            tags = SpellTags.Projectile | SpellTags.AreaOfEffect;
            targeting = AbilityTargeting.Point;
            range = 0f;
        }

        public override float IndicatorRange => maxDistance;

        // How far it flies with the mods' range bonus (Velocity).
        float MaxDistance(in SpellModifiers m) => maxDistance * Mathf.Max(0.1f, 1f + m.projectileRangeBonus);

        public float DamageAt(int rank) => baseDamage + damagePerRank * (Mathf.Max(1, rank) - 1);

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            SpellModifiers m = context.Modifiers;
            int rank = context.Rank;

            Vector3 dir = context.Point - caster.transform.position;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : caster.transform.forward;

            System.Action<Unit> onHit = DirectHitCallback(context);
            Unit target = context.Target;
            if (windup <= 0f)
            {
                Fire(caster, m, rank, dir, onHit, context.Target);
                return;
            }
            // Wind-up: the path flashes, then it fires unless the caster was stunned or died meanwhile.
            Channel.Begin(caster, windup);
            SpellLook.Play(SpellLookKind.Line, m.damageType, caster, caster.transform.position, dir * MaxDistance(m), 0.25f, 0f);
            Delayed.Run(windup, () =>
            {
                if (caster != null && caster.IsAlive && !Stun.IsStunned(caster)) Fire(caster, m, rank, dir, onHit, target);
            });
        }

        // A spell's own reaction to what this cast's projectiles hit (Storm Hammer's recast), or null.
        protected virtual System.Action<Unit> DirectHitCallback(in AbilityCastContext context) => null;

        protected void Fire(Unit caster, SpellModifiers m, int rank, Vector3 dir, System.Action<Unit> onHit, Unit target = null)
        {
            float damage = DamageAt(rank) * m.damageMultiplier;
            var payload = new SpellProjectile.Payload
            {
                Caster = caster,
                OnDirectHit = onHit,
                Team = caster.team,
                Damage = damage,
                DamageType = m.damageType,
                ExplosionRadius = explosionRadius,
                BurnDps = m.burnFraction > 0f && m.burnDuration > 0f ? damage * m.burnFraction / m.burnDuration : 0f,
                BurnDuration = m.burnDuration,
                ForksRemaining = m.forkCount,
                ForkAngle = m.forkAngle,
                Pierce = pierce || m.pierce,
                StunDuration = stunDuration > 0f ? stunDuration + HeroAscension.StunBonusOf(caster) : 0f,
                MarkedStunBonus = stunDuration > 0f ? markedStunBonus : 0f,
                Slow = slow,
                SlowSeconds = slowSeconds,
                CooldownRefund = cooldownRefund,
                ChainJumps = chainJumps + m.chainJumps,
                ChainFraction = chainJumps > 0 ? chainFraction : m.chainFraction,
                ChainRange = m.chainRange > 0f ? m.chainRange : 5f,
                BoltMaterial = boltMaterial,
                Speed = projectileSpeed * Mathf.Max(0.1f, 1f + m.projectileSpeedBonus),
                MaxDistance = MaxDistance(m),
                Size = projectileSize * Mathf.Max(0.1f, 1f + m.projectileSizeBonus),
                Height = launchHeight,
                ProjectileMaterial = projectileMaterial,
                ExplosionMaterial = explosionMaterial,
                Look = adaptive ? m.damageType : DamageType.None,
                DistanceBonus = distanceBonus,
                Root = ValueAt(rootByRank, rank),
                AfflictTotal = m.Duration(ValueAt(afflictByRank, rank) * m.damageMultiplier),
                AfflictSeconds = m.Duration(afflictSeconds),
                AfflictSpreads = afflictSpreads,
                AfflictKey = name,
                PullToCaster = pullToCaster,
                AllyHeal = m.Heal(ValueAt(allyHealByRank, rank)),
                TypeEffects = m.typeEffects,
                Mods = m,
                Homing = homingLoseRange > 0f ? target : null,
                HomingLoseRange = homingLoseRange,
                Returns = returns,
                HeroesOnly = heroesOnly,
                Hex = ValueAt(hexByRank, rank),
            };

            if (caster.TryGetComponent(out StaticCharge charge) && charge.NextIsCharged)
            {
                payload.ChainJumps += charge.jumps;
                payload.ChainFraction = charge.fraction;
                payload.ChainRange = charge.range;
                payload.BoltMaterial = charge.boltMaterial;
            }

            Vector3 origin = caster.transform.position + dir * (caster.radius + 0.3f);
            int count = 1 + Mathf.Max(0, m.extraProjectiles);
            for (int i = 0; i < count; i++)
            {
                float angle = (i - (count - 1) * 0.5f) * spreadAngle;
                SpellProjectile.Launch(origin, Quaternion.Euler(0f, angle, 0f) * dir, payload, ignore: null);
            }
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m)
        {
            float damage = DamageAt(rank) * m.damageMultiplier;
            var parts = new List<string>();
            if (damage > 0f)
                parts.Add(explosionRadius > 0f
                    ? $"{damage:0} {DamageWord(m)} in a {explosionRadius:0.#}m explosion"
                    : $"{damage:0} {DamageWord(m)}");
            if (homingLoseRange > 0f) parts.Add($"follows the target until it hits (lost past {homingLoseRange:0}m or out of sight)");
            if (returns) parts.Add("comes back to you, hitting everything again");
            if (heroesOnly) parts.Add("passes through creeps to the first enemy hero");
            if (ValueAt(hexByRank, rank) > 0f) parts.Add($"hexes for {m.Control(ValueAt(hexByRank, rank)):0.##}s: no attacks or spells, {Moba.Hex.Slow * 100f:0}% slower");
            int count = 1 + Mathf.Max(0, m.extraProjectiles);
            if (count > 1) parts.Add($"{count} projectiles");
            if (pierce || m.pierce) parts.Add("pierces");
            if (m.chainJumps > 0) parts.Add($"the first hit jumps to {m.chainJumps} more {(m.chainJumps == 1 ? "enemy" : "enemies")} for {m.chainFraction * 100f:0}%");
            if (m.projectileSpeedBonus != 0f) parts.Add($"{m.projectileSpeedBonus * 100f:+0;-0}% projectile speed");
            if (m.projectileRangeBonus != 0f) parts.Add($"flies {MaxDistance(m):0.#}m");
            if (stunDuration > 0f) parts.Add($"stuns for {m.Control(stunDuration):0.##}s" + (markedStunBonus > 0f ? $" ({m.Control(stunDuration + markedStunBonus):0.##}s on a marked hero)" : ""));
            if (slow > 0f) parts.Add($"slows {slow * 100f:0}% for {m.Control(slowSeconds):0.##}s");
            if (chainJumps > 0) parts.Add($"jumps to {chainJumps} more {(chainJumps == 1 ? "enemy" : "enemies")} for {chainFraction * 100f:0}%");
            if (cooldownRefund > 0f) parts.Add($"a hit shortens your other cooldowns by {cooldownRefund:0.#}s");
            if (m.forkCount > 0) parts.Add(m.forkCount == 1 ? "forks once" : $"forks {m.forkCount} times");
            if (m.burnFraction > 0f) parts.Add($"burns for {damage * m.burnFraction:0} over {m.burnDuration:0.#}s");
            if (windup > 0f) parts.Add($"{windup:0.##}s wind-up");
            if (distanceBonus > 0f) parts.Add($"up to +{distanceBonus * 100f:0}% damage at full range ({maxDistance:0.#}m)");
            if (ValueAt(rootByRank, rank) > 0f) parts.Add($"roots for {m.Control(ValueAt(rootByRank, rank)):0.##}s");
            if (ValueAt(afflictByRank, rank) > 0f)
                parts.Add($"then {m.Duration(ValueAt(afflictByRank, rank) * m.damageMultiplier):0} over {m.Duration(afflictSeconds):0.#}s"
                          + (afflictSpreads ? ", jumping to a nearby enemy if the target dies" : ""));
            if (pullToCaster) parts.Add("pulls the first enemy hit to you");
            if (ValueAt(allyHealByRank, rank) > 0f) parts.Add($"heals allied heroes it passes for {m.Heal(ValueAt(allyHealByRank, rank)):0}");
            AddTypeEffect(parts, m);
            return string.Join(" · ", parts);
        }
    }
}
