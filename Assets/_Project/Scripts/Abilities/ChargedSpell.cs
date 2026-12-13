using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // A hold-to-charge spell (Long Draw, Surge): pressing the key starts charging (the cast is Instant and opens the
    // slot's recast for `holdLimit` seconds), releasing it casts the recast at the cursor (HeroController.ReleaseCast).
    // The charge is the held time over `chargeSeconds` (0-1). The caster moves `chargeSlow` slower while charging; a
    // stun (or death) loses the charge. ChargeBar shows it under the hero on every client. Mods: Quickdraw charges
    // faster, Nimble halves the slow, Focused keeps the charge through crowd control and takes less damage meanwhile.
    public abstract class ChargedSpell : AbilityDefinition
    {
        public float chargeSeconds = 1.5f;
        [Tooltip("Released this long after pressing (or stunned), the charge is lost.")] public float holdLimit = 4f;
        [Tooltip("0.4 = 40% slower while charging.")] public float chargeSlow = 0.4f;

        // Each caster's charge start and full-charge time, per spell (a hero can hold Long Draw and Surge).
        static readonly Dictionary<(Unit, ChargedSpell), (float start, float seconds)> s_Start = new();

        public override bool HoldToCharge => true;

        // How far `caster`'s charge of this spell is (0-1), or -1 when it isn't charging it.
        public float ChargeOf(Unit caster) =>
            caster != null && s_Start.TryGetValue((caster, this), out var c) ? Mathf.Clamp01((Time.time - c.start) / c.seconds) : -1f;

        // How far the release reaches at this charge (bots release when a hero is inside).
        public abstract float ReachAt(float charge);

        // Starts fully charged (Long Draw after Updraft); `bonus` is passed to Release.
        protected virtual bool StartsFull(Unit caster, out float bonus)
        {
            bonus = 0f;
            return false;
        }

        // The release: `second` is the recast's context (its Point is the aim), `charge` 0-1.
        protected abstract void Release(in AbilityCastContext second, float charge, float bonus);

        string SlowKey => "charging_" + name;

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            SpellModifiers m = context.Modifiers;
            float seconds = m.ChannelTime(chargeSeconds);
            float start = Time.time;
            if (StartsFull(caster, out float bonus)) start -= seconds;
            s_Start[(caster, this)] = (start, seconds);
            float slow = m.channelMove > 0f ? chargeSlow * 0.5f : chargeSlow;
            TimedBuff.Apply(caster, SlowKey, holdLimit, new TimedBuff.Stats
            {
                MoveSpeed = -slow,
                DamageReduction = m.focused ? m.focusedReduction : 0f,
            }, showRing: false);
            bool focused = m.focused;
            AbilityCaster abilities = context.Abilities;
            int slot = context.Slot;
            abilities.OpenRecast(slot, holdLimit, second =>
            {
                Stop(caster);
                if (caster != null && caster.IsAlive) Release(second, Mathf.Clamp01((Time.time - start) / seconds), bonus);
            }, context);
            GroundPulse.Run(holdLimit, 0.1f, () =>
            {
                if (caster != null && caster.IsAlive && (focused || !Stun.IsStunned(caster))) return;
                Stop(caster);
                if (abilities != null && abilities.HasRecast(slot)) abilities.CloseRecast(slot);
            }, keep: () => caster != null && s_Start.TryGetValue((caster, this), out var now) && now.start == start);
        }

        void Stop(Unit caster)
        {
            if (caster == null) return;
            s_Start.Remove((caster, this));
            TimedBuff.Remove(caster, SlowKey);
        }
    }
}
