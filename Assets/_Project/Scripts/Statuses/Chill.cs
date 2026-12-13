using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Chill (Ilsa's Permafrost): stacks on an enemy, each slowing it a little more. Every new stack refreshes the time
    // they last. At `freezeAt` stacks the target freezes (a stun) and then can't be chilled for a while. Structures are
    // immune. The numbers come from the Permafrost passive of whoever adds the stacks.
    [DisallowMultipleComponent]
    public class Chill : MonoBehaviour
    {
        // The most stacks shown on a health bar (and synced to game-server clients).
        public const int MaxShown = 7;

        int _stacks;
        float _remaining;
        float _immune;
        bool _fromServer;

        public int Stacks => enabled ? _stacks : 0;

        public static int StacksOf(Unit unit) => unit != null && unit.TryGetComponent(out Chill chill) ? chill.Stacks : 0;

        // Adds stacks; returns true if they froze the target.
        public static bool Add(Unit target, Unit caster, int stacks, float seconds, float slowPerStack, int freezeAt,
            float freezeSeconds, float immuneSeconds)
        {
            if (target == null || !target.IsAlive || stacks <= 0) return false;
            if (target.IsStructure || Unstoppable.IsUnstoppable(target)) return false;
            seconds = CrowdControl.Duration(target, seconds);
            if (!target.TryGetComponent(out Chill chill)) chill = target.gameObject.AddComponent<Chill>();
            if (chill.enabled && chill._immune > 0f) return false;
            if (!chill.enabled) chill._stacks = 0;
            chill.enabled = true;
            chill._stacks = Mathf.Min(chill._stacks + stacks, Mathf.Max(1, freezeAt));
            chill._remaining = seconds;
            if (chill._stacks < freezeAt)
            {
                Slow.Apply(target, slowPerStack * chill._stacks, seconds);
                return false;
            }

            // Freeze: the stacks turn into a stun and a short immunity, with an ice burst on the target.
            chill._stacks = 0;
            chill._remaining = 0f;
            chill._immune = freezeSeconds + immuneSeconds;
            Stun.Apply(target, freezeSeconds);
            // The stacks' slow ends with the freeze, so the immunity that follows is slow-free (this also shortens a
            // slow from another source, which the stun covers anyway).
            Slow.Limit(target, freezeSeconds);
            SpellLook.Play(SpellLookKind.Burst, DamageType.Frost, caster, target.transform.position, target.transform.forward,
                target.radius + 0.6f, 0f);
            return true;
        }

        public static bool Clear(Unit unit)
        {
            if (StacksOf(unit) <= 0 || unit.GetComponent<Chill>()._fromServer) return false;
            Chill chill = unit.GetComponent<Chill>();
            chill._stacks = 0;
            chill._remaining = 0f;
            chill._immune = 0f;
            chill.enabled = false;
            return true;
        }

        // Game-server clients: the stacks the server says (shown only).
        public static void SetFromServer(Unit unit, int stacks)
        {
            if (!unit.TryGetComponent(out Chill chill))
            {
                if (stacks <= 0) return;
                chill = unit.gameObject.AddComponent<Chill>();
            }
            chill._fromServer = true;
            chill._stacks = stacks;
            chill.enabled = stacks > 0;
        }

        void Update()
        {
            if (_fromServer) return;
            if (_immune > 0f) _immune -= Time.deltaTime;
            if (_remaining > 0f)
            {
                _remaining -= Time.deltaTime;
                if (_remaining <= 0f) _stacks = 0;
            }
            if (_stacks == 0 && _immune <= 0f) enabled = false;
        }
    }
}
