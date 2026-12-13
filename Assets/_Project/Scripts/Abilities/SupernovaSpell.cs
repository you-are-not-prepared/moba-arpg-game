using UnityEngine;

namespace Moba.Abilities
{
    // Varga's Supernova: after `delay`, a blast round her; 1% more per Fervor point (`perFervor`), then her Fervor
    // drops to 0.
    [CreateAssetMenu(menuName = "MOBA/Spells/Supernova Spell", fileName = "SupernovaSpell")]
    public class SupernovaSpell : AbilityDefinition
    {
        public float[] damageByRank = { 150f, 225f, 300f };
        public float radius = 4f;
        public float delay = 1f;
        [Tooltip("0.01 = 1% more damage per Fervor point.")] public float perFervor = 0.01f;

        public float DamageAt(int rank) => ValueAt(damageByRank, rank);

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            SpellModifiers m = context.Modifiers;
            float r = m.Radius(radius);
            float damage = DamageAt(context.Rank) * m.damageMultiplier;
            SpellLook.Play(SpellLookKind.Zone, m.damageType, caster, caster.transform.position, Vector3.zero, r, delay);
            Delayed.Run(delay, () =>
            {
                if (caster == null || !caster.IsAlive) return;
                float fervor = 0f;
                if (caster.TryGetComponent(out BurnoutPassive p))
                {
                    fervor = p.Fervor;
                    p.Spend();
                }
                Vector3 at = caster.transform.position;
                SpellLook.Play(SpellLookKind.Explosion, m.damageType, caster, at, Vector3.zero, r, 0f);
                foreach (Unit u in new System.Collections.Generic.List<Unit>(Unit.All))
                {
                    if (u == null || !u.IsTargetable || !u.IsEnemyOf(caster) || u.IsStructure) continue;
                    Vector3 d = u.transform.position - at;
                    d.y = 0f;
                    if (d.magnitude - u.radius <= r) SpellHit.Deal(caster, u, damage * (1f + fervor * perFervor), m, at);
                }
            });
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"after {delay:0.#}s, {DamageAt(rank) * m.damageMultiplier:0} {DamageWord(m)} within {m.Radius(radius):0.#}m of you, " +
            $"{perFervor * 100f:0}% more per Fervor point · then your Fervor drops to 0";
    }
}
