using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Torvald's Bulwark range: a faint gold ring on the ground round him, as wide as the passive reaches (talents
    // widen it). Visual only, so it also runs on game-server clients. Added by HeroDefinition.ApplyTo.
    [RequireComponent(typeof(Unit))]
    public class BulwarkRing : MonoBehaviour, IVisualOnly
    {
        static readonly Color Gold = new(1f, 0.82f, 0.35f, 0.18f);

        Unit _unit;
        BulwarkPassive _bulwark;
        Transform _ring;
        Renderer _renderer;
        float _range = -1f;

        void Awake() => _unit = GetComponent<Unit>();

        void LateUpdate()
        {
            if (_bulwark == null && !TryGetComponent(out _bulwark)) return;
            if (_ring == null)
            {
                _ring = SpellLook.Part(transform, PrimitiveType.Cylinder, new Vector3(0f, 0.03f, 0f), Vector3.one,
                    SpellLook.Ring(Gold));
                _ring.name = "BulwarkRing";
                _renderer = _ring.GetComponent<Renderer>();
            }
            if (!Mathf.Approximately(_range, _bulwark.range))
            {
                // The passive measures edge to edge, so the ring sits at his edge plus the range.
                _range = _bulwark.range;
                float d = _unit.radius * 2f + _range * 2f;
                _ring.localScale = new Vector3(d, 0.01f, d);
            }
            _renderer.enabled = _unit.IsAlive && _unit.IsVisibleToPlayer;
        }
    }
}
