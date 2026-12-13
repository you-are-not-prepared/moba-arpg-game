using Moba.Items;
using UnityEngine;

namespace Moba.Abilities
{
    public enum AbilityTargeting
    {
        [Tooltip("Casts immediately on key press (self-buffs, auras, etc.).")]
        Instant,
        [Tooltip("Left-click a ground position.")]
        Point,
        [Tooltip("Left-click a unit that passes the unit filter.")]
        Unit,
    }

    public enum UnitTargetFilter { Enemy, Ally, Any }

    // A spell: bought in the shop, then equipped in a Q/W/E/R slot. Create a subclass per spell type,
    // implement Execute, then make assets from it. Ranks, level gates and mod sockets belong to the slot
    // (see AbilityCaster); the spell provides per-rank numbers and behaviour.
    public abstract class AbilityDefinition : InventoryItem
    {
        public SpellTags tags;
        [Tooltip("The damage this spell deals. Hits on heroes get the elemental matchup and the target's resistance " +
                 "to it. None for spells that deal no damage.")]
        public DamageType damageType;
        [Tooltip("A blank-slate shop spell: it deals the caster's base damage type and takes the hero's look and colours " +
                 "(damageType is ignored).")]
        public bool adaptive;
        [Tooltip("Adaptive spells: the name per type, in DamageTypes.All order (Firebolt, Frostbolt...).")]
        public string[] typeNames = new string[DamageTypes.Count];
        [Tooltip("Adaptive spells: the slot glyph per type, in DamageTypes.All order.")]
        public string[] typeGlyphs = new string[DamageTypes.Count];
        [Tooltip("Direct hits also get the damage type's effect (TypeEffects): Fire burns, Frost slows, and so on.")]
        public bool typeEffects;

        [Header("Targeting")]
        public AbilityTargeting targeting = AbilityTargeting.Instant;
        public UnitTargetFilter unitFilter = UnitTargetFilter.Enemy;
        [Tooltip("Cast range (edge-to-edge for unit targets). 0 = unlimited: cast immediately toward the target.")]
        public float range = 6f;
        [Tooltip("Radius of the area-of-effect preview drawn at the cursor for Point abilities. 0 = none.")]
        public float areaRadius;

        [Header("Per rank")]
        [Tooltip("Cooldown in seconds per rank (last entry repeats).")]
        public float[] cooldownByRank = { 8f };
        [Tooltip("Mana cost per rank (last entry repeats).")]
        public float[] manaCostByRank = { 50f };
        [Tooltip("More than 1: the spell holds this many casts, each recharging on its own over the cooldown (Gale Step).")]
        public int charges;
        [Tooltip("A talent hook whose value is taken off the cooldown in seconds (e.g. \"bloom_cooldown\"). Empty = none.")]
        public string cooldownHook;

        public override string KindLabel => "Spell";

        // The hero's version of an adaptive spell: "Firebolt" for a Fire hero, "Bolt" without one.
        public override string NameFor(Unit holder) =>
            Adapted(holder, typeNames, out string name) ? name : displayName;

        public override string GlyphFor(Unit holder) =>
            Adapted(holder, typeGlyphs, out string glyph) ? glyph : this.glyph;

        bool Adapted(Unit holder, string[] values, out string value)
        {
            value = null;
            if (!adaptive || holder == null || values == null) return false;
            int i = DamageTypes.Index(holder.baseDamageType);
            if (i < 0 || i >= values.Length || string.IsNullOrEmpty(values[i])) return false;
            value = values[i];
            return true;
        }

        public float Cooldown(int rank) => ByRank(cooldownByRank, rank);
        public float ManaCost(int rank) => ByRank(manaCostByRank, rank);

        // Passive abilities (e.g. an ultimate that only grants an effect while learned) can't be cast.
        public virtual bool IsPassive => false;

        // Whether it deals damage of its own (damage mods only go into spells that do; buffs, heals, stealth and
        // taunts override this).
        public virtual bool DealsDamage => true;

        // Whether its damage comes as direct hits (through SpellHit). Spells whose damage only ticks over time (zones,
        // auras, storm clouds) override this: mods that act on hits, and Echo, don't go into them.
        public virtual bool DealsDirectHits => DealsDamage;

        // Extra mod sockets this ability gives the basic slots while it's learned (for ultimates).
        public virtual int BonusBasicSockets(int rank) => 0;

        // Radius of the ring shown around the caster while targeting (defaults to cast range).
        public virtual float IndicatorRange => range;

        // Cast range for this caster (talents can add to it).
        public virtual float RangeFor(Unit caster) => range;

        // Hold to charge (Long Draw): the key press starts it, the key release casts the slot again (its recast) at the cursor.
        public virtual bool HoldToCharge => false;

        // Castable while stunned, hexed, feared, taunted, silenced or rooted (Purify): GetCastBlock skips those.
        public virtual bool CastWhileDisabled => false;

        // What the spell does beyond its tags, for mods with requiredTraits (Wide Arc, Primed, Overflow).
        public virtual SpellTraits Traits => SpellTraits.None;

        // An aimed channel (Barrage): for this long after the cast, the player's cursor keeps updating AbilityCaster.Aim.
        public virtual float AimSeconds => 0f;

        // Rank- and mod-aware summary for tooltips, e.g. "85 fire damage in a 2.5m radius".
        public virtual string Describe(int rank, in SpellModifiers modifiers) => "";

        // "Fire damage" (the type it deals for this caster, else its own), or just "damage" when untyped.
        protected string DamageWord(in SpellModifiers modifiers)
        {
            DamageType type = modifiers.damageType != DamageType.None ? modifiers.damageType : damageType;
            return type == DamageType.None ? "damage" : $"{DamageTypes.Name(type)} damage";
        }

        // Adds the type effect's line to a tooltip, for spells with typeEffects.
        protected void AddTypeEffect(System.Collections.Generic.List<string> parts, in SpellModifiers m)
        {
            if (typeEffects) parts.Add(TypeEffects.Describe(m.damageType));
        }

        // A per-rank value (last entry repeats; 0 when empty).
        protected static float ValueAt(float[] values, int rank) => ByRank(values, rank);

        public virtual bool IsValidTarget(Unit caster, Unit target)
        {
            if (target == null || !target.IsTargetable || Stealth.IsHiddenFrom(target, caster.team)) return false;
            return unitFilter switch
            {
                UnitTargetFilter.Enemy => target.IsEnemyOf(caster),
                UnitTargetFilter.Ally => !target.IsEnemyOf(caster),
                _ => true,
            };
        }

        // Called once the cast is validated, in range, and mana/cooldown have been paid.
        public abstract void Execute(in AbilityCastContext context);

        static float ByRank(float[] values, int rank)
        {
            if (values == null || values.Length == 0) return 0f;
            return values[Mathf.Clamp(rank - 1, 0, values.Length - 1)];
        }
    }

    public readonly struct AbilityCastContext
    {
        public readonly Unit Caster;
        public readonly AbilityCaster Abilities;
        public readonly int Slot;
        public readonly int Rank;
        // Target ground position for Point abilities; the target's position for Unit; the caster's for Instant.
        public readonly Vector3 Point;
        // Target unit for Unit abilities; otherwise null.
        public readonly Unit Target;
        // Combined effect of the mods socketed with this spell.
        public readonly SpellModifiers Modifiers;

        public AbilityCastContext(Unit caster, AbilityCaster abilities, int slot, int rank, Vector3 point, Unit target,
            SpellModifiers modifiers)
        {
            Caster = caster;
            Abilities = abilities;
            Slot = slot;
            Rank = rank;
            Point = point;
            Target = target;
            Modifiers = modifiers;
        }
    }
}
