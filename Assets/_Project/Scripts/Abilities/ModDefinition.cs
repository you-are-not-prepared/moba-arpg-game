using System.Collections.Generic;
using Moba.Items;
using UnityEngine;

namespace Moba.Abilities
{
    // A support mod, socketed into a spell slot (3 sockets per slot). Purely data: each field adds to the
    // SpellModifiers of the spell it's socketed with, if the spell suits it (Supports). The shop mods are built in
    // GameBuilder.Mods.cs (the first 30, game#49) and GameBuilder.Mods2.cs (content round 2, game#106).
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
        [Tooltip("The spell must do all of these (AbilityDefinition.Traits): cones, delayed areas, heals.")]
        public SpellTraits requiredTraits;
        [Tooltip("The spell must do none of these (Rebound: not on Seeker or Glaive).")]
        public SpellTraits excludedTraits;
        [Tooltip("The spell must do at least one of these (Cleansing: heals or shields).")]
        public SpellTraits anyTraits;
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

        [Header("Mods 31-60 (game#106)")]
        [Tooltip("Detonate: a projectile's first hit also blasts everything else within detonateRadius for this fraction.")]
        public float detonateFraction;
        public float detonateRadius = 2f;
        [Tooltip("Farshot: up to this much more damage the further the projectile has flown.")]
        public float farshotBonus;
        [Tooltip("Epicentre: enemies in the inner epicentreInner of the area take this much more.")]
        public float epicentreBonus;
        public float epicentreInner = 0.4f;
        [Tooltip("Primed: seconds added to a delayed area's warning.")]
        public float primedDelay;
        [Tooltip("Aftermath: the ground the area hit slows this much for aftermathSeconds.")]
        public float aftermathSlow;
        public float aftermathSeconds = 2f;
        [Tooltip("Wide Arc: degrees added to cones.")]
        public float coneAngleBonus;
        [Tooltip("Follow-through: the next attack within followThroughSeconds deals this fraction of the spell's hit.")]
        public float followThrough;
        public float followThroughSeconds = 3f;
        [Tooltip("Marking: hits on heroes reveal them to your team for this many seconds.")]
        public float markSeconds;
        [Tooltip("Culling: a hit leaving an enemy hero below this fraction of its max health kills it.")]
        public float cullBelow;
        [Tooltip("Mana Leech: hitting a hero gives back this fraction of your max mana, once per cast.")]
        public float manaLeech;
        [Tooltip("Shieldbreaker: 1 = hits deal double damage to shields.")]
        public float shieldBonus;
        [Tooltip("Hastening: allies healed, shielded or buffed move this much faster for allyHasteSeconds.")]
        public float allyHaste;
        public float allyHasteSeconds = 2f;
        [Tooltip("Overflow: healing past full becomes a shield, up to this fraction of the heal, for overflowSeconds.")]
        public float overflow;
        public float overflowSeconds = 3f;

        [Tooltip("Rebound: at its range a projectile flies back, hitting for this fraction.")]
        public float reboundFraction;
        [Tooltip("Guided: projectiles turn toward the nearest enemy ahead, up to this many degrees a second.")]
        public float guideDegrees;
        [Tooltip("Relentless: a kill by the spell gives back this share of its cooldown (enemy hero / anything else).")]
        public float relentlessHero;
        public float relentlessOther;
        [Tooltip("Withering: hits wither for this long, leaving witherTaken of heals and shields.")]
        public float witherSeconds;
        public float witherTaken = 0.7f;
        [Tooltip("Contagion: an enemy hit that dies with your damage over time passes it on within this range.")]
        public float contagionRange;
        [Tooltip("Nimble: the share of movement speed kept while channelling or holding.")]
        public float channelMove;
        [Tooltip("Quickdraw: channels, aims and charges take this much less time.")]
        public float channelSpeed;
        [Tooltip("Focused: crowd control can't cancel the channel or hold; focusedReduction less damage taken meanwhile.")]
        public bool focused;
        public float focusedReduction;

        [Tooltip("Rigged: the area lies hidden as a trap this long, until an enemy hero steps on it.")]
        public float rigSeconds;
        [Tooltip("Pinning: hits on an enemy already slowed root it this long, once per enemy every pinEvery.")]
        public float pinSeconds;
        public float pinEvery = 5f;
        [Tooltip("Exploit: bonus damage to enemies under crowd control (not slows).")]
        public float exploitBonus;
        [Tooltip("Binding: the spell's crowd control lasts this much longer.")]
        public float controlBonus;
        [Tooltip("Shred: hits take this much of a hero's resistance to the hit's type (0.1 = 10 points), twice at most.")]
        public float shred;
        public float shredSeconds = 4f;
        [Tooltip("Unstoppable while the spell moves the caster, and this long after.")]
        public float unstoppableAfter;
        [Tooltip("Return: casting again within this long snaps the caster back.")]
        public float returnSeconds;
        [Tooltip("Twin: the spell holds this many charges (cooldownBonus sets how much slower they recharge).")]
        public int twinCharges;
        [Tooltip("Cleansing: allies healed or shielded lose slows, roots, Chill and damage over time.")]
        public bool lightCleanse;

        public override string KindLabel => "Mod";

        public bool Supports(AbilityDefinition spell)
        {
            if (spell == null) return false;
            if ((spell.tags & requiredTags) != requiredTags || (spell.tags & excludedTags) != 0) return false;
            if ((spell.Traits & requiredTraits) != requiredTraits || (spell.Traits & excludedTraits) != 0) return false;
            if (anyTraits != SpellTraits.None && (spell.Traits & anyTraits) == 0) return false;
            if (twinCharges > 0 && spell.charges > 1) return false;
            if (requiresDamage && !spell.DealsDamage) return false;
            if (requiresPointTarget && spell.targeting != AbilityTargeting.Point) return false;
            if (NeedsDirectHits && !spell.DealsDirectHits) return false;
            return true;
        }

        // Effects that only happen through SpellHit, so they'd do nothing (or happen every tick) on periodic damage.
        public bool NeedsDirectHits =>
            requiresDirectHits || lowHealthBonus != 0f || highHealthBonus != 0f || heroBonus != 0f || nonHeroBonus != 0f ||
            typeEffectBonus != 0f || noTypeEffect || knockback != 0f || hitSlow > 0f || hitStun > 0f || hitWeaken > 0f ||
            bleedFraction > 0f || lifesteal > 0f || sweepFraction > 0f || detonateFraction > 0f || farshotBonus > 0f ||
            epicentreBonus > 0f || aftermathSlow > 0f || followThrough > 0f || markSeconds > 0f || cullBelow > 0f ||
            manaLeech > 0f || shieldBonus > 0f || relentlessHero > 0f || relentlessOther > 0f || witherSeconds > 0f ||
            contagionRange > 0f || pinSeconds > 0f || exploitBonus > 0f || shred > 0f;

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

            if (detonateFraction > 0f)
            {
                m.detonateFraction += detonateFraction;
                m.detonateRadius = Mathf.Max(m.detonateRadius, detonateRadius);
            }
            m.farshotBonus += farshotBonus;
            if (epicentreBonus > 0f)
            {
                m.epicentreBonus += epicentreBonus;
                m.epicentreInner = Mathf.Max(m.epicentreInner, epicentreInner);
            }
            m.primedDelay += primedDelay;
            if (aftermathSlow > 0f)
            {
                m.aftermathSlow = Mathf.Max(m.aftermathSlow, aftermathSlow);
                m.aftermathSeconds = Mathf.Max(m.aftermathSeconds, aftermathSeconds);
            }
            m.coneAngleBonus += coneAngleBonus;
            if (followThrough > 0f)
            {
                m.followThrough += followThrough;
                m.followThroughSeconds = Mathf.Max(m.followThroughSeconds, followThroughSeconds);
            }
            m.markSeconds = Mathf.Max(m.markSeconds, markSeconds);
            m.cullBelow = Mathf.Max(m.cullBelow, cullBelow);
            m.manaLeech += manaLeech;
            m.shieldBonus += shieldBonus;
            if (allyHaste > 0f)
            {
                m.allyHaste += allyHaste;
                m.allyHasteSeconds = Mathf.Max(m.allyHasteSeconds, allyHasteSeconds);
            }
            if (overflow > 0f)
            {
                m.overflow += overflow;
                m.overflowSeconds = Mathf.Max(m.overflowSeconds, overflowSeconds);
            }
            m.reboundFraction = Mathf.Max(m.reboundFraction, reboundFraction);
            m.guideDegrees = Mathf.Max(m.guideDegrees, guideDegrees);
            m.relentlessHero = Mathf.Max(m.relentlessHero, relentlessHero);
            m.relentlessOther = Mathf.Max(m.relentlessOther, relentlessOther);
            if (witherSeconds > 0f)
            {
                m.witherSeconds = Mathf.Max(m.witherSeconds, witherSeconds);
                m.witherTaken = m.witherTaken > 0f ? Mathf.Min(m.witherTaken, witherTaken) : witherTaken;
            }
            m.contagionRange = Mathf.Max(m.contagionRange, contagionRange);
            m.channelMove = Mathf.Max(m.channelMove, channelMove);
            m.channelSpeed += channelSpeed;
            m.focused |= focused;
            m.focusedReduction = Mathf.Max(m.focusedReduction, focusedReduction);
            m.rigSeconds = Mathf.Max(m.rigSeconds, rigSeconds);
            if (pinSeconds > 0f)
            {
                m.pinSeconds = Mathf.Max(m.pinSeconds, pinSeconds);
                m.pinEvery = Mathf.Max(m.pinEvery, pinEvery);
            }
            m.exploitBonus += exploitBonus;
            m.controlBonus += controlBonus;
            if (shred > 0f)
            {
                m.shred = Mathf.Max(m.shred, shred);
                m.shredSeconds = Mathf.Max(m.shredSeconds, shredSeconds);
            }
            m.unstoppableAfter = Mathf.Max(m.unstoppableAfter, unstoppableAfter);
            m.returnSeconds = Mathf.Max(m.returnSeconds, returnSeconds);
            m.lightCleanse |= lightCleanse;
        }

        // Every effect field back to "does nothing" (GameBuilder sets only what a mod uses).
        public void ResetEffects()
        {
            requiredTags = SpellTags.None;
            excludedTags = SpellTags.None;
            requiresDamage = false;
            requiresPointTarget = false;
            requiresDirectHits = false;
            requiredTraits = SpellTraits.None;
            excludedTraits = SpellTraits.None;
            anyTraits = SpellTraits.None;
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
            detonateFraction = 0f;
            detonateRadius = 2f;
            farshotBonus = 0f;
            epicentreBonus = 0f;
            epicentreInner = 0.4f;
            primedDelay = 0f;
            aftermathSlow = 0f;
            aftermathSeconds = 2f;
            coneAngleBonus = 0f;
            followThrough = 0f;
            followThroughSeconds = 3f;
            markSeconds = cullBelow = manaLeech = shieldBonus = 0f;
            allyHaste = 0f;
            allyHasteSeconds = 2f;
            overflow = 0f;
            overflowSeconds = 3f;
            reboundFraction = guideDegrees = relentlessHero = relentlessOther = 0f;
            witherSeconds = 0f;
            witherTaken = 0.7f;
            contagionRange = channelMove = channelSpeed = focusedReduction = 0f;
            focused = false;
            rigSeconds = pinSeconds = exploitBonus = controlBonus = shred = unstoppableAfter = returnSeconds = 0f;
            pinEvery = 5f;
            shredSeconds = 4f;
            twinCharges = 0;
            lightCleanse = false;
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
                if (detonateFraction > 0f) parts.Add($"A projectile's first hit also blasts everything else within {detonateRadius:0.#}m for {Pct(detonateFraction)} (not with Pierce)");
                if (farshotBonus > 0f) parts.Add($"Up to {More(farshotBonus)} the further the projectile has flown (full at its range)");
                if (epicentreBonus > 0f) parts.Add($"{More(epicentreBonus)} to enemies in the inner {Pct(epicentreInner)} of the area");
                if (primedDelay > 0f) parts.Add($"Lands {primedDelay:0.#}s later");
                if (aftermathSlow > 0f) parts.Add($"The ground it hit slows enemies {Pct(aftermathSlow)} for {aftermathSeconds:0.#}s");
                if (coneAngleBonus > 0f) parts.Add($"Cones {coneAngleBonus:0}° wider");
                if (followThrough > 0f) parts.Add($"Your next attack within {followThroughSeconds:0.#}s deals {Pct(followThrough)} of the spell's hit as bonus damage of its type");
                if (markSeconds > 0f) parts.Add($"Hits on heroes reveal them to your team for {markSeconds:0.#}s");
                if (cullBelow > 0f) parts.Add($"A hit that leaves an enemy hero below {Pct(cullBelow)} health kills it");
                if (manaLeech > 0f) parts.Add($"Hitting a hero gives back {Pct(manaLeech)} of your max mana (once per cast)");
                if (shieldBonus > 0f) parts.Add(Mathf.Approximately(shieldBonus, 1f) ? "Hits deal double damage to shields" : $"Hits deal {Pct(shieldBonus)} more damage to shields");
                if (allyHaste > 0f) parts.Add($"Allies you heal, shield or buff move {Pct(allyHaste)} faster for {allyHasteSeconds:0.#}s");
                if (overflow > 0f) parts.Add($"Healing past full health becomes a shield (up to {Pct(overflow)} of the heal) for {overflowSeconds:0.#}s");
                if (reboundFraction > 0f) parts.Add($"At the end of its range a projectile flies back to you, hitting for {Pct(reboundFraction)} on the way");
                if (guideDegrees > 0f) parts.Add($"Projectiles curve toward the nearest enemy in front of them (up to {guideDegrees:0}° a second)");
                if (relentlessHero > 0f) parts.Add($"If the spell kills an enemy hero, {Pct(relentlessHero)} of its cooldown comes back ({Pct(relentlessOther)} for anything else)");
                if (witherSeconds > 0f) parts.Add($"Hits wither for {witherSeconds:0.#}s: {Pct(1f - witherTaken)} less from heals and shields");
                if (contagionRange > 0f) parts.Add($"An enemy that dies with your damage over time on it passes the rest to the nearest enemy within {contagionRange:0.#}m");
                if (channelMove > 0f) parts.Add($"You can move at {Pct(channelMove)} speed while channelling or holding");
                if (channelSpeed > 0f) parts.Add($"Channels, aims and charges {Pct(channelSpeed)} faster");
                if (focused) parts.Add($"Crowd control can't cancel the channel or hold, and you take {Pct(focusedReduction)} less damage meanwhile");
                if (rigSeconds > 0f) parts.Add($"The area lies hidden as a trap for {rigSeconds:0}s and goes off when an enemy hero steps on it (one per spell)");
                if (pinSeconds > 0f) parts.Add($"Hits on an enemy that is already slowed root it for {pinSeconds:0.##}s (once per enemy every {pinEvery:0.#}s)");
                if (exploitBonus > 0f) parts.Add($"{Pct(exploitBonus)} more damage to enemies under crowd control (not just slowed)");
                if (controlBonus > 0f) parts.Add($"The spell's crowd control lasts {Pct(controlBonus)} longer");
                if (shred > 0f) parts.Add($"Hits take {shred * 100f:0} off a hero's resistance to their damage type for {shredSeconds:0.#}s (twice at most)");
                if (unstoppableAfter > 0f) parts.Add($"You are Unstoppable while the spell moves you, and for {unstoppableAfter:0.#}s after");
                if (returnSeconds > 0f) parts.Add($"Cast again within {returnSeconds:0.#}s to snap back to where you cast it");
                if (twinCharges > 0) parts.Add($"The spell holds {twinCharges} charges, each recharging on its own");
                if (lightCleanse) parts.Add("Your heals and shields also remove slows, roots, Chill and damage over time");
                string text = string.Join(" · ", parts);
                return string.IsNullOrEmpty(worksWith) ? text : $"{text} · Works with {worksWith}";
            }
        }
    }
}
