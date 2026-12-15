using UnityEngine;

namespace Moba.Abilities
{
    // Surge (shop): hold to charge (ChargedSpell), then a wave in a `coneAngle` cone toward the cursor. Its length grows
    // from `minLength` to `maxLength` and its damage from `minFraction` to 100% with the charge; a full charge also
    // pushes every enemy hit `push` metres back.
    [CreateAssetMenu(menuName = "MOBA/Spells/Surge Spell", fileName = "SurgeSpell")]
    public class SurgeSpell : ChargedSpell
    {
        public float[] damageByRank = { 110f, 150f, 190f, 230f, 270f };
        public float coneAngle = 40f;
        public float minLength = 5f;
        public float maxLength = 9f;
        [Tooltip("Damage at no charge, as a fraction of full.")] public float minFraction = 0.6f;
        public float push = 1.5f;

        public float DamageAt(int rank) => ValueAt(damageByRank, rank);
        public override float ReachAt(float charge) => Mathf.Lerp(minLength, maxLength, charge);

        protected override void Release(in AbilityCastContext second, float charge, float bonus)
        {
            Unit caster = second.Caster;
            SpellModifiers m = second.Modifiers;
            Vector3 from = caster.transform.position;
            Vector3 dir = second.Point - from;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : caster.transform.forward;
            caster.transform.rotation = Quaternion.LookRotation(dir);
            float length = m.Radius(ReachAt(charge));
            float damage = DamageAt(second.Rank) * m.damageMultiplier * Mathf.Lerp(minFraction, 1f, charge);
            bool full = charge >= 0.999f;
            float angle = SpellArea.WithArc(coneAngle, m);
            SpellLook.Play(SpellLookKind.Slash, m.damageType, caster, from, dir, length, 0f);
            foreach (Unit u in new System.Collections.Generic.List<Unit>(Unit.All))
            {
                if (u == null || !u.IsTargetable || !u.IsEnemyOf(caster)) continue;
                Vector3 d = u.transform.position - from;
                d.y = 0f;
                if (d.magnitude - u.radius - caster.radius > length) continue;
                if (d.sqrMagnitude > 0.01f && Vector3.Angle(dir, d) > angle * 0.5f + Mathf.Rad2Deg * Mathf.Atan2(u.radius, d.magnitude)) continue;
                bool core = m.epicentreBonus > 0f && d.magnitude - caster.radius <= length * m.epicentreInner;
                SpellHit.Deal(caster, u, core ? damage * (1f + m.epicentreBonus) : damage, m, from);
                if (full && u.IsAlive && !u.IsStructure)
                    Leap.Push(u, u.transform.position + (d.sqrMagnitude > 0.01f ? d.normalized : dir) * push, 0.2f, replacePush: true);
            }
            SpellArea.Aftermath(caster, from + dir * (caster.radius + length * 0.5f), length * 0.5f, m);
        }

        public override SpellTraits Traits => SpellTraits.Cone | SpellTraits.AreaHits;

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m)
        {
            var parts = new System.Collections.Generic.List<string>
            {
                $"hold to charge (up to {m.ChannelTime(chargeSeconds):0.##}s), release for a wave in a {SpellArea.WithArc(coneAngle, m):0}° cone toward the cursor: " +
                $"{minLength:0}-{maxLength:0}m and {DamageAt(rank) * m.damageMultiplier * minFraction:0}-{DamageAt(rank) * m.damageMultiplier:0} {DamageWord(m)} with the charge",
                $"a full charge pushes {push:0.#}m",
                $"{(m.channelMove > 0f ? chargeSlow * 0.5f : chargeSlow) * 100f:0}% slower while charging",
            };
            AddTypeEffect(parts, m);
            return string.Join(" · ", parts);
        }
    }
}
