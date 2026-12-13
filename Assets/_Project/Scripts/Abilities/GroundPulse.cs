using System;
using UnityEngine;

namespace Moba.Abilities
{
    // Something on the ground that acts every `interval` seconds for a while (Stormbreak's static, Garden of Dawn).
    // Runs where the game is simulated (offline or the server); the look is a SpellLook zone shown to everyone.
    public class GroundPulse : MonoBehaviour
    {
        float _remaining, _interval, _next;
        Action _pulse;
        Func<bool> _keep;

        // `keep`: stops early when it returns false (the caster died).
        public static GroundPulse Run(float seconds, float interval, Action pulse, Func<bool> keep = null, bool pulseAtOnce = false)
        {
            var go = new GameObject("GroundPulse");
            var p = go.AddComponent<GroundPulse>();
            p._remaining = seconds;
            p._interval = Mathf.Max(0.1f, interval);
            p._next = pulseAtOnce ? 0f : p._interval;
            p._pulse = pulse;
            p._keep = keep;
            return p;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _remaining -= dt;
            _next -= dt;
            if (_keep != null && !_keep())
            {
                Destroy(gameObject);
                return;
            }
            if (_next <= 0f)
            {
                _next += _interval;
                _pulse?.Invoke();
            }
            if (_remaining <= 0f) Destroy(gameObject);
        }
    }
}
