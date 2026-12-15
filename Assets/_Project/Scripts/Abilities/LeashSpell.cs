using UnityEngine;

namespace Moba.Abilities
{
    // Leash (shop): a projectile for enemy heroes only (heroesOnly). The hero hit is tethered to the caster for
    // `tetherSeconds`; if it is still within `tetherRange` when that ends, it takes `again` of the damage again and is
    // stunned `stun`. Further away (or cleansed, Unstoppable, the caster dead) the tether snaps.
    [CreateAssetMenu(menuName = "MOBA/Spells/Leash Spell", fileName = "LeashSpell")]
    public class LeashSpell : ProjectileSpell
    {
        public float tetherSeconds = 2f;
        public float tetherRange = 7f;
        [Tooltip("Of the hit's damage, dealt again when the tether holds.")] public float again = 0.5f;
        public float stun = 1f;

        public override SpellTraits Traits => base.Traits | SpellTraits.Controls;

        protected override System.Action<Unit> DirectHitCallback(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            SpellModifiers m = context.Modifiers;
            float damage = DamageAt(context.Rank) * m.damageMultiplier * again;
            float hold = m.Control(stun + HeroAscension.StunBonusOf(caster));
            float seconds = m.Duration(tetherSeconds);
            return hit =>
            {
                if (hit == null || !hit.IsAlive || caster == null) return;
                Tether.Apply(hit, caster, "leash", tetherRange, seconds, held =>
                {
                    if (held == null || !held.IsAlive || caster == null) return;
                    SpellHit.Deal(caster, held, damage, m, caster.transform.position);
                    if (held.IsAlive) Stun.Apply(held, hold);
                }, type: m.damageType);
            };
        }

        public override string Describe(int rank, in SpellModifiers m) =>
            base.Describe(rank, m) + $" · tethers the hero for {m.Duration(tetherSeconds):0.#}s: still within {tetherRange:0}m at the end, " +
            $"it takes {again * 100f:0}% again and is stunned {m.Control(stun):0.##}s; further away, it snaps";
    }
}
