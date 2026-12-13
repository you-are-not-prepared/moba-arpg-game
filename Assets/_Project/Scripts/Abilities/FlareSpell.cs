using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // Varga's Flare: a projectile that explodes. Cast at `groundFervor` Fervor or more (counted before its own Fervor is
    // added), it also leaves burning ground where it hits: `groundFraction` of its damage a second, for `groundSeconds`,
    // within `groundRadius`.
    [CreateAssetMenu(menuName = "MOBA/Spells/Flare Spell", fileName = "FlareSpell")]
    public class FlareSpell : ProjectileSpell
    {
        public float groundFervor = 60f;
        public float groundRadius = 2f;
        public float groundSeconds = 3f;
        [Tooltip("Of the hit's damage, per second.")] public float groundFraction = 0.2f;

        static readonly List<Unit> s_Units = new();

        protected override System.Action<Unit> DirectHitCallback(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            if (!caster.TryGetComponent(out BurnoutPassive fervor) || fervor.Fervor < groundFervor) return null;
            SpellModifiers m = context.Modifiers;
            float dps = DamageAt(context.Rank) * m.damageMultiplier * groundFraction;
            bool burned = false;
            return hit =>
            {
                if (burned || hit == null) return;
                burned = true;
                Vector3 at = hit.transform.position;
                SpellLook.Play(SpellLookKind.Zone, m.damageType, caster, at, Vector3.zero, groundRadius, groundSeconds);
                GroundPulse.Run(groundSeconds, 0.5f, () =>
                {
                    if (caster == null) return;
                    s_Units.Clear();
                    foreach (Unit u in Unit.All)
                    {
                        if (!u.IsTargetable || !u.IsEnemyOf(caster) || u.IsStructure) continue;
                        Vector3 d = u.transform.position - at;
                        d.y = 0f;
                        if (d.magnitude - u.radius <= groundRadius) s_Units.Add(u);
                    }
                    foreach (Unit u in s_Units) u.TakeDamage(dps * 0.5f, caster, m.damageType);
                });
            };
        }

        public override string Describe(int rank, in SpellModifiers m) =>
            base.Describe(rank, m) + $" · at {groundFervor:0}+ Fervor it leaves burning ground for {groundSeconds:0.#}s";
    }
}
