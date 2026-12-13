using UnityEngine;

namespace Moba
{
    // Cold Steel (Eira): her attacks on a slowed enemy deal more and make the slow last a little longer.
    // Talent hook: coldsteel_bonus.
    [RequireComponent(typeof(Unit))]
    public class ColdSteelPassive : MonoBehaviour
    {
        [Tooltip("0.15 = attacks on slowed enemies deal 15% more.")] public float bonus = 0.15f;
        public float extendSeconds = 0.5f;

        Unit _unit;
        Attacker _attacker;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _attacker = GetComponent<Attacker>();
        }

        void OnEnable() { if (_attacker != null) _attacker.Landed += OnLanded; }
        void OnDisable() { if (_attacker != null) _attacker.Landed -= OnLanded; }

        void OnLanded(Unit target)
        {
            if (Net.NetSession.IsRemoteClient || target == null || !target.IsAlive || !Slow.IsSlowed(target)) return;
            float extra = _attacker.TotalDamage * (bonus + HeroAscension.Hook(_unit, "coldsteel_bonus"));
            target.TakeDamage(extra, _unit, _unit.baseDamageType);
            Slow.Extend(target, extendSeconds);
        }
    }
}
