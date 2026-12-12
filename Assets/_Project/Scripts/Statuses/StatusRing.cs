using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // A glowing ring on the ground under a unit that shows a status (rooted, taunted, a buff...). It follows the unit
    // and is hidden whenever the unit is (fog of war, stealth).
    public sealed class StatusRing
    {
        readonly Unit _unit;
        readonly Transform _ring;
        readonly Renderer _renderer;
        readonly float _size;
        readonly float _pulse;

        // `size` is the diameter added to the unit's own footprint; `pulse` makes it breathe by that much.
        public StatusRing(Unit unit, string name, Color color, float size, float height = 0.04f, float pulse = 0f)
        {
            _unit = unit;
            _size = unit.radius * 2f + size;
            _pulse = pulse;
            _ring = SpellLook.Part(unit.transform, PrimitiveType.Cylinder, new Vector3(0f, height, 0f),
                new Vector3(_size, 0.01f, _size), SpellLook.Ring(color));
            _ring.name = name;
            _renderer = _ring.GetComponent<Renderer>();
            _ring.gameObject.SetActive(false);
        }

        public void Show(bool shown)
        {
            if (_ring != null && _ring.gameObject.activeSelf != shown) _ring.gameObject.SetActive(shown);
        }

        // Call every frame while shown.
        public void Tick()
        {
            if (_ring == null || !_ring.gameObject.activeSelf) return;
            _renderer.enabled = _unit.IsVisibleToPlayer && _unit.IsAlive;
            if (_pulse <= 0f) return;
            float d = _size + _pulse * Mathf.Sin(Time.time * 8f);
            _ring.localScale = new Vector3(d, 0.01f, d);
        }
    }
}
