using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Moba.Abilities
{
    // Leaps to a point (walking into range first): damage and a burn around the landing spot, then the caster's
    // basic attacks burn for a while (BurningBlades).
    [CreateAssetMenu(menuName = "MOBA/Spells/Leap", fileName = "Leap")]
    public class LeapSpell : AbilityDefinition
    {
        [Header("Landing")]
        [Tooltip("Damage per rank (last entry repeats).")]
        public float[] damageByRank = { 150f, 225f, 300f };
        public float landingRadius = 3f;
        [Tooltip("Stuns everything it lands on (Siege Breaker). 0 = none.")] public float stunSeconds;
        [Tooltip("Unstoppable in the air (Siege Breaker).")] public bool unstoppable;
        [Tooltip("A talent hook that adds metres to the cast range (e.g. \"leap_range\"). Empty = none.")]
        public string rangeHook;
        [Tooltip("Burn damage as a fraction of the landing damage, dealt over burnSeconds.")]
        public float burnFraction = 0.3f;
        public float burnSeconds = 3f;
        public Material landingMaterial;

        [Header("Leap")]
        public float leapSeconds = 0.35f;
        public float arcHeight = 2f;

        [Header("Burning blades afterwards")]
        public float bladesSeconds = 5f;
        public float bladesBurnPerSecond = 15f;

        static readonly List<Unit> s_Targets = new();

        public override SpellTraits Traits => SpellTraits.Moves | (stunSeconds > 0f ? SpellTraits.Controls : SpellTraits.None);

        void Reset()
        {
            targeting = AbilityTargeting.Point;
            range = 6f;
            areaRadius = 3f;
        }

        public float DamageAt(int rank) =>
            damageByRank is { Length: > 0 } ? damageByRank[Mathf.Clamp(rank - 1, 0, damageByRank.Length - 1)] : 0f;

        public override float RangeFor(Unit caster) =>
            range + (string.IsNullOrEmpty(rangeHook) ? 0f : HeroAscension.Hook(caster, rangeHook));

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            Vector3 to = context.Point;
            if (unstoppable) Unstoppable.Apply(caster, leapSeconds + 0.15f);
            if (NavMesh.SamplePosition(to, out NavMeshHit hit, 3f, NavMesh.AllAreas)) to = hit.position;
            else to = caster.transform.position;
            float damage = DamageAt(context.Rank) * context.Modifiers.damageMultiplier;
            float bladesDuration = bladesSeconds + HeroAscension.DurationBonusOf(caster);
            DamageType type = context.Modifiers.damageType;
            float radius = context.Modifiers.Radius(landingRadius);
            SpellModifiers m = context.Modifiers;
            float stun = stunSeconds > 0f ? stunSeconds + HeroAscension.StunBonusOf(caster) : 0f;
            Leap.Perform(caster, to, leapSeconds, arcHeight, () => Land(caster, damage, type, radius, bladesDuration, m, stun));
        }

        void Land(Unit caster, float damage, DamageType type, float radius, float bladesDuration, SpellModifiers m, float stun)
        {
            if (caster == null || !caster.IsAlive) return;
            Vector3 center = caster.transform.position;
            s_Targets.Clear();
            foreach (Unit u in Unit.All)
            {
                if (!u.IsEnemyOf(caster) || !u.IsTargetable) continue;
                Vector3 d = u.transform.position - center;
                d.y = 0f;
                if (d.magnitude - u.radius <= radius) s_Targets.Add(u);
            }
            foreach (Unit u in s_Targets)
            {
                float dealt = SpellHit.Deal(caster, u, damage, m, center);
                if (u.IsAlive && burnFraction > 0f) Burning.Apply(u, dealt * burnFraction / burnSeconds, burnSeconds, caster, type);
                if (u.IsAlive && stun > 0f) Stun.Apply(u, m.Control(stun));
            }
            s_Targets.Clear();
            if (landingMaterial != null) SpellExplosion.Spawn(center, radius, landingMaterial);
            else SpellLook.Play(SpellLookKind.Explosion, type, caster, center, Vector3.zero, radius, 0f);
            if (bladesSeconds > 0f) BurningBlades.Apply(caster, bladesDuration, bladesBurnPerSecond);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers modifiers)
        {
            var parts = new List<string> { $"Leap up to {range:0.#}m: {DamageAt(rank) * modifiers.damageMultiplier:0} {DamageWord(modifiers)} in {landingRadius:0.#}m" };
            if (burnFraction > 0f) parts.Add("and a burn");
            if (stunSeconds > 0f) parts.Add($"stuns {modifiers.Control(stunSeconds):0.##}s");
            if (unstoppable) parts.Add("Unstoppable in the air");
            if (bladesSeconds > 0f) parts.Add($"attacks burn for {bladesSeconds:0.#}s");
            return string.Join(" · ", parts);
        }
    }
}
