using UnityEngine;

namespace Moba.Abilities
{
    // What a shop spell's damage type adds to its hits (AbilityDefinition.typeEffects), on top of the damage:
    //   Fire: burns for 20% of the hit over 3s.         Frost: slows 15% for 1.5s.
    //   Nature: heals the caster for 8% of the hit.     Lightning: arcs to one more enemy within 4m for 20%.
    //   Physical: 15% more damage to targets below 40% health.   Air: pushes the target 1m away.
    // Only direct hits count: not damage over time, ground zones, chains or the arcs themselves. First versions,
    // subject to change.
    public static class TypeEffects
    {
        public const float FireBurn = 0.2f, FireSeconds = 3f;
        public const float FrostSlow = 0.15f, FrostSeconds = 1.5f;
        public const float NatureHeal = 0.08f;
        public const float LightningFraction = 0.2f, LightningRange = 4f;
        public const float PhysicalBonus = 0.15f, PhysicalBelow = 0.4f;
        public const float AirPush = 1f, AirPushSeconds = 0.15f;

        // Before the hit: the damage multiplier for this target (Physical on wounded targets). `scale`: the effect's
        // strength (2 = twice as strong; the Infused mod).
        public static float Multiplier(DamageType type, Unit target, float scale = 1f) =>
            type == DamageType.Physical && target != null && target.maxHealth > 0f && target.Health < target.maxHealth * PhysicalBelow
                ? 1f + PhysicalBonus * scale
                : 1f;

        // After the hit. `from`: where the hit came from (the caster, or an explosion's centre), for Air's push.
        public static void AfterHit(Unit caster, Unit target, float damage, DamageType type, Vector3 from, float scale = 1f)
        {
            if (caster == null || target == null || damage <= 0f) return;
            switch (type)
            {
                case DamageType.Fire:
                    if (target.IsAlive) Burning.Apply(target, damage * FireBurn * scale / FireSeconds, FireSeconds, caster, DamageType.Fire);
                    break;
                case DamageType.Frost:
                    if (target.IsAlive) Slow.Apply(target, Mathf.Min(0.9f, FrostSlow * scale), FrostSeconds);
                    break;
                case DamageType.Nature:
                    if (caster.IsAlive) caster.Heal(damage * NatureHeal * scale);
                    break;
                case DamageType.Lightning:
                    Arc(caster, target, damage * LightningFraction * scale);
                    break;
                case DamageType.Air:
                    Push(target, from, AirPush * scale);
                    break;
            }
        }

        static void Arc(Unit caster, Unit from, float damage)
        {
            Unit next = null;
            float best = LightningRange;
            foreach (Unit u in Unit.All)
            {
                if (u == from || !u.IsEnemyOf(caster) || !u.IsTargetable) continue;
                float d = from.EdgeDistanceTo(u);
                if (d <= best)
                {
                    best = d;
                    next = u;
                }
            }
            if (next == null) return;
            SpellLook.Play(SpellLookKind.Arc, DamageType.Lightning, caster, from.AimPoint, next.AimPoint - from.AimPoint, 0f, 0f);
            next.TakeDamage(damage, caster, DamageType.Lightning);
            SpellEvents.RaiseHit(caster, next, damage, DamageType.Lightning);
        }

        // Moves `target` `distance` metres directly away from `from` (heroes and creeps only).
        public static void Push(Unit target, Vector3 from, float distance)
        {
            if (target == null || !target.IsAlive || target.kind == UnitKind.Tower || target.kind == UnitKind.Core) return;
            Vector3 dir = target.transform.position - from;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;
            Leap.Push(target, target.transform.position + dir.normalized * distance, AirPushSeconds);
        }

        // One line for tooltips; "" for untyped.
        public static string Describe(DamageType type) => type switch
        {
            DamageType.Fire => "Fire: hits burn for 20% more over 3s",
            DamageType.Frost => "Frost: hits slow 15% for 1.5s",
            DamageType.Nature => "Nature: hits heal you for 8% of the damage",
            DamageType.Lightning => "Lightning: hits arc to 1 more enemy for 20%",
            DamageType.Physical => "Physical: +15% damage to targets below 40% health",
            DamageType.Air => "Air: hits push enemies back 1m",
            _ => "Your damage type adds an effect to its hits",
        };
    }
}
