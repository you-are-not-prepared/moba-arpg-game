using System;
using UnityEngine;
using UnityEngine.AI;

namespace Moba
{
    // Moves a unit to a point in a quick arc (Oren's Blazing Leap), then calls `landed`. With no height it's a dash
    // (Charge) or forced movement (a pull or a push, see Push). The NavMeshAgent stops steering meanwhile and is warped
    // to the landing spot. A `stop` check can end it early where the unit is (Charge stopping at a hero). On a game
    // server the movement reaches clients through the position sync. Orders given during the leap wait until it lands.
    [DisallowMultipleComponent]
    public class Leap : MonoBehaviour
    {
        NavMeshAgent _agent;
        Vector3 _from, _to;
        float _time, _duration, _height;
        Action _landed;
        Func<bool> _stop;
        bool _forced, _carried;

        public static bool IsLeaping(Unit unit) => unit != null && unit.TryGetComponent(out Leap l) && l.enabled;

        // Its own leap or dash, not a push or pull.
        public static bool IsDashing(Unit unit) => IsLeaping(unit) && !unit.GetComponent<Leap>()._forced && !IsCarried(unit);

        // Riding a wind current (Skyreach): it can't act until it lands.
        public static bool IsCarried(Unit unit) => IsLeaping(unit) && unit.GetComponent<Leap>()._carried;

        // Carries a unit to `to` (a wind current). Nothing takes it off course: a push or pull waits for nobody in the air.
        public static void Carry(Unit unit, Vector3 to, float duration, float height)
        {
            Perform(unit, to, duration, height, null);
            if (IsLeaping(unit)) unit.GetComponent<Leap>()._carried = true;
        }

        public static void Perform(Unit unit, Vector3 to, float duration, float height, Action landed, Func<bool> stop = null)
        {
            if (unit == null || !unit.IsAlive) return;
            if (!unit.TryGetComponent(out Leap leap)) leap = unit.gameObject.AddComponent<Leap>();
            leap.Begin(to, duration, height, landed);
            leap._stop = stop;
            leap._forced = false;
            leap._carried = false;
        }

        // Forced movement (pulls, pushes) toward `to`, stopping where walkable ground ends. Skipped for structures,
        // rooted units and units already moving this way (so a push can't cancel someone's own leap). With `replacePush`
        // it takes over from a push already running (a Hook's pull beats the Air type effect's push).
        public static void Push(Unit unit, Vector3 to, float duration, bool replacePush = false)
        {
            if (unit == null || !unit.IsAlive || unit.IsStructure) return;
            if (IsLeaping(unit) && !(replacePush && unit.GetComponent<Leap>()._forced)) return;
            if (Unstoppable.IsUnstoppable(unit)) return;
            if (Root.IsRooted(unit) || !unit.TryGetComponent(out NavMeshAgent agent) || !agent.enabled) return;
            Vector3 from = unit.transform.position;
            if (NavMesh.Raycast(from, to, out NavMeshHit hit, NavMesh.AllAreas)) to = hit.position;
            else if (NavMesh.SamplePosition(to, out hit, 1f, NavMesh.AllAreas)) to = hit.position;
            else return;
            Perform(unit, to, duration, 0f, null);
            unit.GetComponent<Leap>()._forced = true;
        }

        void Awake() => _agent = GetComponent<NavMeshAgent>();

        void Begin(Vector3 to, float duration, float height, Action landed)
        {
            _from = transform.position;
            _to = to;
            _duration = Mathf.Max(0.05f, duration);
            _height = height;
            _time = 0f;
            _landed = landed;
            Vector3 facing = to - _from;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(facing);
            if (_agent != null && _agent.enabled)
            {
                _agent.ResetPath();
                _agent.updatePosition = false;
            }
            enabled = true;
        }

        void Update()
        {
            _time += Time.deltaTime;
            float p = Mathf.Clamp01(_time / _duration);
            transform.position = Vector3.Lerp(_from, _to, p) + Vector3.up * (Mathf.Sin(p * Mathf.PI) * _height);
            if (p < 1f && _stop != null && _stop())
            {
                Vector3 here = Vector3.Lerp(_from, _to, p);
                _to = NavMesh.SamplePosition(here, out NavMeshHit hit, 1.5f, NavMesh.AllAreas) ? hit.position : here;
                Land();
                return;
            }
            if (p < 1f) return;
            Land();
        }

        void Land()
        {
            enabled = false;
            // Land on walkable ground (a dash to a unit standing at a wall's edge, a leap onto an obstacle).
            if (NavMesh.SamplePosition(_to, out NavMeshHit ground, 2.5f, NavMesh.AllAreas)) _to = ground.position;
            else
                // Nothing to stand on there (open sky, deep water): the last ground on the way.
                for (float t = 0.95f; t >= 0f; t -= 0.05f)
                    if (NavMesh.SamplePosition(Vector3.Lerp(_from, _to, t), out ground, 1f, NavMesh.AllAreas))
                    {
                        _to = ground.position;
                        break;
                    }
            if (_agent != null && _agent.enabled)
            {
                _agent.updatePosition = true;
                _agent.Warp(_to);
            }
            transform.position = _to;
            Action landed = _landed;
            _landed = null;
            _stop = null;
            landed?.Invoke();
        }

        void OnDisable()
        {
            if (_agent != null && _agent.enabled) _agent.updatePosition = true;
        }
    }
}
