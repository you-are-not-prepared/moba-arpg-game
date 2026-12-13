using UnityEngine;

namespace Moba.Abilities
{
    public enum IceWallShape : byte { Wall, Ring, Glacier }

    // Mirela's ice (IceWall): Wall, a wall across the aim at the clicked spot (Ice Wall); Ring, a ring of wall pieces
    // round the spot (Frozen Ring); Glacier, a long wall in front of her that slides forward, pushing (Glacier).
    // Talent hooks: icewall_length (metres, Wall), glacier_length (metres, Glacier).
    [CreateAssetMenu(menuName = "MOBA/Spells/Ice Wall Spell", fileName = "IceWallSpell")]
    public class IceWallSpell : AbilityDefinition
    {
        public IceWallShape shape;
        public float[] damageByRank = { 50f, 70f, 90f, 110f, 130f };
        public float[] secondsByRank = { 2.5f, 2.75f, 3f, 3.25f, 3.5f };
        [Tooltip("Wall and Glacier: its length. Ring: its radius.")] public float length = 6f;
        [Tooltip("Ring: how many wall pieces make it.")] public int pieces = 12;
        [Tooltip("Glacier: how far it slides (over its seconds).")] public float slide = 8f;
        [Tooltip("A talent hook that adds metres to the length (\"icewall_length\").")] public string lengthHook;

        public float DamageAt(int rank) => ValueAt(damageByRank, rank);

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            SpellModifiers m = context.Modifiers;
            bool ultimate = context.Slot == AbilityCaster.UltimateSlot;
            float damage = DamageAt(context.Rank) * m.damageMultiplier;
            float seconds = m.Duration(ValueAt(secondsByRank, context.Rank)) + (ultimate ? HeroAscension.DurationBonusOf(caster) : 0f);
            float size = length + (string.IsNullOrEmpty(lengthHook) ? 0f : HeroAscension.Hook(caster, lengthHook));

            Vector3 from = caster.transform.position;
            Vector3 aim = context.Point - from;
            aim.y = 0f;
            aim = aim.sqrMagnitude > 0.01f ? aim.normalized : caster.transform.forward;
            Vector3 across = Vector3.Cross(Vector3.up, aim);

            switch (shape)
            {
                case IceWallShape.Wall:
                {
                    Vector3 c = context.Point;
                    IceWall.Raise(caster, c - across * size * 0.5f, c + across * size * 0.5f, seconds, damage, m);
                    break;
                }
                case IceWallShape.Ring:
                {
                    float r = m.Radius(size);
                    int n = Mathf.Max(6, pieces);
                    for (int i = 0; i < n; i++)
                    {
                        float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                        Vector3 p0 = context.Point + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * r;
                        Vector3 p1 = context.Point + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * r;
                        // Pieces overlap a little so nothing slips between them.
                        Vector3 d = (p1 - p0).normalized * 0.25f;
                        IceWall.Raise(caster, p0 - d, p1 + d, seconds, 0f, m);
                    }
                    // The ring's damage: every enemy inside when it rises.
                    foreach (Unit u in new System.Collections.Generic.List<Unit>(Unit.All))
                    {
                        if (u == null || !u.IsTargetable || !u.IsEnemyOf(caster) || u.IsStructure) continue;
                        Vector3 d = u.transform.position - context.Point;
                        d.y = 0f;
                        if (d.magnitude - u.radius <= r) SpellHit.Deal(caster, u, damage, m, context.Point);
                    }
                    SpellLook.Play(SpellLookKind.Burst, m.damageType, caster, context.Point, Vector3.zero, r, 0f);
                    break;
                }
                case IceWallShape.Glacier:
                {
                    // Rises just in front of her (her right-hand side seen from a to b is her aim) and slides forward.
                    Vector3 c = from + aim * (caster.radius + 1f);
                    IceWall.Raise(caster, c + across * size * 0.5f, c - across * size * 0.5f, seconds, damage, m, slide);
                    break;
                }
            }
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m)
        {
            string dmg = $"{DamageAt(rank) * m.damageMultiplier:0} {DamageWord(m)}";
            string secs = $"{m.Duration(ValueAt(secondsByRank, rank)):0.##}s";
            return shape switch
            {
                IceWallShape.Ring => $"a ring of ice (radius {m.Radius(length):0.#}m) up to {range:0.#}m away stands for {secs}, blocking walking; " +
                                     $"enemies inside take {dmg}",
                IceWallShape.Glacier => $"a {length:0.#}m wall rises in front of you and slides {slide:0.#}m forward over {secs}, pushing everything " +
                                        $"before it; enemies it pushes take {dmg}",
                _ => $"a {length:0.#}m wall of ice across your aim, up to {range:0.#}m away, blocks walking for {secs}; enemies where it rises " +
                     $"take {dmg} and are moved to the nearer side",
            };
        }
    }
}
