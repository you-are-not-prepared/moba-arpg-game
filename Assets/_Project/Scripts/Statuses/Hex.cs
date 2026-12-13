using UnityEngine;

namespace Moba
{
    // Hexed units are a small critter: they can't attack (Attacker) or cast (AbilityCaster), and move `Slow` slower.
    // Crowd control: Unstoppable blocks it, the cleanse removes it. Clients see the small body from the status bits.
    public class Hex : TimedStatus<Hex>
    {
        public const float Slow = 0.3f;
        const string SlowKey = "hex_slow";
        const float Size = 0.45f;

        Vector3 _scale;
        bool _shrunk;

        protected override string RingName => "Hexed";
        protected override Color RingColor => new Color(0.85f, 0.4f, 0.95f, 1f);

        public static void Apply(Unit target, float seconds)
        {
            Hex hex = Put(target, seconds, crowdControl: true);
            if (hex != null && !Net.NetSession.IsRemoteClient)
                TimedBuff.Apply(target, SlowKey, hex.Remaining, new TimedBuff.Stats { MoveSpeed = -Slow }, showRing: false);
        }

        protected override void Began()
        {
            if (_shrunk) return;
            _scale = transform.localScale;
            transform.localScale = _scale * Size;
            _shrunk = true;
        }

        protected override void Ended()
        {
            if (_shrunk) transform.localScale = _scale;
            _shrunk = false;
            if (TryGetComponent(out Unit unit) && !Net.NetSession.IsRemoteClient) TimedBuff.Remove(unit, SlowKey);
        }
    }
}
