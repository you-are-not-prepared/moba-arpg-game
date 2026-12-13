using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // Sable's Long Draw, a hold-to-charge spell (ChargedSpell): the longer the draw (up to `chargeSeconds`), the further
    // (`minRange`-`maxRange`) and harder (`minFraction`-100%) the arrow, fired at the cursor on release. A full draw
    // passes through creeps and the first hero, hitting a second hero behind for `secondHero`. Updraft (an "updraft"
    // marker) makes the next one full at once. Talent hook: updraft_damage (more damage on the Updraft shot).
    [CreateAssetMenu(menuName = "MOBA/Spells/Long Draw Spell", fileName = "LongDrawSpell")]
    public class LongDrawSpell : ChargedSpell
    {
        public const string Updraft = "updraft";

        public float[] damageByRank = { 120f, 165f, 210f, 255f, 300f };
        public float minRange = 8f;
        public float maxRange = 16f;
        [Tooltip("Damage at no draw, as a fraction of full.")] public float minFraction = 0.4f;
        public float width = 0.6f;
        [Tooltip("A full draw's second hero takes this much.")] public float secondHero = 0.5f;

        static readonly List<Unit> s_Line = new();

        public float DamageAt(int rank) => ValueAt(damageByRank, rank);
        public override float ReachAt(float charge) => Mathf.Lerp(minRange, maxRange, charge);

        protected override bool StartsFull(Unit caster, out float bonus)
        {
            bonus = 0f;
            if (!TimedBuff.Has(caster, Updraft)) return false;
            TimedBuff.Remove(caster, Updraft);
            bonus = HeroAscension.Hook(caster, "updraft_damage");
            return true;
        }

        protected override void Release(in AbilityCastContext second, float charge, float bonus) => Fire(second, charge, bonus);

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
            $"hold to draw (up to {m.ChannelTime(chargeSeconds):0.##}s), release to fire at the cursor: {minRange:0}-{maxRange:0}m and " +
            $"{DamageAt(rank) * m.damageMultiplier * minFraction:0}-{DamageAt(rank) * m.damageMultiplier:0} {DamageWord(m)} with the draw · " +
            $"{(m.channelMove > 0f ? chargeSlow * 0.5f : chargeSlow) * 100f:0}% slower while drawing · a full draw passes through creeps and the first hero " +
            $"({secondHero * 100f:0}% to a second)";
    }
}
