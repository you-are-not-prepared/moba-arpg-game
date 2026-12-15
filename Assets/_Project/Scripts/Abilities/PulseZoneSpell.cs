using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // An area (at the caster for Instant, else at the click) that can hit once when cast (damage, stun, root) and then
    // pulses for a while: damage to enemies inside (as lightning arcs or plain), healing and cleansing allies inside.
    // Stormbreak (burst + arcing static), Garden of Dawn (heal + cleanse every second).
    [CreateAssetMenu(menuName = "MOBA/Spells/Pulse Zone Spell", fileName = "PulseZoneSpell")]
    public class PulseZoneSpell : AbilityDefinition
    {
        public float radius = 3.5f;
        [Header("When cast")]
        public float[] burstDamageByRank = { };
        public float burstStun;
        public float burstRoot;
        [Tooltip("Enemies hit are pushed this far from the centre; the stun lands where they land (Whirling Kick).")]
        public float burstPush;
        [Tooltip("Talent hook that adds metres to the push (\"kick_push\").")] public string pushHook;
        [Header("Then, every interval")]
        public float[] durationByRank = { 3f };
        public float interval = 0.5f;
        public float[] pulseDamageByRank = { };
        [Tooltip("Pulse damage arcs to each enemy as lightning (else a plain hit).")] public bool arcs;
        public float[] allyHealByRank = { };

        public override SpellTraits Traits => allyHealByRank is { Length: > 0 } && allyHealByRank[0] > 0f ? SpellTraits.Heals | ControlTrait : ControlTrait;
        SpellTraits ControlTrait => burstStun > 0f || burstRoot > 0f ? SpellTraits.Controls : SpellTraits.None;
        public bool cleanseAllies;

        static readonly List<Unit> s_Units = new();

        public override bool DealsDamage => ByRank(burstDamageByRank, 1) > 0f || ByRank(pulseDamageByRank, 1) > 0f;
        public override bool DealsDirectHits => ByRank(burstDamageByRank, 1) > 0f;

        static float ByRank(float[] values, int rank) => ValueAt(values, rank);

        public float Duration(int rank) => ByRank(durationByRank, rank);

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            SpellModifiers m = context.Modifiers;
            Vector3 center = targeting == AbilityTargeting.Instant ? caster.transform.position : context.Point;
            float r = m.Radius(radius);
            float seconds = m.Duration(Duration(context.Rank)) + (context.Slot == AbilityCaster.UltimateSlot ? HeroAscension.DurationBonusOf(caster) : 0f);
            float burst = ByRank(burstDamageByRank, context.Rank) * m.damageMultiplier;
            float stun = burstStun > 0f ? m.Control(burstStun + HeroAscension.StunBonusOf(caster)) : 0f;
            float root = burstRoot > 0f ? m.Control(burstRoot + HeroAscension.StunBonusOf(caster)) : 0f;

            if (burst > 0f || stun > 0f || root > 0f)
            {
                SpellLook.Play(SpellLookKind.Burst, m.damageType, caster, center, Vector3.zero, r, 0f);
                foreach (Unit u in Inside(caster, center, r, enemies: true))
                {
                    if (burst > 0f) SpellHit.Deal(caster, u, burst, m, center);
                    if (!u.IsAlive) continue;
                    float push = burstPush + (string.IsNullOrEmpty(pushHook) || burstPush <= 0f ? 0f : HeroAscension.Hook(caster, pushHook));
                    if (push > 0f && !Unstoppable.IsUnstoppable(u))
                    {
                        Vector3 away = u.transform.position - center;
                        away.y = 0f;
                        if (away.sqrMagnitude < 0.01f) away = caster.transform.forward;
                        Leap.Push(u, u.transform.position + away.normalized * push, 0.25f, replacePush: true);
                        Unit pushed = u;
                        if (stun > 0f) Delayed.Run(0.25f, () => { if (pushed != null && pushed.IsAlive) Stun.Apply(pushed, stun); });
                        if (root > 0f) Root.Apply(u, root);
                        continue;
                    }
                    if (stun > 0f) Stun.Apply(u, stun);
                    if (root > 0f) Root.Apply(u, root);
                }
            }
            if (seconds <= 0f) return;

            float pulse = ByRank(pulseDamageByRank, context.Rank) * m.damageMultiplier;
            float heal = m.Heal(ByRank(allyHealByRank, context.Rank) * m.damageMultiplier) * interval;
            SpellLook.Play(SpellLookKind.Zone, m.damageType, caster, center, Vector3.zero, r, seconds);
            DamageType type = m.damageType;
            bool arc = arcs;
            bool cleanse = cleanseAllies;
            SpellModifiers mods = m;
            GroundPulse.Run(seconds, interval, () =>
            {
                if (caster == null) return;
                if (pulse > 0f)
                    foreach (Unit u in Inside(caster, center, r, enemies: true))
                    {
                        if (arc) SpellLook.Play(SpellLookKind.Arc, DamageType.Lightning, caster, center + Vector3.up * 0.3f, u.AimPoint - center, 0f, 0f);
                        u.TakeDamage(pulse * (arc ? 1f : interval), caster, type);
                    }
                if (heal > 0f || cleanse)
                    foreach (Unit u in Inside(caster, center, r, enemies: false))
                    {
                        if (cleanse) RenewalPassive.Cleansed(caster, u, CrowdControl.Cleanse(u));
                        if (heal <= 0f) continue;
                        AllyMods.Heal(caster, u, heal * RenewalPassive.Multiplier(caster, u), mods);
                        AllyMods.Touched(u, mods);
                    }
            }, pulseAtOnce: cleanseAllies);
        }

        static List<Unit> Inside(Unit caster, Vector3 center, float r, bool enemies)
        {
            s_Units.Clear();
            foreach (Unit u in Unit.All)
            {
                if (!u.IsTargetable || u.IsStructure || u.IsEnemyOf(caster) != enemies) continue;
                if (!enemies && u.kind != UnitKind.Hero) continue;
                Vector3 d = u.transform.position - center;
                d.y = 0f;
                if (d.magnitude - u.radius <= r) s_Units.Add(u);
            }
            return new List<Unit>(s_Units);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m)
        {
            var parts = new List<string>();
            float burst = ByRank(burstDamageByRank, rank) * m.damageMultiplier;
            string where = targeting == AbilityTargeting.Instant ? $"within {radius:0.#}m of you" : $"in {radius:0.#}m";
            if (burst > 0f) parts.Add($"{burst:0} {DamageWord(m)} {where}");
            if (burstPush > 0f) parts.Add($"pushes enemies {burstPush:0.#}m away");
            if (burstStun > 0f) parts.Add(burstPush > 0f ? $"stuns {m.Control(burstStun):0.##}s where they land" : $"stuns {m.Control(burstStun):0.##}s");
            if (burstRoot > 0f) parts.Add($"roots {m.Control(burstRoot):0.##}s");
            float pulse = ByRank(pulseDamageByRank, rank) * m.damageMultiplier;
            if (pulse > 0f) parts.Add(arcs
                ? $"then for {Duration(rank):0.#}s it arcs to every enemy inside for {pulse:0} every {interval:0.#}s"
                : $"then {pulse:0} {DamageWord(m)}/s to enemies inside for {Duration(rank):0.#}s");
            float heal = ByRank(allyHealByRank, rank) * m.damageMultiplier;
            if (heal > 0f) parts.Add($"allied heroes inside heal {heal:0}/s for {Duration(rank):0.#}s");
            if (cleanseAllies) parts.Add("and are cleansed every second");
            return string.Join(" · ", parts);
        }
    }
}
