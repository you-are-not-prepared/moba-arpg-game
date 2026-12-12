using System.Collections.Generic;
using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Bulwark (Torvald): allied heroes near him take part of their damage off; he takes that part instead, through his
    // own resistances (Unit.TakeSharedDamage). A gold tether shows who he covered. Added by HeroDefinition.ApplyTo;
    // talents raise the share and the range.
    [RequireComponent(typeof(Unit))]
    public class BulwarkPassive : MonoBehaviour
    {
        static readonly List<BulwarkPassive> s_All = new();

        [Tooltip("0.15 = covered allies take 15% less; Torvald takes that 15%.")]
        public float share = 0.15f;
        [Tooltip("Edge-to-edge distance an ally must be within to be covered.")]
        public float range = 5f;

        Unit _unit;
        readonly Dictionary<Unit, float> _lastTether = new();

        void Awake() => _unit = GetComponent<Unit>();
        void OnEnable() => s_All.Add(this);
        void OnDisable() => s_All.Remove(this);

        // Called by Unit.TakeDamage for a hero hit by an enemy: hands the share of `amount` to the nearest Bulwark ally in
        // range and returns what the hero still takes.
        public static float TakeShare(Unit victim, float amount, Unit source, DamageType type)
        {
            BulwarkPassive best = null;
            float bestDistance = float.MaxValue;
            foreach (BulwarkPassive b in s_All)
            {
                if (b._unit == victim || b._unit.team != victim.team || !b._unit.IsTargetable || b.share <= 0f) continue;
                float d = b._unit.EdgeDistanceTo(victim);
                if (d > b.range || d >= bestDistance) continue;
                best = b;
                bestDistance = d;
            }
            if (best == null) return amount;
            float taken = amount * Mathf.Clamp01(best.share);
            best._unit.TakeSharedDamage(taken, source, type);
            best.ShowTether(victim);
            return amount - taken;
        }

        void ShowTether(Unit ally)
        {
            float now = Time.time;
            if (_lastTether.TryGetValue(ally, out float last) && now - last < 0.5f) return;
            _lastTether[ally] = now;
            SpellLook.Play(SpellLookKind.Tether, DamageType.Physical, _unit, ally.transform.position, Vector3.zero, 0f, 0f);
        }
    }
}
