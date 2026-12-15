using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // The caster and every allied hero around it get a burst of movement speed (fading out) and more attack speed for a
    // while (Rally).
    [CreateAssetMenu(menuName = "MOBA/Spells/Rally Spell", fileName = "RallySpell")]
    public class RallySpell : AbilityDefinition
    {
        public override bool DealsDamage => false;

        public float radius = 7f;
        public float seconds = 4f;
        [Tooltip("0.3 = 30% faster, fading to nothing over moveSpeedSeconds.")]
        public float moveSpeed = 0.3f;
        public float moveSpeedSeconds = 2.5f;
        [Tooltip("Per rank: 0.2 = 20% more attack speed.")]
        public float[] attackSpeedByRank = { 0.2f, 0.25f, 0.3f, 0.35f, 0.4f };

        void Reset()
        {
            tags = SpellTags.Ally | SpellTags.Duration | SpellTags.AreaOfEffect;
            targeting = AbilityTargeting.Instant;
            range = 0f;
        }

        public override float IndicatorRange => radius;

        public float AttackSpeedAt(int rank) => ValueAt(attackSpeedByRank, rank);

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            float r = context.Modifiers.Radius(radius);
            float duration = context.Modifiers.Duration(seconds + HeroAscension.DurationBonusOf(caster));
            var stats = new TimedBuff.Stats
            {
                AttackSpeed = AttackSpeedAt(context.Rank),
                MoveSpeed = moveSpeed,
                MoveSpeedSeconds = moveSpeedSeconds,
            };
            SpellLook.Play(SpellLookKind.Pulse, context.Modifiers.damageType, caster, caster.transform.position, Vector3.zero, r, 0f);
            foreach (Unit u in new List<Unit>(Unit.All))
            {
                if (u.kind != UnitKind.Hero || u.IsEnemyOf(caster) || !u.IsAlive) continue;
                Vector3 d = u.transform.position - caster.transform.position;
                d.y = 0f;
                if (u != caster && d.magnitude > r) continue;
                TimedBuff.Apply(u, "rally", duration, stats);
                AllyMods.Touched(u, context.Modifiers);
            }
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"you and allied heroes within {m.Radius(radius):0.#}m: +{moveSpeed * 100f:0}% movement speed fading over " +
            $"{moveSpeedSeconds:0.#}s and +{AttackSpeedAt(rank) * 100f:0}% attack speed for {m.Duration(seconds):0.#}s";
    }
}
