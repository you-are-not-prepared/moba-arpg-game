using UnityEngine;

namespace Moba
{
    // Renewal (Calla): her heals and shields on others are stronger, and an ally she cleanses also heals for each effect
    // removed. Talent hook: renewal_bonus.
    [RequireComponent(typeof(Unit))]
    public class RenewalPassive : MonoBehaviour
    {
        [Tooltip("0.15 = heals and shields on others 15% stronger.")] public float bonus = 0.15f;
        [Tooltip("Share of the ally's max health healed per effect a cleanse removes.")] public float healPerEffect = 0.04f;

        // How much stronger a heal or shield from `caster` on `target` is (1 = no change).
        public static float Multiplier(Unit caster, Unit target)
        {
            if (caster == null || target == null || caster == target || !caster.TryGetComponent(out RenewalPassive r)) return 1f;
            return 1f + r.bonus + HeroAscension.Hook(caster, "renewal_bonus");
        }

        // After `caster` cleansed `target` of `removed` effects.
        public static void Cleansed(Unit caster, Unit target, int removed)
        {
            if (removed <= 0 || caster == null || target == null || !caster.TryGetComponent(out RenewalPassive r)) return;
            target.Heal(target.maxHealth * r.healPerEffect * removed);
        }
    }
}
