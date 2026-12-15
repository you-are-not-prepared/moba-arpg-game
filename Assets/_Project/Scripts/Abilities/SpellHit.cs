using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // One direct spell hit on one unit: the damage bonuses for that target (type effect, mods), the damage, the
    // spell-hit event, then what the hit adds (the damage type's effect and the mods' riders: slow, stun, weaken,
    // bleed, lifesteal, sweep, push/pull). Used by SpellArea, SpellProjectile and the single-target spells.
    // Only direct hits come through here: damage over time ticks, zones, chains, forks' extra hits and sweeps don't,
    // so no mod triggers another (game#49).
    public static class SpellHit
    {
        public const string BleedKey = "mod_bleed";
        public const int BleedStacks = 3;
        public const float PushSeconds = 0.15f;

        static readonly List<Unit> s_Swept = new();

        // Before the hit: the damage multiplier for this target.
        public static float Multiplier(Unit target, in SpellModifiers m)
        {
            float x = m.typeEffects ? TypeEffects.Multiplier(m.damageType, target, 1f + m.typeEffectBonus) : 1f;
            if (target == null || target.maxHealth <= 0f) return x;
            float health = target.Health / target.maxHealth;
            float bonus = target.kind == UnitKind.Hero ? m.heroBonus : m.nonHeroBonus;
            if (m.lowHealthBonus > 0f && health < m.lowHealthBelow) bonus += m.lowHealthBonus;
            if (m.highHealthBonus > 0f && health > m.highHealthAbove) bonus += m.highHealthBonus;
            if (m.exploitBonus > 0f && CrowdControl.HasCrowdControl(target)) bonus += m.exploitBonus;
            return x * Mathf.Max(0f, 1f + bonus);
        }

        // The whole hit. `damage` is before this target's bonuses; returns the damage dealt (before the target's own
        // resistances). `from`: where the hit came from (an area's centre, or the caster), for pushes and pulls.
        public static float Deal(Unit caster, Unit target, float damage, in SpellModifiers m, Vector3 from)
        {
            if (caster == null || target == null || !target.IsTargetable) return 0f;
            damage *= Multiplier(target, m) * ColdFrontPassive.SpellMultiplier(caster, target) * BurnoutPassive.SpellMultiplier(caster);
            // Pinning counts slows from before this hit, not its own (Frost, Crippling).
            bool wasSlowed = m.pinSeconds > 0f && Slow.IsSlowed(target);
            // Shieldbreaker: shields take more from this hit.
            Unit.ShieldDamageMultiplier = 1f + m.shieldBonus;
            try { target.TakeDamage(damage, caster, m.damageType); }
            finally { Unit.ShieldDamageMultiplier = 1f; }
            SpellEvents.RaiseHit(caster, target, damage, m.damageType);
            After(caster, target, damage, m, from, wasSlowed);
            return damage;
        }

        // After the damage: the type effect and the mods' riders.
        public static void After(Unit caster, Unit target, float damage, in SpellModifiers m, Vector3 from, bool wasSlowed = false)
        {
            if (caster == null || target == null || damage <= 0f) return;
            if (m.typeEffects) TypeEffects.AfterHit(caster, target, damage, m.damageType, from, 1f + m.typeEffectBonus);
            if (!m.HasHitRiders) return;

            if (m.lifesteal > 0f && caster.IsAlive) caster.Heal(damage * m.lifesteal);
            if (m.sweepFraction > 0f && m.sweepRadius > 0f) Sweep(caster, target, damage * m.sweepFraction, m);
            if (m.manaLeech > 0f && target.kind == UnitKind.Hero && (m.ledger == null || !m.ledger.ManaLeeched)
                && caster.TryGetComponent(out AbilityCaster abilities))
            {
                if (m.ledger != null) m.ledger.ManaLeeched = true;
                abilities.GainMana(abilities.maxMana * m.manaLeech);
            }
            if (m.followThrough > 0f) FollowThrough(caster, damage, m);
            if (!target.IsAlive)
            {
                if (m.relentlessHero > 0f || m.relentlessOther > 0f) Relentless(caster, target, m);
                return;
            }
            // Culling: after the damage and the type effect (Physical's bonus, Finisher), an enemy hero left low dies.
            if (m.cullBelow > 0f && target.kind == UnitKind.Hero && target.Health < target.maxHealth * m.cullBelow)
            {
                target.Cull(caster);
                if (!target.IsAlive) return;
            }
            if (m.markSeconds > 0f && target.kind == UnitKind.Hero) Mark.Apply(target, caster.team, m.markSeconds, hunt: false);
            if (m.witherSeconds > 0f) Wither.Apply(target, m.witherSeconds, m.witherTaken);
            if (m.contagionRange > 0f) Contagion.Tag(target, caster, m.contagionRange);
            if (m.shred > 0f) Shred.Apply(target, m.damageType, m.shred, m.shredSeconds);
            if (wasSlowed) Pin(target, m);
            if (m.knockback != 0f) Knock(target, from, m.knockback);
            if (m.hitSlow > 0f && m.hitSlowSeconds > 0f) Slow.Apply(target, m.hitSlow, m.hitSlowSeconds);
            if (m.hitStun > 0f) Stun.Apply(target, m.hitStun);
            if (m.hitWeaken > 0f && m.hitWeakenSeconds > 0f) Weaken.Apply(target, m.hitWeaken, m.hitWeakenSeconds);
            if (m.bleedFraction > 0f && m.bleedSeconds > 0f)
                Affliction.Apply(target, caster, DamageType.Physical, damage * m.bleedFraction, m.bleedSeconds, BleedKey, BleedStacks);
        }

        // Pinning: roots, then leaves the enemy alone for a while (whoever pinned it).
        static void Pin(Unit target, in SpellModifiers m)
        {
            if (target.IsStructure || Time.time < target.PinnedUntil || CrowdControl.Duration(target, m.pinSeconds) <= 0f) return;
            target.PinnedUntil = Time.time + m.pinEvery;
            Root.Apply(target, m.pinSeconds);
        }

        // Follow-through: the caster's next attack deals part of the cast's biggest hit, as a hit of its type.
        static void FollowThrough(Unit caster, float damage, in SpellModifiers m)
        {
            if (!caster.IsAlive) return;
            float best = m.ledger != null ? m.ledger.BestHit = Mathf.Max(m.ledger.BestHit, damage) : damage;
            AttackBonus.Apply(caster, "mod_follow_through", m.followThroughSeconds, best * m.followThrough, m.damageType, attacks: 1);
        }

        // Relentless: a kill by the spell gives back part of its cooldown, at most the hero share per cast.
        static void Relentless(Unit caster, Unit target, in SpellModifiers m)
        {
            if (!target.IsEnemyOf(caster) || m.slot < 0 || !caster.TryGetComponent(out AbilityCaster abilities)) return;
            float fraction = target.kind == UnitKind.Hero ? m.relentlessHero : m.relentlessOther;
            if (m.ledger != null)
            {
                fraction = Mathf.Min(fraction, m.relentlessHero - m.ledger.Refunded);
                m.ledger.Refunded += Mathf.Max(0f, fraction);
            }
            if (fraction > 0f) abilities.RefundCooldown(m.slot, fraction);
        }

        // Sweep: the other enemies close to the target take part of the hit (damage only).
        static void Sweep(Unit caster, Unit target, float damage, in SpellModifiers m)
        {
            s_Swept.Clear();
            foreach (Unit u in Unit.All)
                if (u != target && u.IsEnemyOf(caster) && u.IsTargetable && target.EdgeDistanceTo(u) <= m.sweepRadius) s_Swept.Add(u);
            if (s_Swept.Count > 0)
                SpellLook.Play(SpellLookKind.Pulse, m.damageType, caster, target.transform.position, Vector3.zero, m.sweepRadius + target.radius, 0f);
            foreach (Unit u in s_Swept)
            {
                u.TakeDamage(damage, caster, m.damageType);
                SpellEvents.RaiseHit(caster, u, damage, m.damageType);
            }
            s_Swept.Clear();
        }

        // Positive: away from `from`. Negative: toward it, stopping short of the centre.
        static void Knock(Unit target, Vector3 from, float distance)
        {
            if (target.IsStructure) return;
            Vector3 dir = target.transform.position - from;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;
            float d = distance > 0f ? distance : -Mathf.Min(-distance, Mathf.Max(0f, dir.magnitude - 0.5f));
            if (Mathf.Abs(d) < 0.05f) return;
            Leap.Push(target, target.transform.position + dir.normalized * d, PushSeconds);
        }
    }
}
