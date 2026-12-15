using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Cold Front (Mirela): enemies within `range` of her ice (IceWall) are slowed and take more from her spells
    // (SpellHit.Deal asks SpellMultiplier). Talent hooks: coldfront_slow (added to the slow), coldfront_bonus.
    [RequireComponent(typeof(Unit))]
    public class ColdFrontPassive : MonoBehaviour
    {
        public float range = 1.5f;
        [Tooltip("0.2 = 20% slower.")] public float slow = 0.2f;
        [Tooltip("0.1 = 10% more from her spells.")] public float spellBonus = 0.1f;
        public float checkEvery = 0.2f;

        Unit _unit;
        float _next;

        void Awake() => _unit = GetComponent<Unit>();

        void Update()
        {
            if (Net.NetSession.IsRemoteClient || Time.time < _next || IceWall.All.Count == 0) return;
            _next = Time.time + checkEvery;
            float strength = slow + HeroAscension.Hook(_unit, "coldfront_slow");
            foreach (Unit u in Unit.All)
            {
                if (!u.IsTargetable || !u.IsEnemyOf(_unit) || u.IsStructure) continue;
                if (IceWall.Near(_unit, u, range)) Slow.Apply(u, strength, checkEvery + 0.2f);
            }
        }

        // Multiplies a spell hit from `caster` on `target`: more next to the caster's ice (1 = no change).
        public static float SpellMultiplier(Unit caster, Unit target)
        {
            if (caster == null || target == null || IceWall.All.Count == 0 || !caster.TryGetComponent(out ColdFrontPassive p)) return 1f;
            return IceWall.Near(caster, target, p.range) ? 1f + p.spellBonus + HeroAscension.Hook(caster, "coldfront_bonus") : 1f;
        }
    }
}
