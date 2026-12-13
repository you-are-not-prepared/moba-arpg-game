using UnityEngine;

namespace Moba
{
    // The shared shape of a simple timed status (Wither, Hex): one component per unit, re-applying keeps the longer
    // time, structures are immune, a ring shows while it lasts, and game-server clients just mirror the server's flag.
    // `crowdControl` statuses go through CrowdControl.Duration (Unstoppable, Still Mind); add new ones to CrowdControl's
    // lists too so the cleanse and Unstoppable remove them.
    public abstract class TimedStatus<T> : MonoBehaviour where T : TimedStatus<T>
    {
        protected float Remaining;
        // Whether Began ran without Ended since (a new component starts enabled, so `enabled` can't tell).
        bool _on;
        StatusRing _ring;
        bool _ringShown;

        protected abstract string RingName { get; }
        protected abstract Color RingColor { get; }

        // Puts the status on `target` for `seconds` (crowd control is shortened or blocked first). Null if it didn't land.
        protected static T Put(Unit target, float seconds, bool crowdControl)
        {
            if (target == null || !target.IsAlive || seconds <= 0f || target.IsStructure) return null;
            if (crowdControl) seconds = CrowdControl.Duration(target, seconds);
            if (seconds <= 0f) return null;
            T status = target.TryGetComponent(out T existing) ? existing : target.gameObject.AddComponent<T>();
            status.Remaining = Mathf.Max(status.Remaining, seconds);
            status.TurnOn();
            return status;
        }

        public static bool Has(Unit unit) =>
            unit != null && unit.TryGetComponent(out T status) && status.enabled && status.Remaining > 0f;

        public static bool Clear(Unit unit)
        {
            if (!Has(unit)) return false;
            unit.GetComponent<T>().End();
            return true;
        }

        // Game-server clients: on for as long as the server says.
        public static void SetFromServer(Unit unit, bool on)
        {
            if (!unit.TryGetComponent(out T status))
            {
                if (!on) return;
                status = unit.gameObject.AddComponent<T>();
            }
            if (on == (status.enabled && status.Remaining > 0f)) return;
            if (!on)
            {
                status.End();
                return;
            }
            status.Remaining = float.PositiveInfinity;
            status.TurnOn();
        }

        void TurnOn()
        {
            enabled = true;
            if (_on) return;
            _on = true;
            Began();
        }

        protected virtual void Began() { }
        protected virtual void Ended() { }

        void End()
        {
            Remaining = 0f;
            enabled = false;
        }

        protected virtual void OnDisable()
        {
            ShowRing(false);
            if (!_on) return;
            _on = false;
            Ended();
        }

        protected virtual void Update()
        {
            ShowRing(true);
            _ring?.Tick();
            Remaining -= Time.deltaTime;
            if (Remaining <= 0f) End();
        }

        void ShowRing(bool on)
        {
            if (on && _ring == null) _ring = new StatusRing(GetComponent<Unit>(), RingName, RingColor, 0.55f, pulse: 0.12f);
            if (_ring != null && on != _ringShown) _ring.Show(_ringShown = on);
        }
    }
}
