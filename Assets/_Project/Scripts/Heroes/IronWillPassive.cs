using UnityEngine;

namespace Moba
{
    // Iron Will (Dagna): when a stun, root or taunt on her ends she is Unstoppable for a moment (with a cooldown), and
    // she takes less damage while Unstoppable. Talent hooks: ironwill_seconds, ironwill_sooner, ironwill_reduction.
    [RequireComponent(typeof(Unit))]
    public class IronWillPassive : MonoBehaviour, IDamageAbsorber
    {
        public float seconds = 2f;
        public float cooldown = 12f;
        [Tooltip("0.1 = 10% less damage while Unstoppable.")] public float reduction = 0.1f;

        Unit _unit;
        bool _wasHeld;
        float _ready;

        void Awake() => _unit = GetComponent<Unit>();
        void OnEnable() => _unit.AddAbsorber(this);
        void OnDisable() => _unit.RemoveAbsorber(this);

        void Update()
        {
            bool held = Stun.IsStunned(_unit) || Root.IsRooted(_unit) || Taunt.IsTaunted(_unit);
            if (_wasHeld && !held && _unit.IsAlive && Time.time >= _ready)
            {
                Unstoppable.Apply(_unit, seconds + HeroAscension.Hook(_unit, "ironwill_seconds"));
                _ready = Time.time + cooldown - HeroAscension.Hook(_unit, "ironwill_sooner");
            }
            _wasHeld = held;
        }

        public float Absorb(float amount, Unit source) =>
            Unstoppable.IsUnstoppable(_unit) ? amount * Mathf.Max(0f, 1f - reduction - HeroAscension.Hook(_unit, "ironwill_reduction")) : amount;

        // For the HUD and bots: when Iron Will can trigger again.
        public bool Ready => Time.time >= _ready;
    }
}
