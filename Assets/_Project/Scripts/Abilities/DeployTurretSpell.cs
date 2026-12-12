using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Moba.Abilities
{
    // Deploy Turret (Brann): places a turret at a point in range (Turret). It shoots for the hero's damage type, lasts
    // `seconds`, and only one stands at a time (more with talents): a new one replaces the oldest.
    [CreateAssetMenu(menuName = "MOBA/Spells/Deploy Turret Spell", fileName = "DeployTurretSpell")]
    public class DeployTurretSpell : AbilityDefinition
    {
        public Turret turretPrefab;
        [Tooltip("Damage per turret shot.")]
        public float[] damageByRank = { 22f, 28f, 34f, 40f, 46f };
        public float[] healthByRank = { 250f, 300f, 350f, 400f, 450f };
        public float seconds = 8f;
        public int turrets = 1;

        void Reset()
        {
            targeting = AbilityTargeting.Point;
            range = 6f;
        }

        static float At(float[] values, int rank) =>
            values is { Length: > 0 } ? values[Mathf.Clamp(rank - 1, 0, values.Length - 1)] : 0f;

        public float ShotDamage(int rank, in SpellModifiers m) => At(damageByRank, rank) * m.damageMultiplier * (1f + m.turretDamageBonus);
        public float SecondsWith(in SpellModifiers m) => m.Duration(seconds + m.turretSecondsBonus);
        public int TurretsWith(in SpellModifiers m) => Mathf.Max(1, turrets + m.extraTurrets);

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            if (turretPrefab == null) return;
            Vector3 point = context.Point;
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 3f, NavMesh.AllAreas)) point = hit.position;

            Turret.MakeRoom(caster, TurretsWith(context.Modifiers));
            Turret turret = Instantiate(turretPrefab, point, caster.transform.rotation);
            turret.name = $"Turret_{caster.team}";
            Unit unit = turret.GetComponent<Unit>();
            unit.team = caster.team;
            unit.maxHealth = At(healthByRank, context.Rank);
            unit.ResetHealth();
            if (turret.TryGetComponent(out TeamColors colors)) colors.Apply(caster.team);
            DamageType type = context.Modifiers.damageType != DamageType.None ? context.Modifiers.damageType : caster.baseDamageType;
            turret.Init(caster, SecondsWith(context.Modifiers), ShotDamage(context.Rank, context.Modifiers), type);
            SpellLook.Play(SpellLookKind.Explosion, type, caster, point, Vector3.zero, 1.2f, 0f);
            if (Net.NetSession.IsNetworked && turret.TryGetComponent(out NetworkObject networkObject))
                networkObject.Spawn(destroyWithScene: true);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m) =>
            $"places a turret ({At(healthByRank, rank):0} health) for {SecondsWith(m):0.#}s that shoots the nearest enemy " +
            $"creep or hero within {(turretPrefab != null ? turretPrefab.GetComponent<Attacker>().range : 6f):0.#}m for " +
            $"{ShotDamage(rank, m):0}; {(TurretsWith(m) == 1 ? "one turret" : $"{TurretsWith(m)} turrets")} at a time";
    }
}
