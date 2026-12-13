using UnityEngine;

namespace Moba.Abilities
{
    public enum TrapLayout : byte { One, Field }

    // Places Ottar's traps (Trap) at the clicked spot. One: a single trap (Briar Trap, capped; Deadfall, one at a time).
    // Field: `count` traps scattered round the spot, armed at once, not capped (Killing Field).
    // Talent hooks: briar_more (cap), briar_instant (arm at once), field_more (traps).
    [CreateAssetMenu(menuName = "MOBA/Spells/Trap Spell", fileName = "TrapSpell")]
    public class TrapSpell : AbilityDefinition
    {
        public Trap.Kind kind;
        public TrapLayout layout;
        [Tooltip("Briar: damage over `damageSeconds`. Deadfall: the blast's damage.")]
        public float[] damageByRank = { 70f, 100f, 130f, 160f, 190f };
        public float damageSeconds = 2f;
        [Tooltip("Briar: root seconds. Deadfall: stun seconds.")] public float hold = 1.25f;
        public float armSeconds = 1f;
        public float[] lifetimeByRank = { 60f };
        [Tooltip("At most this many capped traps at once; another removes the oldest (0 = no cap).")] public int cap = 3;
        [Tooltip("Deadfall: everything within this is hit.")] public float blastRadius = 2.5f;
        [Tooltip("Monsters set it off too (Briar).")] public bool monsters = true;
        [Header("Field")]
        public int count = 6;
        public float spread = 5f;

        public float DamageAt(int rank) => ValueAt(damageByRank, rank);

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            SpellModifiers m = context.Modifiers;
            bool ultimate = context.Slot == AbilityCaster.UltimateSlot;
            float damage = DamageAt(context.Rank) * m.damageMultiplier;
            float life = m.Duration(ValueAt(lifetimeByRank, context.Rank)) + (ultimate ? HeroAscension.DurationBonusOf(caster) : 0f);
            float hold = this.hold + (ultimate ? HeroAscension.StunBonusOf(caster) : 0f);
            float blast = m.Radius(blastRadius);

            if (layout == TrapLayout.Field)
            {
                int n = count + Mathf.RoundToInt(HeroAscension.Hook(caster, "field_more"));
                float r = m.Radius(spread);
                SpellLook.Play(SpellLookKind.Pulse, m.damageType, caster, context.Point, Vector3.zero, r, 0f);
                for (int i = 0; i < n; i++)
                {
                    // Evenly round the spot, at two distances, so a fight inside can't step round them all.
                    float angle = (i + 0.5f) * Mathf.PI * 2f / n;
                    float d = r * (i % 2 == 0 ? 0.45f : 0.9f);
                    Vector3 at = Ground(context.Point + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * d);
                    Trap.Place(caster, kind, at, 0f, life, damage, damageSeconds, hold, blast, monsters, capped: false, m);
                }
                return;
            }

            bool capped = cap > 0;
            int limit = cap + (kind == Trap.Kind.Briar ? Mathf.RoundToInt(HeroAscension.Hook(caster, "briar_more")) : 0);
            if (capped)
                while (Trap.CountOf(caster, kind, cappedOnly: true) >= limit) Trap.RemoveOldest(caster, kind, cappedOnly: true);
            float arm = kind == Trap.Kind.Briar && HeroAscension.Hook(caster, "briar_instant") > 0f ? 0f : armSeconds;
            SpellLook.Play(SpellLookKind.Burst, m.damageType, caster, context.Point, Vector3.zero, 0.8f, 0f);
            Trap.Place(caster, kind, Ground(context.Point), arm, life, damage, damageSeconds, hold, blast, monsters, capped, m);
        }

        static Vector3 Ground(Vector3 p) =>
            UnityEngine.AI.NavMesh.SamplePosition(p, out UnityEngine.AI.NavMeshHit hit, 2f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : p;

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m)
        {
            float dmg = DamageAt(rank) * m.damageMultiplier;
            float life = ValueAt(lifetimeByRank, rank);
            string effect = kind == Trap.Kind.Deadfall
                ? $"logs crash down on everything within {m.Radius(blastRadius):0.#}m: {dmg:0} {DamageWord(m)} and a {hold:0.##}s stun"
                : $"the first enemy {(monsters ? "hero or monster" : "hero")} to step on it is rooted {hold:0.##}s and takes {dmg:0} {DamageWord(m)} over {damageSeconds:0.#}s";
            if (layout == TrapLayout.Field)
                return $"throws {count} armed traps round a spot ({spread:0.#}m) up to {range:0.#}m away, lasting {life:0.#}s; {effect}";
            string place = $"places a hidden trap up to {range:0.#}m away (arms after {armSeconds:0.#}s, lasts {life:0.#}s" +
                           (cap > 0 ? $", up to {cap} at once" : "") + ")";
            return $"{place}; {effect}";
        }
    }
}
