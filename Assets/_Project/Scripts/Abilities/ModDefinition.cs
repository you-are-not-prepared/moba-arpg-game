using System.Collections.Generic;
using Moba.Items;
using UnityEngine;

namespace Moba.Abilities
{
    // A support mod, socketed into a spell slot (3 sockets per slot). Purely data: each field adds to the
    // SpellModifiers of the spell it's socketed with, if the spell suits it (Supports). The 30 shop mods are built in
    // GameBuilder.Mods.cs (game#49).
    [CreateAssetMenu(menuName = "MOBA/Mod", fileName = "Mod")]
    public class ModDefinition : InventoryItem
    {
        [Header("Which spells")]
        [Tooltip("The spell must have all of these tags.")]
        public SpellTags requiredTags;
        [Tooltip("The spell must have none of these tags.")]
        public SpellTags excludedTags;
        [Tooltip("Only spells that deal damage (AbilityDefinition.DealsDamage).")]
        public bool requiresDamage;
        [Tooltip("Only spells cast at a point on the ground.")]
        public bool requiresPointTarget;
        [Tooltip("Only spells that deal direct hits (not zones, auras or storm clouds). Mods with on-hit effects or " +
                 "target bonuses need this anyway (NeedsDirectHits).")]
        public bool requiresDirectHits;
        [Tooltip("Shown in the tooltip: which spells it works with.")]
        public string worksWith;

        [Header("Projectiles")]
        public int extraProjectiles;
        [Tooltip("Times a projectile splits in two when it hits a target.")]
        public int forkCount;
        [Tooltip("Fork projectiles leave the target at ± this angle from the incoming direction.")]
        public float forkAngle = 30f;
        public bool pierce;
        [Tooltip("The first hit jumps to this many more enemies within chainRange, for chainFraction each.")]
        public int chainJumps;
        public float chainFraction = 0.5f;
        public float chainRange = 5f;
        [Tooltip("0.4 = 40% faster.")]
        public float projectileSpeedBonus;
        [Tooltip("0.25 = flies 25% further.")]
        public float projectileRangeBonus;
        [Tooltip("0.5 = 50% bigger.")]
        public float projectileSizeBonus;

        [Header("Area and reach")]
        [Tooltip("Multiplies circles, cones and lines (1.3 = 30% bigger).")]
        public float radiusMultiplier = 1f;
        [Tooltip("Metres added to melee reach.")]
        public float reachBonus;
        [Tooltip("Seconds until the spell happens again (0 = no echo), for echoFraction of its damage.")]
        public float echoDelay;
        public float echoFraction = 0.5f;
        [Tooltip("Hits push enemies this far from the centre (negative: pull toward it).")]
        public float knockback;

        [Header("Damage")]
        [Tooltip("Multiplies hit damage (1.3 = 30% more).")]
        public float damageMultiplier = 1f;
        [Tooltip("0.4 = 40% more against targets below lowHealthBelow of their health.")]
        public float lowHealthBonus;
        public float lowHealthBelow = 0.35f;
        [Tooltip("0.35 = 35% more against targets above highHealthAbove of their health.")]
        public float highHealthBonus;
        public float highHealthAbove = 0.9f;
        [Tooltip("More (or less, negative) damage against heroes.")]
        public float heroBonus;
        [Tooltip("More (or less, negative) damage against everything but heroes.")]
        public float nonHeroBonus;
        [Tooltip("1 = the damage type's effect is twice as strong.")]
        public float typeEffectBonus;
        [Tooltip("The spell loses its damage type's effect.")]
        public bool noTypeEffect;
        [Tooltip("Burn damage as a fraction of hit damage, dealt over burnDuration.")]
        public float burnFraction;
        public float burnDuration = 3f;

        [Header("On hit (direct hits)")]
        public float hitSlow;
        public float hitSlowSeconds = 1.5f;
        public float hitStun;
        public float hitWeaken;
        public float hitWeakenSeconds = 3f;
        [Tooltip("Physical bleed: this fraction of the hit over bleedSeconds.")]
        public float bleedFraction;
        public float bleedSeconds = 4f;
        [Tooltip("Heals the caster for this fraction of the hit.")]
        public float lifesteal;
        [Tooltip("Other enemies within sweepRadius of the target take this fraction of the hit.")]
        public float sweepFraction;
        public float sweepRadius = 2f;

        [Header("Costs")]
        [Tooltip("0.3 = 30% longer cooldown; -0.2 = 20% shorter.")]
        public float cooldownBonus;
        [Tooltip("-0.35 = 35% less mana.")]
        public float manaBonus;

        [Header("After the cast")]
        [Tooltip("0.25 = 25% faster, fading out over afterCastMoveSeconds.")]
        public float afterCastMoveSpeed;
        public float afterCastMoveSeconds = 2f;
        [Tooltip("0.25 = the caster takes 25% less damage for afterCastSeconds.")]
        public float afterCastDamageReduction;
        public float afterCastSeconds = 2f;

        [Header("Duration and allies")]
        [Tooltip("0.4 = zones, damage over time, buffs, shields, stealth and taunts last 40% longer.")]
        public float durationBonus;
        [Tooltip("0.3 = heals and shields 30% stronger.")]
        public float healBonus;
        [Tooltip("Allies healed or shielded take this much less damage for allyDamageReductionSeconds.")]
        public float allyDamageReduction;
        public float allyDamageReductionSeconds = 3f;

        public override string KindLabel => "Mod";

        public bool Supports(AbilityDefinition spell)
        {
            if (spell == null) return false;
            if ((spell.tags & requiredTags) != requiredTags || (spell.tags & excludedTags) != 0) return false;
            if (requiresDamage && !spell.DealsDamage) return false;
            if (requiresPointTarget && spell.targeting != AbilityTargeting.Point) return false;
            if (NeedsDirectHits && !spell.DealsDirectHits) return false;
            return true;
        }

        // Effects that only happen through SpellHit, so they'd do nothing (or happen every tick) on periodic damage.
        public bool NeedsDirectHits =>
            requiresDirectHits || lowHealthBonus != 0f || highHealthBonus != 0f || heroBonus != 0f || nonHeroBonus != 0f ||
            typeEffectBonus != 0f || noTypeEffect || knockback != 0f || hitSlow > 0f || hitStun > 0f || hitWeaken > 0f ||
            bleedFraction > 0f || lifesteal > 0f || sweepFraction > 0f;

        public void Apply(ref SpellModifiers m)
        {
            m.extraProjectiles += extraProjectiles;
            if (forkCount > 0)
            {
                m.forkCount += forkCount;
                m.forkAngle = forkAngle;
            }
            m.pierce |= pierce;
            if (chainJumps > 0)
            {
                m.chainJumps += chainJumps;
                m.chainFraction = chainFraction;
                m.chainRange = chainRange;
            }
            m.projectileSpeedBonus += projectileSpeedBonus;
            m.projectileRangeBonus += projectileRangeBonus;
            m.projectileSizeBonus += projectileSizeBonus;

            m.radiusMultiplier *= radiusMultiplier;
            m.reachBonus += reachBonus;
            if (echoDelay > 0f)
            {
                m.echoDelay = echoDelay;
                m.echoFraction = echoFraction;
            }
            m.knockback += knockback;

            m.damageMultiplier *= damageMultiplier;
            if (lowHealthBonus > 0f)
            {
                m.lowHealthBonus += lowHealthBonus;
                m.lowHealthBelow = lowHealthBelow;
            }
            if (highHealthBonus > 0f)
            {
                m.highHealthBonus += highHealthBonus;
                m.highHealthAbove = highHealthAbove;
            }
            m.heroBonus += heroBonus;
            m.nonHeroBonus += nonHeroBonus;
            m.typeEffectBonus += typeEffectBonus;
            if (noTypeEffect) m.typeEffects = false;
            if (burnFraction > 0f)
            {
                m.burnFraction += burnFraction;
                m.burnDuration = Mathf.Max(m.burnDuration, burnDuration);
            }

            if (hitSlow > 0f)
            {
                m.hitSlow = Mathf.Max(m.hitSlow, hitSlow);
                m.hitSlowSeconds = Mathf.Max(m.hitSlowSeconds, hitSlowSeconds);
            }
            m.hitStun = Mathf.Max(m.hitStun, hitStun);
            if (hitWeaken > 0f)
            {
                m.hitWeaken = Mathf.Max(m.hitWeaken, hitWeaken);
                m.hitWeakenSeconds = Mathf.Max(m.hitWeakenSeconds, hitWeakenSeconds);
            }
            if (bleedFraction > 0f)
            {
                m.bleedFraction += bleedFraction;
                m.bleedSeconds = Mathf.Max(m.bleedSeconds, bleedSeconds);
            }
            m.lifesteal += lifesteal;
            if (sweepFraction > 0f)
            {
                m.sweepFraction += sweepFraction;
                m.sweepRadius = Mathf.Max(m.sweepRadius, sweepRadius);
            }

            m.cooldownBonus += cooldownBonus;
            m.manaBonus += manaBonus;

            if (afterCastMoveSpeed > 0f)
            {
                m.afterCastMoveSpeed += afterCastMoveSpeed;
                m.afterCastMoveSeconds = Mathf.Max(m.afterCastMoveSeconds, afterCastMoveSeconds);
            }
            if (afterCastDamageReduction > 0f)
            {
                m.afterCastDamageReduction += afterCastDamageReduction;
                m.afterCastSeconds = Mathf.Max(m.afterCastSeconds, afterCastSeconds);
            }

            m.durationBonus += durationBonus;
            m.healBonus += healBonus;
            if (allyDamageReduction > 0f)
            {
                m.allyDamageReduction += allyDamageReduction;
                m.allyDamageReductionSeconds = Mathf.Max(m.allyDamageReductionSeconds, allyDamageReductionSeconds);
            }
        }

        // Every effect field back to "does nothing" (GameBuilder sets only what a mod uses).
        public void ResetEffects()
        {
            requiredTags = SpellTags.None;
            excludedTags = SpellTags.None;
            requiresDamage = false;
            requiresPointTarget = false;
            requiresDirectHits = false;
            worksWith = "";
            extraProjectiles = 0;
            forkCount = 0;
            forkAngle = 30f;
            pierce = false;
            chainJumps = 0;
            chainFraction = 0.5f;
            chainRange = 5f;
            projectileSpeedBonus = projectileRangeBonus = projectileSizeBonus = 0f;
            radiusMultiplier = 1f;
            reachBonus = 0f;
            echoDelay = 0f;
            echoFraction = 0.5f;
            knockback = 0f;
            damageMultiplier = 1f;
            lowHealthBonus = 0f;
            lowHealthBelow = 0.35f;
            highHealthBonus = 0f;
            highHealthAbove = 0.9f;
            heroBonus = nonHeroBonus = typeEffectBonus = 0f;
            noTypeEffect = false;
            burnFraction = 0f;
            burnDuration = 3f;
            hitSlow = 0f;
            hitSlowSeconds = 1.5f;
            hitStun = 0f;
            hitWeaken = 0f;
            hitWeakenSeconds = 3f;
            bleedFraction = 0f;
            bleedSeconds = 4f;
            lifesteal = 0f;
            sweepFraction = 0f;
            sweepRadius = 2f;
            cooldownBonus = manaBonus = 0f;
            afterCastMoveSpeed = 0f;
            afterCastMoveSeconds = 2f;
            afterCastDamageReduction = 0f;
            afterCastSeconds = 2f;
            durationBonus = healBonus = 0f;
            allyDamageReduction = 0f;
            allyDamageReductionSeconds = 3f;
        }

        static string Pct(float fraction) => $"{fraction * 100f:0}%";

        static string More(float fraction, string what = "damage") =>
            fraction >= 0f ? $"{Pct(fraction)} more {what}" : $"{Pct(-fraction)} less {what}";

        public override string StatsText
        {
            get
            {
                var parts = new List<string>();
                if (extraProjectiles > 0) parts.Add($"+{extraProjectiles} projectiles");
                if (forkCount > 0) parts.Add(forkCount == 1 ? $"Projectiles split in two on hit (±{forkAngle:0}°)" : $"Forks {forkCount} times on hit");
                if (pierce) parts.Add("Projectiles pass through enemies");
                if (chainJumps > 0) parts.Add($"The first hit jumps to {chainJumps} more {(chainJumps == 1 ? "enemy" : "enemies")} within {chainRange:0.#}m for {Pct(chainFraction)}");
                if (projectileSpeedBonus != 0f) parts.Add(projectileSpeedBonus > 0f ? $"Projectiles {Pct(projectileSpeedBonus)} faster" : $"Projectiles {Pct(-projectileSpeedBonus)} slower");
                if (projectileRangeBonus > 0f) parts.Add($"Projectiles fly {Pct(projectileRangeBonus)} further");
                if (projectileSizeBonus > 0f) parts.Add($"Projectiles {Pct(projectileSizeBonus)} bigger");
                if (!Mathf.Approximately(radiusMultiplier, 1f)) parts.Add(radiusMultiplier > 1f ? $"{Pct(radiusMultiplier - 1f)} bigger area" : $"{Pct(1f - radiusMultiplier)} smaller area");
                if (reachBonus > 0f) parts.Add($"+{reachBonus:0.#}m reach");
                if (echoDelay > 0f) parts.Add($"Happens again {echoDelay:0.#}s later at the same spot, for {Pct(echoFraction)}");
                if (knockback > 0f) parts.Add($"Hits push enemies {knockback:0.#}m away from the centre");
                if (knockback < 0f) parts.Add($"Hits pull enemies {-knockback:0.#}m toward the centre");
                if (!Mathf.Approximately(damageMultiplier, 1f)) parts.Add(More(damageMultiplier - 1f));
                if (lowHealthBonus > 0f) parts.Add($"{More(lowHealthBonus)} to targets below {Pct(lowHealthBelow)} health");
                if (highHealthBonus > 0f) parts.Add($"{More(highHealthBonus)} to targets above {Pct(highHealthAbove)} health");
                if (heroBonus != 0f) parts.Add($"{More(heroBonus)} to heroes");
                if (nonHeroBonus != 0f) parts.Add($"{More(nonHeroBonus)} to everything else");
                if (typeEffectBonus > 0f) parts.Add(Mathf.Approximately(typeEffectBonus, 1f) ? "Your damage type's effect is twice as strong" : $"Your damage type's effect is {Pct(typeEffectBonus)} stronger");
                if (noTypeEffect) parts.Add("No damage type effect");
                if (burnFraction > 0f) parts.Add($"Burns for {Pct(burnFraction)} of hit damage over {burnDuration:0.#}s");
                if (hitSlow > 0f) parts.Add($"Hits slow {Pct(hitSlow)} for {hitSlowSeconds:0.#}s");
                if (hitStun > 0f) parts.Add($"Hits stun for {hitStun:0.##}s");
                if (hitWeaken > 0f) parts.Add($"Hits make enemies take {Pct(hitWeaken)} more damage for {hitWeakenSeconds:0.#}s");
                if (bleedFraction > 0f) parts.Add($"Hits bleed for {Pct(bleedFraction)} of the damage over {bleedSeconds:0.#}s");
                if (lifesteal > 0f) parts.Add($"Hits heal you for {Pct(lifesteal)} of the damage");
                if (sweepFraction > 0f) parts.Add($"Other enemies within {sweepRadius:0.#}m of the target take {Pct(sweepFraction)}");
                if (cooldownBonus != 0f) parts.Add(cooldownBonus > 0f ? $"{Pct(cooldownBonus)} longer cooldown" : $"{Pct(-cooldownBonus)} shorter cooldown");
                if (manaBonus != 0f) parts.Add(manaBonus < 0f ? $"{Pct(-manaBonus)} less mana" : $"{Pct(manaBonus)} more mana");
                if (afterCastMoveSpeed > 0f) parts.Add($"After casting, {Pct(afterCastMoveSpeed)} more movement speed, fading over {afterCastMoveSeconds:0.#}s");
                if (afterCastDamageReduction > 0f) parts.Add($"After casting, you take {Pct(afterCastDamageReduction)} less damage for {afterCastSeconds:0.#}s");
                if (durationBonus > 0f) parts.Add($"Lasts {Pct(durationBonus)} longer");
                if (healBonus > 0f) parts.Add($"Heals and shields {Pct(healBonus)} stronger");
                if (allyDamageReduction > 0f) parts.Add($"Allies you heal or shield take {Pct(allyDamageReduction)} less damage for {allyDamageReductionSeconds:0.#}s");
                string text = string.Join(" · ", parts);
                return string.IsNullOrEmpty(worksWith) ? text : $"{text} · Works with {worksWith}";
            }
        }
    }
}
