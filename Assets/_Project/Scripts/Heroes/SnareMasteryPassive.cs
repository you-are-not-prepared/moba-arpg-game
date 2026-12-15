using System.Collections.Generic;
using UnityEngine;

namespace Moba
{
    // Snare Mastery (Ottar): an enemy caught in his traps is revealed to his team (Mark) and takes more damage from him
    // for a while. Talent hooks: snare_seconds (added to the time), snare_bonus (added to the bonus).
    [RequireComponent(typeof(Unit))]
    public class SnareMasteryPassive : MonoBehaviour, IOutgoingDamageModifier
    {
        public float seconds = 4f;
        [Tooltip("0.15 = trapped enemies take 15% more from him.")] public float damageBonus = 0.15f;

        Unit _unit;
        readonly Dictionary<Unit, float> _caught = new();

        void Awake() => _unit = GetComponent<Unit>();
        void OnEnable() => _unit.AddDamageModifier(this);
        void OnDisable() => _unit.RemoveDamageModifier(this);

        // A trap of `owner`'s caught `target`.
        public static void Caught(Unit owner, Unit target)
        {
            if (owner == null || target == null || !owner.TryGetComponent(out SnareMasteryPassive p)) return;
            float time = p.seconds + HeroAscension.Hook(owner, "snare_seconds");
            Mark.Apply(target, owner.team, time);
            p._caught[target] = Time.time + time;
        }

        public float ModifyOutgoingDamage(Unit target, float amount)
        {
            if (target == null || !_caught.TryGetValue(target, out float until)) return amount;
            if (Time.time > until)
            {
                _caught.Remove(target);
                return amount;
            }
            return amount * (1f + damageBonus + HeroAscension.Hook(_unit, "snare_bonus"));
        }
    }
}
