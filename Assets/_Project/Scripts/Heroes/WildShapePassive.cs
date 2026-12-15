using Moba.Abilities;
using Moba.Net;
using UnityEngine;

namespace Moba
{
    // Wild Shape (Fen): he is a Bear (takes `bearReduction` less damage, regenerates `bearRegen` of max health a second,
    // `bearSlow` slower) or a Wolf (`wolfAttackSpeed` faster attacks, `wolfSpeed` faster, takes `wolfVulnerable` more).
    // He starts as a Bear; Shift (his Q) changes form after each cast, at most once every `lockSeconds`. Primal Fury (a
    // "primal_fury" marker) gives him both forms' strengths. The form goes to clients in NetworkHero's hero bits, for
    // the look (a bigger, darker Bear; a smaller, quicker Wolf).
    // Talent hooks: bear_more (reduction), wolf_more (attack speed), form_sooner (seconds off the lock).
    [RequireComponent(typeof(Unit))]
    public class WildShapePassive : MonoBehaviour, IHeroState
    {
        public const string PrimalFury = "primal_fury";
        const string FormKey = "wild_shape";

        public float bearReduction = 0.15f;
        public float bearRegen = 0.01f;
        public float bearSlow = 0.1f;
        public float wolfAttackSpeed = 0.25f;
        public float wolfSpeed = 0.1f;
        public float wolfVulnerable = 0.1f;
        public float lockSeconds = 4f;

        Unit _unit;
        bool _wolf;
        float _lockedUntil, _nextRefresh;
        Vector3 _baseScale;
        bool _scaled;

        public bool IsWolf => _wolf;
        public bool InFury => TimedBuff.Has(_unit, PrimalFury);

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _baseScale = transform.localScale;
        }

        void Start() => ShowForm();

        // Shift was cast: change form unless it changed too recently.
        public void Shifted()
        {
            if (Time.time < _lockedUntil) return;
            _wolf = !_wolf;
            _lockedUntil = Time.time + Mathf.Max(0.5f, lockSeconds - HeroAscension.Hook(_unit, "form_sooner"));
            _nextRefresh = 0f;
            SpellLook.Play(SpellLookKind.Pulse, DamageType.Nature, _unit, _unit.transform.position, Vector3.zero, 1.5f, 0f);
            ShowForm();
        }

        void Update()
        {
            if (NetSession.IsRemoteClient || !_unit.IsAlive || Time.time < _nextRefresh) return;
            _nextRefresh = Time.time + 0.5f;
            bool fury = InFury;
            bool bear = fury || !_wolf, wolf = fury || _wolf;
            var stats = new TimedBuff.Stats
            {
                DamageReduction = (bear ? bearReduction + HeroAscension.Hook(_unit, "bear_more") : 0f) - (wolf && !fury ? wolfVulnerable : 0f),
                HealthPerSecond = bear ? _unit.maxHealth * bearRegen : 0f,
                AttackSpeed = wolf ? wolfAttackSpeed + HeroAscension.Hook(_unit, "wolf_more") : 0f,
                MoveSpeed = (wolf ? wolfSpeed : 0f) - (bear && !fury ? bearSlow : 0f),
            };
            TimedBuff.Apply(_unit, FormKey, 1f, stats, showRing: false);
        }

        void ShowForm()
        {
            transform.localScale = _baseScale * (_wolf ? 0.9f : 1.12f);
            _scaled = true;
        }

        void OnDisable()
        {
            if (_scaled) transform.localScale = _baseScale;
        }

        public int ReadState() => _wolf ? 1 : 0;

        public void WriteState(int bits)
        {
            bool wolf = (bits & 1) != 0;
            if (wolf == _wolf && _scaled) return;
            _wolf = wolf;
            ShowForm();
        }
    }
}
