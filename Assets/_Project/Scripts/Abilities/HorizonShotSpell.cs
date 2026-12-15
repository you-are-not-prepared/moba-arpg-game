using UnityEngine;

namespace Moba.Abilities
{
    // Sable's Horizon Shot: aims for `aimSeconds` (a red line on the ground that both teams see; she can't act), then a
    // shot `length` long hits the first enemy hero in the line for its damage plus `missingHealth` of what that hero is
    // missing. Stunned while aiming: no shot. Talent hook: horizon_faster (seconds off the aim).
    [CreateAssetMenu(menuName = "MOBA/Spells/Horizon Shot Spell", fileName = "HorizonShotSpell")]
    public class HorizonShotSpell : AbilityDefinition
    {
        public float[] damageByRank = { 200f, 300f, 400f };
        public float aimSeconds = 1.5f;
        public float length = 30f;
        public float width = 0.7f;
        [Tooltip("0.2 = plus 20% of the hero's missing health.")] public float missingHealth = 0.2f;

        public float DamageAt(int rank) => ValueAt(damageByRank, rank);

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            SpellModifiers m = context.Modifiers;
            Vector3 from = caster.transform.position;
            Vector3 dir = context.Point - from;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : caster.transform.forward;
            caster.transform.rotation = Quaternion.LookRotation(dir);
            float aim = Mathf.Max(0.3f, m.ChannelTime(aimSeconds) - HeroAscension.Hook(caster, "horizon_faster"));
            bool focused = m.focused;
            float damage = DamageAt(context.Rank) * m.damageMultiplier;
            Channel.Begin(caster, aim, m);
            int line = WorldLook.Show(WorldLookKind.AimLine, m.damageType, caster, null, from, from + dir * length, 0f, aim);
            Delayed.Run(aim, () =>
            {
                WorldLook.End(line);
                if (caster == null || !caster.IsAlive || (!focused && Stun.IsStunned(caster))) return;
                // From where the line was shown, even if she walked meanwhile (Nimble).
                Vector3 start = from;
                Unit hit = null;
                float best = float.MaxValue;
                foreach (Unit u in Unit.All)
                {
                    if (u.kind != UnitKind.Hero || !u.IsTargetable || !u.IsEnemyOf(caster)) continue;
                    Vector3 p = u.transform.position - start;
                    p.y = 0f;
                    float along = Vector3.Dot(p, dir);
                    if (along < 0f || along > length + u.radius || (p - dir * along).magnitude > width + u.radius) continue;
                    if (along < best) { best = along; hit = u; }
                }
                float reach = hit != null ? best : length;
                SpellLook.Play(SpellLookKind.Line, m.damageType, caster, start + Vector3.up, dir * reach, 1.2f, 0f);
                if (hit == null) return;
                SpellLook.Play(SpellLookKind.Explosion, m.damageType, caster, hit.transform.position, Vector3.zero, 1.2f, 0f);
                SpellHit.Deal(caster, hit, damage + (hit.maxHealth - hit.Health) * missingHealth, m, start);
            });
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"aim for {m.ChannelTime(aimSeconds):0.##}s (both teams see the line), then a {length:0}m shot hits the first enemy hero for " +
            $"{DamageAt(rank) * m.damageMultiplier:0} {DamageWord(m)} plus {missingHealth * 100f:0}% of its missing health";
    }
}
