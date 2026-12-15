using System.Collections.Generic;
using UnityEngine;

namespace Moba
{
    // Still Mind (Wren): crowd control on her and allied heroes within `range` lasts shorter (CrowdControl.Duration
    // asks MultiplierFor when a stun, root, slow, taunt, silence or Chill lands). Talent hooks: stillmind_more (added to
    // the reduction), stillmind_range.
    [RequireComponent(typeof(Unit))]
    public class StillMindPassive : MonoBehaviour
    {
        [Tooltip("0.2 = crowd control 20% shorter.")] public float reduction = 0.2f;
        public float range = 6f;

        static readonly List<StillMindPassive> s_All = new();
        Unit _unit;

        void Awake() => _unit = GetComponent<Unit>();
        void OnEnable() => s_All.Add(this);
        void OnDisable() => s_All.Remove(this);

        // Multiplies crowd-control durations on `target` (1 = no change; the strongest Still Mind nearby counts).
        public static float MultiplierFor(Unit target)
        {
            if (target == null || target.kind != UnitKind.Hero || s_All.Count == 0) return 1f;
            float best = 0f;
            foreach (StillMindPassive p in s_All)
            {
                if (p._unit == null || !p._unit.IsAlive || p._unit.team != target.team) continue;
                float range = p.range + HeroAscension.Hook(p._unit, "stillmind_range");
                if (p._unit != target && p._unit.EdgeDistanceTo(target) > range) continue;
                best = Mathf.Max(best, p.reduction + HeroAscension.Hook(p._unit, "stillmind_more"));
            }
            return Mathf.Clamp01(1f - best);
        }
    }
}
