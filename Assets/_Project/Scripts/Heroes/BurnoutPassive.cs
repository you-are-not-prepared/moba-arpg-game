using Moba.Abilities;
using Moba.Net;
using UnityEngine;

namespace Moba
{
    // Burnout (Varga): she has Fervor (0-100) instead of mana; AbilityCaster keeps it in its mana pool. Each cast adds
    // half its mana cost. After `coolDelay` seconds without casting it cools `coolPerSecond`. Every point is
    // `bonusPerPoint` more spell damage (SpellHit.Deal asks SpellMultiplier). Reaching 100 burns her out: no casting for
    // `burnoutSeconds`, she takes `burnoutDamage` of her max health as Fire damage, and Fervor drops to `afterBurnout`.
    // Wildfire (a "wildfire" marker) keeps her from burning out and doubles the bonus.
    // Talent hooks: fervor_bonus (per point), fervor_cooling (fraction faster), burnout_shorter (seconds).
    // Clients get the burned-out flag through NetworkHero's hero bits (the Fervor itself is the synced mana).
    [RequireComponent(typeof(Unit))]
    public class BurnoutPassive : MonoBehaviour, IHeroState
    {
        public const float FervorPerMana = 0.5f;
        public const string Wildfire = "wildfire";

        public float coolDelay = 1.5f;
        public float coolPerSecond = 10f;
        [Tooltip("0.003 = 0.3% more spell damage per Fervor.")] public float bonusPerPoint = 0.003f;
        public float burnoutSeconds = 2.5f;
        [Tooltip("Of her max health, as Fire damage.")] public float burnoutDamage = 0.05f;
        public float afterBurnout = 50f;

        Unit _unit;
        AbilityCaster _caster;
        float _lastCast = -100f;
        float _burnedOutUntil;
        bool _burnedOutFromServer;
        StatusRing _ring;
        bool _ringShown;

        public float Fervor => _caster != null ? _caster.Mana : 0f;
        public bool BurnedOut => NetSession.IsRemoteClient ? _burnedOutFromServer : Time.time < _burnedOutUntil;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _caster = GetComponent<AbilityCaster>();
            if (_caster != null) _caster.UseFervor(this);
        }

        // A cast added `amount` Fervor (AbilityCaster.TryCast).
        public void Add(float amount)
        {
            _lastCast = Time.time;
            if (_caster == null || amount <= 0f || NetSession.IsRemoteClient) return;
            float next = Fervor + amount;
            if (next >= _caster.maxMana && TimedBuff.Has(_unit, Wildfire)) next = _caster.maxMana - 0.1f;
            _caster.SetFervor(next);
            if (next >= _caster.maxMana) BurnOut();
        }

        // Supernova spends it all.
        public void Spend() => _caster?.SetFervor(0f);

        void BurnOut()
        {
            _burnedOutUntil = Time.time + Mathf.Max(0.5f, burnoutSeconds - HeroAscension.Hook(_unit, "burnout_shorter"));
            _caster.SetFervor(afterBurnout);
            SpellLook.Play(SpellLookKind.Explosion, DamageType.Fire, _unit, _unit.transform.position, Vector3.zero, 1.5f, 0f);
            _unit.TakeDamage(_unit.maxHealth * burnoutDamage, null, DamageType.Fire);
        }

        void Update()
        {
            ShowRing(BurnedOut);
            if (_caster == null || NetSession.IsRemoteClient || !_unit.IsAlive) return;
            // Wildfire ended with her at the top: she burns out now.
            if (!BurnedOut && Fervor >= _caster.maxMana - 0.15f && !TimedBuff.Has(_unit, Wildfire)) BurnOut();
            if (Time.time - _lastCast < coolDelay || Fervor <= 0f) return;
            float rate = coolPerSecond * (1f + HeroAscension.Hook(_unit, "fervor_cooling"));
            _caster.SetFervor(Fervor - rate * Time.deltaTime);
        }

        void ShowRing(bool on)
        {
            if (on && _ring == null) _ring = new StatusRing(_unit, "Burned out", new Color(1f, 0.35f, 0.05f, 1f), 0.75f, pulse: 0.15f);
            if (_ring == null) return;
            if (on != _ringShown) _ring.Show(_ringShown = on);
            if (on) _ring.Tick();
        }

        // Spell damage from `caster` (1 = no change).
        public static float SpellMultiplier(Unit caster)
        {
            if (caster == null || !caster.TryGetComponent(out BurnoutPassive p)) return 1f;
            float per = p.bonusPerPoint + HeroAscension.Hook(caster, "fervor_bonus");
            if (TimedBuff.Has(caster, Wildfire)) per *= 2f;
            return 1f + p.Fervor * per;
        }

        public int ReadState() => BurnedOut ? 1 : 0;
        public void WriteState(int bits) => _burnedOutFromServer = (bits & 1) != 0;
    }
}
