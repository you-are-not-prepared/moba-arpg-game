using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Steady Aim (Sable): after standing still for `still` seconds, +`range` attack range and +`damage` attack damage
    // until she moves. Also draws the Long Draw bar under her while she draws (every client, from the open recast).
    // Talent hooks: steady_range (metres), steady_sooner (seconds).
    [RequireComponent(typeof(Unit))]
    public class SteadyAimPassive : MonoBehaviour
    {
        public float still = 1f;
        public float range = 2f;
        [Tooltip("0.15 = 15% more attack damage.")] public float damage = 0.15f;

        Unit _unit;
        Attacker _attacker;
        AbilityCaster _caster;
        Vector3 _last;
        float _stillFor;
        float _rangeAdded, _damageAdded;
        float _drawSince = -1f;
        LineRenderer _bar;

        public bool Steady => _rangeAdded > 0f;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _attacker = GetComponent<Attacker>();
            _caster = GetComponent<AbilityCaster>();
            _last = transform.position;
        }

        void Update()
        {
            UpdateBar();
            if (_attacker == null || Net.NetSession.IsRemoteClient) return;
            Vector3 d = transform.position - _last;
            d.y = 0f;
            _last = transform.position;
            if (d.sqrMagnitude > 0.0004f || !_unit.IsAlive)
            {
                _stillFor = 0f;
                Set(false);
                return;
            }
            _stillFor += Time.deltaTime;
            if (_stillFor >= Mathf.Max(0.1f, still - HeroAscension.Hook(_unit, "steady_sooner"))) Set(true);
        }

        void Set(bool on)
        {
            if (on == Steady) return;
            if (on)
            {
                _rangeAdded = range + HeroAscension.Hook(_unit, "steady_range");
                _damageAdded = _attacker.damage * damage;
                _attacker.range += _rangeAdded;
                _attacker.damage += _damageAdded;
            }
            else
            {
                _attacker.range -= _rangeAdded;
                _attacker.damage -= _damageAdded;
                _rangeAdded = _damageAdded = 0f;
            }
        }

        void OnDisable() { if (_attacker != null) Set(false); }

        // A thin bar under her that fills over the draw.
        void UpdateBar()
        {
            bool drawing = false;
            float seconds = 1.5f;
            if (_caster != null && _caster.GetSlot(0).ability is LongDrawSpell draw && _caster.HasRecast(0))
            {
                drawing = true;
                seconds = draw.drawSeconds;
            }
            if (!drawing)
            {
                _drawSince = -1f;
                if (_bar != null) _bar.enabled = false;
                return;
            }
            if (_drawSince < 0f) _drawSince = Time.time;
            float fraction = Mathf.Clamp01((Time.time - _drawSince) / seconds);
            if (_bar == null)
            {
                var go = new GameObject("DrawBar");
                go.transform.SetParent(transform, false);
                _bar = go.AddComponent<LineRenderer>();
                _bar.sharedMaterial = SpellLook.Lines;
                _bar.positionCount = 2;
                _bar.widthMultiplier = 0.12f;
                _bar.useWorldSpace = true;
                _bar.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            _bar.enabled = _unit.IsVisibleToPlayer;
            Color c = fraction >= 1f ? new Color(1f, 0.8f, 0.3f) : new Color(0.75f, 0.85f, 1f);
            _bar.startColor = _bar.endColor = c;
            Vector3 left = transform.position + new Vector3(-0.6f, 0.08f, -_unit.radius - 0.3f);
            _bar.SetPosition(0, left);
            _bar.SetPosition(1, left + Vector3.right * 1.2f * Mathf.Max(0.02f, fraction));
        }
    }
}
