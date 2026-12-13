using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Absorbs damage before health does (Ward), for a while. When it breaks or runs out it can burst on the enemies
    // around it for a share of its size. A new shield replaces the old one. Shown as a bubble around the unit and,
    // on the health bar, as a white extension (Hud reads AmountOf).
    [DisallowMultipleComponent]
    public class Shield : MonoBehaviour, IDamageAbsorber
    {
        Unit _unit;
        Unit _caster;
        DamageType _type;
        float _amount, _size, _remaining;
        float _burstFraction, _burstRadius;
        bool _fromServer;
        Transform _bubble;
        Renderer _bubbleRenderer;

        public static void Apply(Unit target, Unit caster, float amount, float duration, DamageType type,
            float burstFraction = 0f, float burstRadius = 0f)
        {
            if (target == null || !target.IsAlive || amount <= 0f || duration <= 0f) return;
            amount *= RenewalPassive.Multiplier(caster, target) * Wither.HealingMultiplier(target);
            Shield s = Get(target);
            s._fromServer = false;
            s._caster = caster;
            s._type = type;
            s._amount = s._size = amount;
            s._remaining = duration;
            s._burstFraction = burstFraction;
            s._burstRadius = burstRadius;
            s.enabled = true;
        }

        public static float AmountOf(Unit unit) =>
            unit != null && unit.TryGetComponent(out Shield s) && s.enabled ? s._amount : 0f;

        // Game-server clients: the server's current amount (0 = none).
        public static void SetFromServer(Unit unit, float amount)
        {
            if (amount <= 0f && !unit.TryGetComponent(out Shield _)) return;
            Shield s = Get(unit);
            s._fromServer = true;
            s._amount = amount;
            s._remaining = float.PositiveInfinity;
            s.enabled = amount > 0f;
        }

        static Shield Get(Unit unit) => unit.TryGetComponent(out Shield s) ? s : unit.gameObject.AddComponent<Shield>();

        void Awake()
        {
            _unit = GetComponent<Unit>();
            enabled = false;
        }

        void OnEnable()
        {
            if (!_fromServer) _unit.AddAbsorber(this);
            if (_bubble == null)
            {
                Color color = SpellLook.ColorsOf(_caster != null ? _caster : _unit)[1];
                float d = _unit.radius * 2f + 1f;
                _bubble = SpellLook.Part(transform, PrimitiveType.Sphere, new Vector3(0f, _unit.barHeight * 0.45f, 0f),
                    new Vector3(d, _unit.barHeight * 0.75f, d), SpellLook.Bubble(color));
                _bubble.name = "Shield";
                _bubbleRenderer = _bubble.GetComponent<Renderer>();
            }
            _bubble.gameObject.SetActive(true);
        }

        void OnDisable()
        {
            _unit.RemoveAbsorber(this);
            _amount = 0f;
            if (_bubble != null) _bubble.gameObject.SetActive(false);
        }

        void Update()
        {
            if (_bubbleRenderer != null) _bubbleRenderer.enabled = _unit.IsVisibleToPlayer && _unit.IsAlive;
            if (_fromServer) return;
            _remaining -= Time.deltaTime;
            if (!_unit.IsAlive)
            {
                enabled = false;
                return;
            }
            if (_remaining <= 0f) End();
        }

        public float Absorb(float amount, Unit source)
        {
            if (!enabled || _fromServer) return amount;
            float taken = Mathf.Min(amount, _amount);
            _amount -= taken;
            if (_amount <= 0f) End();
            return amount - taken;
        }

        void End()
        {
            enabled = false;
            if (_burstFraction <= 0f || _burstRadius <= 0f || _caster == null || !_unit.IsAlive) return;
            SpellModifiers m = SpellModifiers.None;
            m.damageType = _type;
            Vector3 center = transform.position;
            SpellLook.Play(SpellLookKind.Pulse, _type, _caster, center, Vector3.zero, _burstRadius, 0f);
            SpellArea.Circle(_caster, center, _burstRadius, _size * _burstFraction, m);
        }
    }
}
