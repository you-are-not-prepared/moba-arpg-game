using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Moba.Abilities
{
    // A dash in a straight line toward the click (Dagna's Rampage, Eira's Frostcut).
    //  - stopAtHero: stops at the first enemy hero, which takes the damage and the stun; others on the way are knocked
    //    aside (sidePush) and take the damage. Otherwise it passes through everything, hitting each enemy once.
    //  - unstoppable: the caster is Unstoppable while dashing.
    //  - afterimageSeconds > 0: leaves an afterimage where the dash started; recasting within that time snaps the caster
    //    back to it, and enemies within snapRadius of it take snapFraction of the damage.
    [CreateAssetMenu(menuName = "MOBA/Spells/Dash Spell", fileName = "DashSpell")]
    public class DashSpell : AbilityDefinition
    {
        static readonly List<Unit> s_Units = new();
        public float[] damageByRank = { 60f, 85f, 110f, 135f, 160f };
        public float distance = 6f;
        [Tooltip("Metres per second.")] public float speed = 20f;
        public bool stopAtHero = true;
        public float stunSeconds;
        [Tooltip("0.25 = hits slow 25% for slowSeconds.")] public float slow;
        public float slowSeconds = 1.5f;
        [Tooltip("Metres enemies on the way are knocked aside (stopAtHero only).")] public float sidePush = 2f;
        public bool unstoppable;
        public float hitRadius = 0.6f;
        [Header("Afterimage")]
        public float afterimageSeconds;
        public float snapRadius = 2f;
        public float snapFraction = 0.5f;

        public override SpellTraits Traits => SpellTraits.Moves | (stunSeconds > 0f || slow > 0f ? SpellTraits.Controls : SpellTraits.None)
            | (afterimageSeconds > 0f ? SpellTraits.Recasts : SpellTraits.None);

        void Reset()
        {
            tags = SpellTags.Melee | SpellTags.Movement;
            targeting = AbilityTargeting.Point;
            range = 0f;
        }

        public float DamageAt(int rank) => ValueAt(damageByRank, rank);
        public override float IndicatorRange => distance;

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            SpellModifiers m = context.Modifiers;
            float damage = DamageAt(context.Rank) * m.damageMultiplier;
            float stun = stunSeconds > 0f ? stunSeconds + HeroAscension.StunBonusOf(caster) : 0f;

            Vector3 from = caster.transform.position;
            Vector3 dir = context.Point - from;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : caster.transform.forward;
            Vector3 to = from + dir * (distance + HeroAscension.Hook(caster, "dash_distance"));
            if (NavMesh.Raycast(from, to, out NavMeshHit wall, NavMesh.AllAreas)) to = wall.position;
            float seconds = Mathf.Max(0.1f, (to - from).magnitude / speed);
            if (unstoppable) Unstoppable.Apply(caster, seconds + 0.15f);

            var struck = new HashSet<Unit>();
            Unit hero = null;
            SpellLook.Play(SpellLookKind.Line, m.damageType, caster, from, to - from, 0.6f, 0f);

            bool Stop()
            {
                if (caster == null || !caster.IsAlive) return true;
                s_Units.Clear();
                s_Units.AddRange(Unit.All);
                foreach (Unit u in s_Units)
                {
                    if (!u.IsEnemyOf(caster) || !u.IsTargetable || struck.Contains(u) || u.IsStructure) continue;
                    if (caster.EdgeDistanceTo(u) > hitRadius) continue;
                    struck.Add(u);
                    if (stopAtHero && u.kind == UnitKind.Hero)
                    {
                        hero = u;
                        return true;
                    }
                    Hit(caster, u, damage, m, stopAtHero ? 0f : stun);
                    if (stopAtHero && sidePush > 0f && u.IsAlive)
                    {
                        Vector3 side = Vector3.Cross(Vector3.up, dir);
                        if (Vector3.Dot(u.transform.position - caster.transform.position, side) < 0f) side = -side;
                        Leap.Push(u, u.transform.position + side * sidePush, 0.15f, replacePush: true);
                    }
                }
                return false;
            }

            int image = 0;
            if (afterimageSeconds > 0f)
            {
                float imageSeconds = afterimageSeconds + HeroAscension.Hook(caster, "afterimage_seconds");
                image = WorldLook.Show(WorldLookKind.Afterimage, m.damageType, caster, null, from, from, 0f, imageSeconds);
                float snapDamage = damage * snapFraction;
                context.Abilities.OpenRecast(context.Slot, imageSeconds, second => SnapBack(second, from, image, snapDamage), context);
            }

            Leap.Perform(caster, to, seconds, 0f, () =>
            {
                if (hero == null || caster == null || !caster.IsAlive) return;
                SpellLook.Play(SpellLookKind.Explosion, m.damageType, caster, hero.transform.position, dir, 1.5f, 0f);
                Hit(caster, hero, damage, m, stun);
            }, Stop);
        }

        // The recast: back to the afterimage at once, hitting enemies near it.
        void SnapBack(in AbilityCastContext context, Vector3 to, int image, float damage)
        {
            Unit caster = context.Caster;
            WorldLook.End(image);
            if (caster == null || !caster.IsAlive) return;
            SnapTo(caster, to);
            SpellLook.Play(SpellLookKind.Pulse, context.Modifiers.damageType, caster, to, Vector3.zero, snapRadius, 0f);
            foreach (Unit u in new List<Unit>(Unit.All))
            {
                if (!u.IsEnemyOf(caster) || !u.IsTargetable || u.IsStructure) continue;
                Vector3 d = u.transform.position - to;
                d.y = 0f;
                if (d.magnitude - u.radius <= snapRadius) SpellHit.Deal(caster, u, damage, context.Modifiers, to);
            }
        }

        // An instant move to `to` (a snap back, a swap), on walkable ground.
        public static void SnapTo(Unit unit, Vector3 to)
        {
            if (NavMesh.SamplePosition(to, out NavMeshHit hit, 2f, NavMesh.AllAreas)) to = hit.position;
            if (unit.TryGetComponent(out Leap leap) && leap.enabled) leap.enabled = false;
            if (unit.TryGetComponent(out NavMeshAgent agent) && agent.enabled)
            {
                agent.ResetPath();
                agent.Warp(to);
            }
            else unit.transform.position = to;
        }

        void Hit(Unit caster, Unit target, float damage, in SpellModifiers m, float stun)
        {
            if (target == null || !target.IsTargetable) return;
            SpellHit.Deal(caster, target, damage, m, caster.transform.position);
            if (!target.IsAlive) return;
            if (stun > 0f) Stun.Apply(target, m.Control(stun));
            if (slow > 0f) Slow.Apply(target, slow, m.Control(slowSeconds));
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m)
        {
            var parts = new List<string>();
            string dmg = $"{DamageAt(rank) * m.damageMultiplier:0} {DamageWord(m)}";
            if (stopAtHero)
            {
                parts.Add($"dash {distance:0.#}m; the first enemy hero reached takes {dmg}" + (stunSeconds > 0f ? $" and is stunned {m.Control(stunSeconds):0.##}s" : ""));
                parts.Add($"enemies on the way take the same and are knocked {sidePush:0.#}m aside");
            }
            else parts.Add($"dash {distance:0.#}m through enemies; each one passed takes {dmg}");
            if (slow > 0f) parts.Add($"hits slow {slow * 100f:0}% for {m.Control(slowSeconds):0.##}s");
            if (unstoppable) parts.Add("Unstoppable while dashing");
            if (afterimageSeconds > 0f)
                parts.Add($"leaves an afterimage: cast again within {afterimageSeconds:0.#}s to snap back to it (enemies within {snapRadius:0.#}m of it take {snapFraction * 100f:0}%)");
            AddTypeEffect(parts, m);
            return string.Join(" · ", parts);
        }
    }
}
