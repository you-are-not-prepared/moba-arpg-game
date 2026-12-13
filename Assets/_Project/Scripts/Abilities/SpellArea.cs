using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // What a hit does besides damage (all optional).
    public struct SpellHitEffects
    {
        public float Stun;
        // 0.3 = 30% slower for SlowSeconds.
        public float Slow;
        public float SlowSeconds;
        // Bonus damage: this fraction of the target's missing health.
        public float Execute;
        // Seconds the target can't move.
        public float Root;
        // 0.15 = the target takes 15% more damage of every type for WeakenSeconds.
        public float Weaken;
        public float WeakenSeconds;
        // Damage over time (Affliction): AfflictTotal over AfflictSeconds, stacking up to AfflictStacks under AfflictKey.
        public float AfflictTotal;
        public float AfflictSeconds;
        public int AfflictStacks;
        public string AfflictKey;
        // A bullseye: targets within InnerRadius of InnerCenter are stunned for InnerStun instead of slowed.
        public Vector3 InnerCenter;
        public float InnerRadius;
        public float InnerStun;
        // Chill stacks this hit adds in all from a caster with Permafrost (Frozen Strike, Frost Nova). A caster without
        // Permafrost gets the plain slow above instead.
        public int Chill;
        // Null Field: seconds of silence. Wither: seconds of less healing (Wither.HealingTaken).
        public float Silence;
        public float Wither;
        public float Blind;
    }

    // Damage to every enemy in a circle, a cone or a line, as spells hit: each hit goes through SpellHit (damage bonuses,
    // the spell-hit event, the type effect, the mods' riders), then a mod's burn and the effects above. Returns how many enemies
    // were hit.
    public static class SpellArea
    {
        static readonly List<Unit> s_Targets = new();

        public static int Circle(Unit caster, Vector3 center, float radius, float damage, in SpellModifiers m,
            SpellHitEffects effects = default) =>
            Hit(caster, center, damage, m, effects, u => Flat(u.transform.position - center).magnitude - u.radius <= radius);

        // Enemies within `reach` of the caster's edge and `angle` degrees around `direction`.
        public static int Cone(Unit caster, Vector3 direction, float reach, float angle, float damage, in SpellModifiers m,
            SpellHitEffects effects = default)
        {
            Vector3 origin = caster.transform.position;
            Vector3 forward = Flat(direction).normalized;
            return Hit(caster, origin, damage, m, effects, u =>
            {
                Vector3 to = Flat(u.transform.position - origin);
                if (to.magnitude - u.radius - caster.radius > reach) return false;
                // Units overlapping the caster always count.
                return to.magnitude <= caster.radius + u.radius || Vector3.Angle(forward, to) <= angle * 0.5f;
            });
        }

        // Enemies in a `length` x `width` strip starting at `origin` along `direction`.
        public static int Line(Unit caster, Vector3 origin, Vector3 direction, float length, float width, float damage,
            in SpellModifiers m, SpellHitEffects effects = default)
        {
            Vector3 forward = Flat(direction).normalized;
            return Hit(caster, origin, damage, m, effects, u =>
            {
                Vector3 to = Flat(u.transform.position - origin);
                float along = Vector3.Dot(to, forward);
                if (along < -u.radius || along > length + u.radius) return false;
                return (to - forward * along).magnitude - u.radius <= width * 0.5f;
            });
        }

        static int Hit(Unit caster, Vector3 from, float damage, SpellModifiers m, SpellHitEffects fx, System.Func<Unit, bool> inside)
        {
            if (caster == null) return 0;
            s_Targets.Clear();
            foreach (Unit u in Unit.All)
                if (u.IsEnemyOf(caster) && u.IsTargetable && inside(u)) s_Targets.Add(u);
            int count = s_Targets.Count;
            var targets = new List<Unit>(s_Targets);
            s_Targets.Clear();
            float burnDps = m.burnFraction > 0f && m.burnDuration > 0f ? damage * m.burnFraction / m.burnDuration : 0f;
            foreach (Unit u in targets)
            {
                if (u == null || !u.IsTargetable) continue;
                float hit = damage + (fx.Execute > 0f ? (u.maxHealth - u.Health) * fx.Execute : 0f);
                SpellHit.Deal(caster, u, hit, m, from);
                if (!u.IsAlive) continue;
                ApplyEffects(caster, u, m, fx, burnDps);
            }
            return count;
        }

        // The non-damage part of a hit, shared with projectiles.
        public static void ApplyEffects(Unit caster, Unit u, in SpellModifiers m, in SpellHitEffects fx, float burnDps = 0f)
        {
            if (burnDps > 0f) Burning.Apply(u, burnDps, m.burnDuration, caster, m.damageType);
            bool inner = fx.InnerRadius > 0f && Flat(u.transform.position - fx.InnerCenter).magnitude - u.radius <= fx.InnerRadius;
            if (inner) Stun.Apply(u, fx.InnerStun);
            if (fx.Stun > 0f) Stun.Apply(u, fx.Stun);
            bool chilled = fx.Chill > 0 && PermafrostPassive.TryChill(caster, u, fx.Chill);
            if (!inner && !chilled && fx.Slow > 0f && fx.SlowSeconds > 0f) Slow.Apply(u, fx.Slow, fx.SlowSeconds);
            if (fx.Root > 0f) Root.Apply(u, fx.Root);
            if (fx.Weaken > 0f) Weaken.Apply(u, fx.Weaken, fx.WeakenSeconds);
            if (fx.Silence > 0f) Silence.Apply(u, fx.Silence);
            if (fx.Wither > 0f) Wither.Apply(u, fx.Wither);
            if (fx.Blind > 0f) Blind.Apply(u, fx.Blind);
            if (fx.AfflictTotal > 0f && fx.AfflictSeconds > 0f)
                Affliction.Apply(u, caster, m.damageType, fx.AfflictTotal * m.damageMultiplier, fx.AfflictSeconds,
                    fx.AfflictKey ?? "spell", Mathf.Max(1, fx.AfflictStacks));
        }

        static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);
    }
}
