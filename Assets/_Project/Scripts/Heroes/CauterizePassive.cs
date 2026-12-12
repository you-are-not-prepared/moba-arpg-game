using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Cauterize (Oren): the burns he deals heal him for `fraction` of the damage they do (see Burning). Orange sparks
    // fly from the burning enemy to him, at most every `LookInterval` per enemy. Added by HeroDefinition.ApplyTo.
    [RequireComponent(typeof(Unit))]
    public class CauterizePassive : MonoBehaviour
    {
        const float LookInterval = 0.5f;

        [Tooltip("0.5 = his burns heal him for half the damage they deal.")]
        public float fraction = 0.5f;

        Unit _unit;
        readonly System.Collections.Generic.Dictionary<Unit, float> _lastLook = new();

        void Awake() => _unit = GetComponent<Unit>();

        // A burn this hero set dealt `dealt` damage to `victim`.
        public void BurnDealt(Unit victim, float dealt)
        {
            if (dealt <= 0f || fraction <= 0f || !_unit.IsAlive) return;
            _unit.Heal(dealt * fraction);
            if (victim == null || (_lastLook.TryGetValue(victim, out float t) && Time.time - t < LookInterval)) return;
            _lastLook[victim] = Time.time;
            SpellLook.Play(SpellLookKind.Tether, DamageType.Fire, _unit, victim.transform.position, Vector3.zero, 0f, 0f);
        }
    }
}
