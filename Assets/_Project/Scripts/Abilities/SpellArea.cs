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
            SpellHitEffects effects = default)
        {
            float inner = radius * m.epicentreInner;
            int n = Hit(caster, center, damage, m, effects, u => Flat(u.transform.position - center).magnitude - u.radius <= radius,
                u => Flat(u.transform.position - center).magnitude <= inner);
            Aftermath(caster, center, radius, m);
            return n;
        }

        // Enemies within `reach` of the caster's edge and `angle` degrees around `direction` (wider with Wide Arc).
        public static int Cone(Unit caster, Vector3 direction, float reach, float angle, float damage, in SpellModifiers m,
            SpellHitEffects effects = default)
        {
            if (caster == null) return 0;
            Vector3 origin = caster.transform.position;
            Vector3 forward = Flat(direction).normalized;
            angle = WithArc(angle, m);
            float inner = reach * m.epicentreInner;
            int n = Hit(caster, origin, damage, m, effects, u =>
            {
                Vector3 to = Flat(u.transform.position - origin);
                if (to.magnitude - u.radius - caster.radius > reach) return false;
                // Units overlapping the caster always count.
                return to.magnitude <= caster.radius + u.radius || Vector3.Angle(forward, to) <= angle * 0.5f;
            }, u => Flat(u.transform.position - origin).magnitude - caster.radius <= inner);
            if (angle >= 360f) Aftermath(caster, origin, caster.radius + reach, m);
            else Aftermath(caster, origin + forward * (caster.radius + reach * 0.5f), reach * 0.5f, m);
            return n;
        }

        // A cone's angle with Wide Arc (a full circle stays one).
        public static float WithArc(float angle, in SpellModifiers m) => angle >= 360f ? angle : Mathf.Min(360f, angle + m.coneAngleBonus);

        // Enemies in a `length` x `width` strip starting at `origin` along `direction`.
        public static int Line(Unit caster, Vector3 origin, Vector3 direction, float length, float width, float damage,
            in SpellModifiers m, SpellHitEffects effects = default)
        {
            Vector3 forward = Flat(direction).normalized;
            float inner = width * 0.5f * m.epicentreInner;
            int n = Hit(caster, origin, damage, m, effects, u =>
            {
                Vector3 to = Flat(u.transform.position - origin);
                float along = Vector3.Dot(to, forward);
                if (along < -u.radius || along > length + u.radius) return false;
                return (to - forward * along).magnitude - u.radius <= width * 0.5f;
            }, u =>
            {
                Vector3 to = Flat(u.transform.position - origin);
                return (to - forward * Vector3.Dot(to, forward)).magnitude <= inner;
            });
            // A row of slowing circles along the line.
            if (m.aftermathSlow > 0f && length > 0f)
            {
                float r = Mathf.Max(0.5f, width * 0.5f), step = r * 1.5f;
                for (float d = r; d < length + step * 0.5f; d += step) Aftermath(caster, origin + forward * Mathf.Min(d, length), r, m);
            }
            return n;
        }

        // Aftermath (mod): the ground the spell hit slows enemies for a while.
        public static void Aftermath(Unit caster, Vector3 center, float radius, in SpellModifiers m)
        {
            if (m.aftermathSlow <= 0f || m.aftermathSeconds <= 0f || caster == null || radius <= 0f) return;
            SpellLook.Play(SpellLookKind.Zone, m.damageType, caster, center, Vector3.zero, radius, m.aftermathSeconds);
            GroundZone.Create(caster, center, radius, 0f, m.aftermathSeconds, 0f, m.aftermathSlow, 0f, 0f, 0f, null, null,
                m.damageType, shown: false);
        }

        // `core`: enemies in the area's inner part, for Epicentre.
        static int Hit(Unit caster, Vector3 from, float damage, SpellModifiers m, SpellHitEffects fx, System.Func<Unit, bool> inside,
            System.Func<Unit, bool> core)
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
                if (m.epicentreBonus > 0f && core(u)) hit *= 1f + m.epicentreBonus;
                SpellHit.Deal(caster, u, hit, m, from);
                if (!u.IsAlive) continue;
                ApplyEffects(caster, u, m, fx, burnDps);
            }
            return count;
        }

        // The non-damage part of a hit, shared with projectiles. Crowd control lasts longer with Binding.
        public static void ApplyEffects(Unit caster, Unit u, in SpellModifiers m, in SpellHitEffects fx, float burnDps = 0f)
        {
            if (burnDps > 0f) Burning.Apply(u, burnDps, m.burnDuration, caster, m.damageType);
            bool inner = fx.InnerRadius > 0f && Flat(u.transform.position - fx.InnerCenter).magnitude - u.radius <= fx.InnerRadius;
            if (inner) Stun.Apply(u, m.Control(fx.InnerStun));
            if (fx.Stun > 0f) Stun.Apply(u, m.Control(fx.Stun));
            bool chilled = fx.Chill > 0 && PermafrostPassive.TryChill(caster, u, fx.Chill);
            if (!inner && !chilled && fx.Slow > 0f && fx.SlowSeconds > 0f) Slow.Apply(u, fx.Slow, m.Control(fx.SlowSeconds));
            if (fx.Root > 0f) Root.Apply(u, m.Control(fx.Root));
            if (fx.Weaken > 0f) Weaken.Apply(u, fx.Weaken, fx.WeakenSeconds);
            if (fx.Silence > 0f) Silence.Apply(u, m.Control(fx.Silence));
            if (fx.Wither > 0f) Wither.Apply(u, fx.Wither);
            if (fx.Blind > 0f) Blind.Apply(u, m.Control(fx.Blind));
            if (fx.AfflictTotal > 0f && fx.AfflictSeconds > 0f)
                Affliction.Apply(u, caster, m.damageType, fx.AfflictTotal * m.damageMultiplier, fx.AfflictSeconds,
                    fx.AfflictKey ?? "spell", Mathf.Max(1, fx.AfflictStacks));
        }

        static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);
    }
}
