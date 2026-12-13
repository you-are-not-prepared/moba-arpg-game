using UnityEngine;

namespace Moba.Abilities
{
    // Halvard's Storm Hammer: a projectile; if it hits something, casting again within `recastSeconds` dashes the caster
    // to that target and strikes it again for `recastFraction` of the damage.
    [CreateAssetMenu(menuName = "MOBA/Spells/Storm Hammer Spell", fileName = "StormHammerSpell")]
    public class StormHammerSpell : ProjectileSpell
    {
        public float recastSeconds = 3f;
        public float recastFraction = 0.5f;
        [Tooltip("The dash gives up if the target got further than this.")] public float recastRange = 14f;

        public override void Execute(in AbilityCastContext context)
        {
            base.Execute(context);
            AbilityCastContext first = context;
            Unit caster = context.Caster;
            float flight = maxDistance / Mathf.Max(1f, projectileSpeed) + 0.2f;
            float until = Time.time + flight;
            void OnHit(Unit c, Unit target, float dealt)
            {
                if (c != caster || Time.time > until) return;
                SpellEvents.Hit -= OnHit;
                if (target == null || !target.IsAlive || target.IsStructure) return;
                float damage = DamageAt(first.Rank) * first.Modifiers.damageMultiplier * recastFraction;
                first.Abilities.OpenRecast(first.Slot, recastSeconds, second => DashTo(second, target, damage), first);
            }
            SpellEvents.Hit += OnHit;
            Delayed.Run(flight, () => SpellEvents.Hit -= OnHit);
        }

        void DashTo(in AbilityCastContext context, Unit target, float damage)
        {
            Unit caster = context.Caster;
            if (caster == null || target == null || !target.IsTargetable || caster.EdgeDistanceTo(target) > recastRange) return;
            SpellModifiers m = context.Modifiers;
            Vector3 d = caster.transform.position - target.transform.position;
            d.y = 0f;
            Vector3 to = target.transform.position + (d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward) * (target.radius + caster.radius + 0.2f);
            SpellLook.Play(SpellLookKind.Line, m.damageType, caster, caster.transform.position, to - caster.transform.position, 0.5f, 0f);
            Leap.Perform(caster, to, 0.2f, 0.3f, () =>
            {
                if (caster == null || !caster.IsAlive || target == null || !target.IsTargetable) return;
                SpellLook.Play(SpellLookKind.Explosion, m.damageType, caster, target.transform.position, Vector3.zero, 1.2f, 0f);
                SpellHit.Deal(caster, target, damage, m, caster.transform.position);
            });
        }

        public override string Describe(int rank, in SpellModifiers m) =>
            base.Describe(rank, m) + $" · cast again within {recastSeconds:0.#}s to dash to what it hit and strike it for {recastFraction * 100f:0}%";
    }
}
