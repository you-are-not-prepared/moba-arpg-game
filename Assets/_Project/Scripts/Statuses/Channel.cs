using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // A spell's wind-up or channel (Lance, Sunder, Barrage, Horizon Shot): the caster can't attack or cast until it's
    // over, and stands still unless a mod lets them move (Nimble). Focused (mod) also takes less damage meanwhile.
    // Shown by the spell itself; nothing to sync (the server runs it, clients see the hero stand still or move).
    [DisallowMultipleComponent]
    public class Channel : MonoBehaviour
    {
        const string MoveKey = "channel_move";
        const string FocusKey = "channel_focus";

        float _remaining;
        // The share of movement speed kept (0 = stands still).
        float _move;

        public static void Begin(Unit unit, float seconds) => Begin(unit, seconds, SpellModifiers.None);

        // With the cast's mods: Nimble moves at `channelMove` speed, Focused takes `focusedReduction` less damage.
        public static void Begin(Unit unit, float seconds, in SpellModifiers m)
        {
            if (unit == null || !unit.IsAlive || seconds <= 0f) return;
            if (!unit.TryGetComponent(out Channel c)) c = unit.gameObject.AddComponent<Channel>();
            // Two channels at once: the stricter one counts.
            c._move = c.enabled && c._remaining > 0f ? Mathf.Min(c._move, m.channelMove) : m.channelMove;
            c._remaining = Mathf.Max(c._remaining, seconds);
            c.enabled = true;
            if (c._move > 0f)
                TimedBuff.Apply(unit, MoveKey, seconds, new TimedBuff.Stats { MoveSpeed = -(1f - c._move) }, showRing: false);
            if (m.focused && m.focusedReduction > 0f)
                TimedBuff.Apply(unit, FocusKey, seconds, new TimedBuff.Stats { DamageReduction = m.focusedReduction }, showRing: false);
        }

        public static bool IsChanneling(Unit unit) =>
            unit != null && unit.TryGetComponent(out Channel c) && c.enabled && c._remaining > 0f;

        // Channelling and standing still (no Nimble).
        public static bool Roots(Unit unit) =>
            unit != null && unit.TryGetComponent(out Channel c) && c.enabled && c._remaining > 0f && c._move <= 0f;

        void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining > 0f) return;
            _remaining = 0f;
            _move = 0f;
            enabled = false;
        }
    }
}
