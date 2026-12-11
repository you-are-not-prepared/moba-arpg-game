using UnityEngine;

namespace Moba
{
    // A spell's wind-up (Lance, Sunder): the caster stands still and can't attack or cast until it's over. Shown by the
    // spell itself; nothing to sync (the server runs it, clients see the hero stand still).
    [DisallowMultipleComponent]
    public class Channel : MonoBehaviour
    {
        float _remaining;

        public static void Begin(Unit unit, float seconds)
        {
            if (unit == null || !unit.IsAlive || seconds <= 0f) return;
            if (!unit.TryGetComponent(out Channel c)) c = unit.gameObject.AddComponent<Channel>();
            c._remaining = Mathf.Max(c._remaining, seconds);
            c.enabled = true;
        }

        public static bool IsChanneling(Unit unit) =>
            unit != null && unit.TryGetComponent(out Channel c) && c.enabled && c._remaining > 0f;

        void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining > 0f) return;
            _remaining = 0f;
            enabled = false;
        }
    }
}
