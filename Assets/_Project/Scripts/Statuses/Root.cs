using UnityEngine;

namespace Moba
{
    // Rooted units can't move (walk, dash or leap) but can still attack and cast. Structures are immune.
    // Re-applying keeps the longer duration.
    [DisallowMultipleComponent]
    public class Root : MonoBehaviour
    {
        float _remaining;
        StatusRing _ring;

        public static void Apply(Unit target, float duration)
        {
            if (target == null || !target.IsAlive || duration <= 0f) return;
            if (target.IsStructure) return;
            duration = CrowdControl.Duration(target, duration);
            if (duration <= 0f) return;
            Root root = Get(target);
            root._remaining = Mathf.Max(root._remaining, duration);
            root.enabled = true;
        }

        public static bool Clear(Unit unit)
        {
            if (!IsRooted(unit)) return false;
            unit.GetComponent<Root>().enabled = false;
            unit.GetComponent<Root>()._remaining = 0f;
            return true;
        }

        public static bool IsRooted(Unit unit) =>
            unit != null && unit.TryGetComponent(out Root root) && root.enabled && root._remaining > 0f;

        // Game-server clients: rooted for as long as the server says.
        public static void SetFromServer(Unit unit, bool rooted)
        {
            if (!rooted && !unit.TryGetComponent(out Root _)) return;
            Root root = Get(unit);
            root._remaining = rooted ? float.PositiveInfinity : 0f;
            root.enabled = rooted;
        }

        static Root Get(Unit unit) => unit.TryGetComponent(out Root root) ? root : unit.gameObject.AddComponent<Root>();

        void Awake()
        {
            _ring = new StatusRing(GetComponent<Unit>(), "Rooted", new Color(0.55f, 0.85f, 0.3f, 1f), 0.5f);
            enabled = false;
        }

        void OnEnable() => _ring?.Show(true);
        void OnDisable() => _ring?.Show(false);

        void Update()
        {
            _ring.Tick();
            _remaining -= Time.deltaTime;
            if (_remaining > 0f) return;
            _remaining = 0f;
            enabled = false;
        }
    }
}
