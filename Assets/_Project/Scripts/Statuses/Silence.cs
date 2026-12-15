using UnityEngine;

namespace Moba
{
    // Silenced units can't cast spells; they can still attack and move (Nyx's Ambush). Structures are immune.
    // Re-applying keeps the longer duration.
    [DisallowMultipleComponent]
    public class Silence : MonoBehaviour
    {
        float _remaining;

        public static void Apply(Unit target, float duration)
        {
            if (target == null || !target.IsAlive || duration <= 0f) return;
            if (target.IsStructure) return;
            duration = CrowdControl.Duration(target, duration);
            if (duration <= 0f) return;
            if (!target.TryGetComponent(out Silence silence)) silence = target.gameObject.AddComponent<Silence>();
            silence._remaining = Mathf.Max(silence._remaining, duration);
            silence.enabled = true;
        }

        public static bool Clear(Unit unit)
        {
            if (!IsSilenced(unit)) return false;
            Silence silence = unit.GetComponent<Silence>();
            silence._remaining = 0f;
            silence.enabled = false;
            return true;
        }

        public static bool IsSilenced(Unit unit) =>
            unit != null && unit.TryGetComponent(out Silence silence) && silence.enabled && silence._remaining > 0f;

        // Game-server clients: silenced for as long as the server says.
        public static void SetFromServer(Unit unit, bool silenced)
        {
            if (!unit.TryGetComponent(out Silence silence))
            {
                if (!silenced) return;
                silence = unit.gameObject.AddComponent<Silence>();
            }
            silence._remaining = silenced ? float.PositiveInfinity : 0f;
            silence.enabled = silenced;
        }

        void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining > 0f) return;
            _remaining = 0f;
            enabled = false;
        }
    }
}
