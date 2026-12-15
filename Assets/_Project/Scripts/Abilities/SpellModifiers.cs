using System;

namespace Moba.Abilities
{
    // What a spell is. Mods require tags (e.g. Fork needs Projectile) to affect a spell.
    [Flags]
    public enum SpellTags
    {
        None = 0,
        Projectile = 1 << 0,
        AreaOfEffect = 1 << 1,
        // 1 << 2 was Fire: damage types replaced it (AbilityDefinition.damageType).
        Melee = 1 << 3,
        // Lasts a while: damage over time, zones, buffs.
        Duration = 1 << 4,
        // Moves the caster: dashes, teleports, stealth.
        Movement = 1 << 5,
        // Helps allies: heals, shields, buffs on others.
        Ally = 1 << 6,
        // Channelled or held (Barrage, Surge, Long Draw, Horizon Shot): Nimble, Quickdraw, Focused.
        Channel = 1 << 7,
    }

    // What a spell does, for mods that need more than tags (ModDefinition.requiredTraits; AbilityDefinition.Traits).
    [Flags]
    public enum SpellTraits
    {
        None = 0,
        // Hits a cone in front of the caster (Rend, Reap, Surge; Wide Arc).
        Cone = 1 << 0,
        // A circle that lands after a warning (the Burst spells; Primed).
        DelayedArea = 1 << 1,
        // Heals someone (Mending Wave, Lifeline, Soul Link; Overflow).
        Heals = 1 << 2,
        // Its area hits go through SpellArea or do the same (Epicentre, Aftermath).
        AreaHits = 1 << 3,
        // Its projectile follows a target (Seeker).
        Homes = 1 << 4,
        // Its projectile comes back on its own (Glaive).
        Returns = 1 << 5,
        // A kill already resets it (Reap).
        KillReset = 1 << 6,
        // Leaves damage over time of its own (Blight's curse, Rend's bleeds): Contagion.
        DamageOverTime = 1 << 7,
        // Shields allies (Ward).
        Shields = 1 << 8,
        // Puts crowd control on enemies: stuns, roots, slows, silences, taunts, hexes, fears, blinds (Binding).
        Controls = 1 << 9,
        // Moves the caster: dashes, leaps, teleports (Unstoppable, Return).
        Moves = 1 << 10,
        // Opens a recast of its own (Frostcut, Storm Hammer).
        Recasts = 1 << 11,
    }

    // Once-per-cast bookkeeping the cast's hits share (a class, so every copy of the modifiers points at the same one).
    public sealed class CastLedger
    {
        // Mana Leech already gave mana back.
        public bool ManaLeeched;
        // Follow-through: the biggest hit so far.
        public float BestHit;
        // Relentless: the share of the cooldown already given back.
        public float Refunded;
    }

    // The combined effect of the mods socketed with a spell, computed once per cast.
    public struct SpellModifiers
    {
        public int extraProjectiles;
        public int forkCount;
        public float forkAngle;
        // Multiplies hit damage (1 = unchanged).
        public float damageMultiplier;
        // Burn: total burn damage as a fraction of the hit damage, dealt over burnDuration seconds.
        public float burnFraction;
        public float burnDuration;
        // The spell's damage type for this caster (AbilityCaster.DamageTypeOf).
        public DamageType damageType;
        // Multiplies area spells' radius (1 = unchanged; ultimate talents).
        public float radiusMultiplier;
        // Direct hits get the damage type's effect (TypeEffects).
        public bool typeEffects;

        // ---------- Mods (game#49). Bonuses are fractions added up, so 0 = unchanged. ----------

        // Projectiles.
        public bool pierce;
        public int chainJumps;
        public float chainFraction;
        public float chainRange;
        public float projectileSpeedBonus;
        public float projectileRangeBonus;
        public float projectileSizeBonus;
        // Melee reach in metres (cones, slams, melee circles).
        public float reachBonus;
        // Echo: the spell happens again echoDelay seconds later for echoFraction of its damage.
        public float echoDelay;
        public float echoFraction;
        // Hits push enemies this far from the area's centre (negative: toward it).
        public float knockback;
        // Before the hit: more damage against some targets.
        public float lowHealthBonus;
        public float lowHealthBelow;
        public float highHealthBonus;
        public float highHealthAbove;
        public float heroBonus;
        public float nonHeroBonus;
        // The type effect's strength: 1 = twice as strong.
        public float typeEffectBonus;
        // After the hit (direct hits only).
        public float hitSlow;
        public float hitSlowSeconds;
        public float hitStun;
        public float hitWeaken;
        public float hitWeakenSeconds;
        public float bleedFraction;
        public float bleedSeconds;
        public float lifesteal;
        public float sweepFraction;
        public float sweepRadius;
        // Costs.
        public float cooldownBonus;
        public float manaBonus;
        // After the cast: movement speed (fading) and damage reduction for the caster.
        public float afterCastMoveSpeed;
        public float afterCastMoveSeconds;
        public float afterCastDamageReduction;
        public float afterCastSeconds;
        // Zones, damage over time, buffs, shields, stealth and taunts last longer.
        public float durationBonus;
        // Heals and shields; allies healed or shielded also take less damage for a while.
        public float healBonus;
        // Hero talents for Storm Orbs, Deploy Turret and Second Bloom (AbilityCaster, set by HeroAscension).
        public int extraOrbs;
        public float orbSecondsBonus;
        public int extraTurrets;
        public float turretSecondsBonus;
        public float turretDamageBonus;
        public float blessBonusSeconds;
        public float allyDamageReduction;
        public float allyDamageReductionSeconds;

        // ---------- Mods 31-60 (game#106) ----------

        // Detonate: a projectile's first hit also blasts everything else within detonateRadius for detonateFraction.
        public float detonateFraction;
        public float detonateRadius;
        // Farshot: up to this much more damage the further a projectile has flown (full at its range).
        public float farshotBonus;
        // Epicentre: enemies in the inner epicentreInner of an area take epicentreBonus more.
        public float epicentreBonus;
        public float epicentreInner;
        // Primed: a delayed area lands this many seconds later.
        public float primedDelay;
        // Aftermath: the ground an area hit slows enemies (aftermathSlow) for aftermathSeconds.
        public float aftermathSlow;
        public float aftermathSeconds;
        // Wide Arc: degrees added to cones.
        public float coneAngleBonus;
        // Follow-through: the next attack within followThroughSeconds deals this fraction of the spell's biggest hit.
        public float followThrough;
        public float followThroughSeconds;
        // Marking: hits on heroes reveal them to the caster's team for this many seconds.
        public float markSeconds;
        // Culling: a hit leaving an enemy hero below this fraction of its max health kills it.
        public float cullBelow;
        // Mana Leech: the first hit on a hero gives back this fraction of the caster's max mana.
        public float manaLeech;
        // Shieldbreaker: shields take this much more from the spell's hits (1 = double).
        public float shieldBonus;
        // Hastening: allies healed, shielded or buffed move this much faster for allyHasteSeconds.
        public float allyHaste;
        public float allyHasteSeconds;
        // Overflow: healing past full becomes a shield, up to this fraction of the heal, for overflowSeconds.
        public float overflow;
        public float overflowSeconds;
        // Shared by this cast's hits (Mana Leech, Follow-through, Relentless); null when no mod needs it.
        public CastLedger ledger;
        // Rebound: a projectile that reaches its range flies back, hitting for this fraction.
        public float reboundFraction;
        // Guided: projectiles turn toward the nearest enemy ahead, up to this many degrees a second.
        public float guideDegrees;
        // Relentless: a kill by the spell gives back this share of its cooldown (an enemy hero / anything else).
        public float relentlessHero;
        public float relentlessOther;
        // Withering: hits wither for this long, leaving witherTaken of heals and shields.
        public float witherSeconds;
        public float witherTaken;
        // Contagion: an enemy hit that dies with the caster's damage over time passes it on within this range.
        public float contagionRange;
        // Nimble: the share of movement speed kept while channelling (0 = stand still).
        public float channelMove;
        // Quickdraw: channels, aims and charges take this much less time.
        public float channelSpeed;
        // Focused: crowd control doesn't cancel the channel, and the caster takes focusedReduction less damage meanwhile.
        public bool focused;
        public float focusedReduction;
        // Rigged: the area lies hidden as a trap this long, and goes off when an enemy hero steps on it.
        public float rigSeconds;
        // Pinning: a hit on an already slowed enemy roots it this long, once per enemy every pinEvery.
        public float pinSeconds;
        public float pinEvery;
        // Exploit: bonus damage to enemies under crowd control (slows don't count).
        public float exploitBonus;
        // Binding: the spell's own crowd control lasts this much longer.
        public float controlBonus;
        // Shred: hits take this much of a hero's resistance to the hit's type for shredSeconds.
        public float shred;
        public float shredSeconds;
        // Unstoppable while the spell moves the caster, and this long after.
        public float unstoppableAfter;
        // Return: casting again within this long snaps the caster back to where the cast started.
        public float returnSeconds;
        // Cleansing: allies healed or shielded lose slows, roots, Chill and damage over time.
        public bool lightCleanse;
        // The slot the spell was cast from (Relentless refunds its cooldown).
        public int slot;

        public static SpellModifiers None => new() { damageMultiplier = 1f, radiusMultiplier = 1f };

        // `radius` with the area bonus applied.
        public readonly float Radius(float radius) => radius * (radiusMultiplier > 0f ? radiusMultiplier : 1f);

        // Melee reach: the area bonus, then the flat reach bonus.
        public readonly float Reach(float reach) => Radius(reach) + reachBonus;

        public readonly float Duration(float seconds) => seconds * (1f + durationBonus);

        public readonly float Heal(float amount) => amount * (1f + healBonus);

        // Whether a hit does anything besides damage because of mods (the hit helper's fast path).
        public readonly bool HasHitRiders =>
            hitSlow > 0f || hitStun > 0f || hitWeaken > 0f || bleedFraction > 0f || lifesteal > 0f || sweepFraction > 0f
            || knockback != 0f || followThrough > 0f || markSeconds > 0f || cullBelow > 0f || manaLeech > 0f
            || relentlessHero > 0f || relentlessOther > 0f || witherSeconds > 0f || contagionRange > 0f
            || pinSeconds > 0f || shred > 0f;

        public readonly bool NeedsLedger => manaLeech > 0f || followThrough > 0f || relentlessHero > 0f || relentlessOther > 0f;

        // How long the spell's crowd control lasts with Binding.
        public readonly float Control(float seconds) => seconds * (1f + controlBonus);

        // A channel's, aim's or charge's length with Quickdraw.
        public readonly float ChannelTime(float seconds) => seconds * UnityEngine.Mathf.Max(0.3f, 1f - channelSpeed);
    }
}
