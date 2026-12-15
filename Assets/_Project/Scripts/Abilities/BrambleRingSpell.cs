using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // Bramble Ring (shared, Nature melee): a ring of thorns round where the caster stands for `seconds`. An enemy that
    // crosses its edge (in or out) takes damage and is rooted, once per enemy.
    [CreateAssetMenu(menuName = "MOBA/Spells/Bramble Ring Spell", fileName = "BrambleRingSpell")]
    public class BrambleRingSpell : AbilityDefinition
    {
        public float[] damageByRank = { 80f, 120f, 160f };
        public float radius = 4f;
        public float[] secondsByRank = { 4f };
        public float root = 1f;

        public override SpellTraits Traits => SpellTraits.Controls;

        public float DamageAt(int rank) => ValueAt(damageByRank, rank);

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            SpellModifiers m = context.Modifiers;
            Vector3 center = caster.transform.position;
            float r = m.Radius(radius);
            bool ultimate = context.Slot == AbilityCaster.UltimateSlot;
            float seconds = m.Duration(ValueAt(secondsByRank, context.Rank)) + (ultimate ? HeroAscension.DurationBonusOf(caster) : 0f);
            float hold = m.Control(root + (ultimate ? HeroAscension.StunBonusOf(caster) : 0f));
            float damage = DamageAt(context.Rank) * m.damageMultiplier;
            var inside = new Dictionary<Unit, bool>();
            var struck = new HashSet<Unit>();
            int look = WorldLook.Show(WorldLookKind.Ring, m.damageType, caster, null, center, center, r, seconds);
            SpellLook.Play(SpellLookKind.Burst, m.damageType, caster, center, Vector3.zero, r, 0f);
            var hits = new List<Unit>();
            GroundPulse.Run(seconds, 0.1f, () =>
            {
                if (caster == null) return;
                hits.Clear();
                foreach (Unit u in Unit.All)
                {
                    if (!u.IsTargetable || !u.IsEnemyOf(caster) || u.IsStructure || struck.Contains(u)) continue;
                    Vector3 d = u.transform.position - center;
                    d.y = 0f;
                    // Crossed the edge since the last check (either way): hit.
                    bool now = d.magnitude < r;
                    if (inside.TryGetValue(u, out bool was) && was != now) hits.Add(u);
                    inside[u] = now;
                }
                foreach (Unit u in hits)
                {
                    if (!struck.Add(u)) continue;
                    SpellHit.Deal(caster, u, damage, m, center);
                    if (u.IsAlive) Root.Apply(u, hold);
                }
            }, pulseAtOnce: true);
            Delayed.Run(seconds, () => WorldLook.End(look));
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"a ring of thorns ({m.Radius(radius):0.#}m) round you for {ValueAt(secondsByRank, rank):0.#}s: an enemy that crosses it " +
            $"takes {DamageAt(rank) * m.damageMultiplier:0} {DamageWord(m)} and is rooted {m.Control(root):0.##}s, once";
    }
}
