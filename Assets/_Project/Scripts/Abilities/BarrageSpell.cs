using UnityEngine;

namespace Moba.Abilities
{
    // Barrage (shop): an aimed channel. For `shots` × `interval` seconds the caster stands still (Channel) and fires a
    // bolt every `interval` toward where they aim now (AbilityCaster.Aim, kept up by the player's cursor or a bot), each
    // hitting the first enemy in its path. Stunned or dead: the rest are lost.
    [CreateAssetMenu(menuName = "MOBA/Spells/Barrage Spell", fileName = "BarrageSpell")]
    public class BarrageSpell : ProjectileSpell
    {
        public int shots = 6;
        public float interval = 0.2f;

        public override float AimSeconds => shots * interval;

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            SpellModifiers m = context.Modifiers;
            int rank = context.Rank;
            AbilityCaster abilities = context.Abilities;
            abilities.SetAim(context.Point);
            Channel.Begin(caster, shots * interval);
            for (int i = 0; i < shots; i++)
            {
                Delayed.Run(i * interval, () =>
                {
                    if (caster == null || !caster.IsAlive || Stun.IsStunned(caster) || Moba.Hex.Has(caster)) return;
                    Vector3 dir = abilities.Aim - caster.transform.position;
                    dir.y = 0f;
                    dir = dir.sqrMagnitude > 0.01f ? dir.normalized : caster.transform.forward;
                    caster.transform.rotation = Quaternion.LookRotation(dir);
                    Fire(caster, m, rank, dir, null);
                });
            }
        }

        public override string Describe(int rank, in SpellModifiers m) =>
            $"{shots} bolts over {shots * interval:0.#}s toward where you aim, each " + base.Describe(rank, m) +
            " · you can turn but not move while firing";
    }
}
