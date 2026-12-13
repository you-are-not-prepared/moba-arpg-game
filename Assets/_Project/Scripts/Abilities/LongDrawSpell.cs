using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // Sable's Long Draw, a hold-to-charge spell: pressing the key starts drawing (Instant; it opens the slot's recast for
    // `holdLimit` seconds), releasing it fires at the cursor (the recast, with the aim point). The longer the draw (up to
    // `drawSeconds`), the further (`minRange`-`maxRange`) and harder (`minFraction`-100%) the arrow. She moves slower while
    // drawing. A full draw passes through creeps and the first hero, hitting a second hero behind for `secondHero`.
    // Being stunned loses the draw. Updraft (an "updraft" marker) makes the next one full at once.
    // Talent hook: updraft_damage (more damage on the Updraft shot).
    [CreateAssetMenu(menuName = "MOBA/Spells/Long Draw Spell", fileName = "LongDrawSpell")]
    public class LongDrawSpell : AbilityDefinition
    {
        public const string Updraft = "updraft";
        const string Slowed = "long_draw_slow";

        public float[] damageByRank = { 120f, 165f, 210f, 255f, 300f };
        public float drawSeconds = 1.5f;
        [Tooltip("Released this long after pressing (or stunned), the draw is lost.")] public float holdLimit = 4f;
        public float minRange = 8f;
        public float maxRange = 16f;
        [Tooltip("Damage at no draw, as a fraction of full.")] public float minFraction = 0.4f;
        [Tooltip("0.4 = 40% slower while drawing.")] public float drawSlow = 0.4f;
        public float width = 0.6f;
        [Tooltip("A full draw's second hero takes this much.")] public float secondHero = 0.5f;

        static readonly Dictionary<Unit, float> s_DrawStart = new();
        static readonly List<Unit> s_Line = new();

        public override bool HoldToCharge => true;
        public float DamageAt(int rank) => ValueAt(damageByRank, rank);

        // How far the draw is (0-1), for the draw bar; -1 when not drawing.
        public static float DrawFraction(Unit caster, float drawSeconds) =>
            caster != null && s_DrawStart.TryGetValue(caster, out float start) ? Mathf.Clamp01((Time.time - start) / drawSeconds) : -1f;

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            float start = Time.time;
            bool updraft = TimedBuff.Has(caster, Updraft);
            if (updraft)
            {
                TimedBuff.Remove(caster, Updraft);
                start -= drawSeconds;
            }
            s_DrawStart[caster] = start;
            TimedBuff.Apply(caster, Slowed, holdLimit, new TimedBuff.Stats { MoveSpeed = -drawSlow }, showRing: false);
            AbilityCaster abilities = context.Abilities;
            int slot = context.Slot;
            float bonus = updraft ? HeroAscension.Hook(caster, "updraft_damage") : 0f;
            abilities.OpenRecast(slot, holdLimit, second =>
            {
                Release(caster);
                Fire(second, Mathf.Clamp01((Time.time - start) / drawSeconds), bonus);
            }, context);
            // Stunned (or dead) while drawing: the draw is lost.
            GroundPulse.Run(holdLimit, 0.1f, () =>
            {
                if (caster != null && caster.IsAlive && !Stun.IsStunned(caster)) return;
                Release(caster);
                if (abilities != null && abilities.HasRecast(slot)) abilities.CloseRecast(slot);
            }, keep: () => caster != null && s_DrawStart.ContainsKey(caster));
        }

        static void Release(Unit caster)
        {
            if (caster == null) return;
            s_DrawStart.Remove(caster);
            TimedBuff.Remove(caster, Slowed);
        }

        void Fire(in AbilityCastContext context, float draw, float bonus)
        {
            Unit caster = context.Caster;
            if (caster == null || !caster.IsAlive) return;
            SpellModifiers m = context.Modifiers;
            float length = Mathf.Lerp(minRange, maxRange, draw);
            float damage = DamageAt(context.Rank) * m.damageMultiplier * Mathf.Lerp(minFraction, 1f, draw) * (1f + bonus);
            bool full = draw >= 0.999f;

            Vector3 from = caster.transform.position;
            Vector3 dir = context.Point - from;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : caster.transform.forward;
            caster.transform.rotation = Quaternion.LookRotation(dir);

            // Everything in the line, nearest first.
            s_Line.Clear();
            foreach (Unit u in Unit.All)
            {
                if (!u.IsTargetable || !u.IsEnemyOf(caster)) continue;
                Vector3 p = u.transform.position - from;
                p.y = 0f;
                float along = Vector3.Dot(p, dir);
                if (along < 0f || along > length + u.radius) continue;
                if ((p - dir * along).magnitude > width + u.radius) continue;
                s_Line.Add(u);
            }
            s_Line.Sort((a, b) => Vector3.Dot(a.transform.position - from, dir).CompareTo(Vector3.Dot(b.transform.position - from, dir)));

            float reach = length;
            int heroes = 0;
            foreach (Unit u in s_Line)
            {
                bool hero = u.kind == UnitKind.Hero;
                float hit = hero && heroes == 1 ? damage * secondHero : damage;
                SpellHit.Deal(caster, u, hit, m, from);
                if (hero) heroes++;
                // A partial draw stops at the first thing hit; a full one goes through creeps and one hero.
                if (!full || u.IsStructure || heroes >= 2)
                {
                    reach = Vector3.Dot(u.transform.position - from, dir);
                    break;
                }
            }
            SpellLook.Play(SpellLookKind.Line, m.damageType, caster, from + Vector3.up, dir * reach, full ? 0.9f : 0.5f, 0f);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"hold to draw (up to {drawSeconds:0.#}s), release to fire at the cursor: {minRange:0}-{maxRange:0}m and " +
            $"{DamageAt(rank) * m.damageMultiplier * minFraction:0}-{DamageAt(rank) * m.damageMultiplier:0} {DamageWord(m)} with the draw · " +
            $"{drawSlow * 100f:0}% slower while drawing · a full draw passes through creeps and the first hero " +
            $"({secondHero * 100f:0}% to a second)";
    }
}
