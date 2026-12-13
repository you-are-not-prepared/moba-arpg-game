using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // A thin bar under a hero that fills while one of its hold-to-charge spells (ChargedSpell) charges. Runs on every
    // client from the open recast, so allies and enemies see the charge too. Turns gold when full.
    [RequireComponent(typeof(Unit))]
    public class ChargeBar : MonoBehaviour
    {
        Unit _unit;
        AbilityCaster _caster;
        LineRenderer _bar;
        float _since = -1f;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _caster = GetComponent<AbilityCaster>();
        }

        void Update()
        {
            ChargedSpell charging = null;
            int slot = -1;
            if (_caster != null)
                for (int i = 0; i < AbilityCaster.SlotCount && charging == null; i++)
                    if (_caster.GetSlot(i).ability is ChargedSpell spell && _caster.HasRecast(i))
                    {
                        charging = spell;
                        slot = i;
                    }
            if (charging == null)
            {
                _since = -1f;
                if (_bar != null) _bar.enabled = false;
                return;
            }
            if (_since < 0f) _since = Time.time;
            // Quickdraw: mods are synced, so every client knows the faster charge.
            float seconds = charging.chargeSeconds * Mathf.Max(0.3f, 1f - _caster.ChannelSpeedOf(slot));
            float fraction = Mathf.Clamp01((Time.time - _since) / seconds);
            if (_bar == null)
            {
                var go = new GameObject("ChargeBar");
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
