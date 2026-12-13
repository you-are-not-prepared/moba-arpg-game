using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Moba.Abilities
{
    // Sentry (shop): places a ward (SentryWard) at a point in range. It gives the team sight around it, reveals stealth and
    // traps nearby, lasts the rank's time and dies to `SentryWard.hits` enemy attacks. The caster keeps `maxWards` at most.
    [CreateAssetMenu(menuName = "MOBA/Spells/Sentry Spell", fileName = "SentrySpell")]
    public class SentrySpell : AbilityDefinition
    {
        public SentryWard wardPrefab;
        public float[] secondsByRank = { 60f, 70f, 80f, 90f, 100f };
        public int maxWards = 2;

        public override bool DealsDamage => false;

        public override void Execute(in AbilityCastContext context)
        {
            Unit caster = context.Caster;
            if (wardPrefab == null) return;
            Vector3 point = context.Point;
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 3f, NavMesh.AllAreas)) point = hit.position;
            SentryWard.MakeRoom(caster, maxWards);
            SentryWard ward = Instantiate(wardPrefab, point, Quaternion.identity);
            ward.name = $"Ward_{caster.team}";
            Unit unit = ward.GetComponent<Unit>();
            unit.team = caster.team;
            unit.ResetHealth();
            if (ward.TryGetComponent(out TeamColors colors)) colors.Apply(caster.team);
            ward.Init(caster, context.Modifiers.Duration(ValueAt(secondsByRank, context.Rank)));
            SpellLook.Play(SpellLookKind.Pulse, context.Modifiers.damageType, caster, point, Vector3.zero, 1f, 0f);
            if (Net.NetSession.IsNetworked && ward.TryGetComponent(out NetworkObject networkObject))
                networkObject.Spawn(destroyWithScene: true);
        }

        public override string StatsText => Describe(1, SpellModifiers.None);

        public override string Describe(int rank, in SpellModifiers m)
        {
            float sight = wardPrefab != null ? wardPrefab.GetComponent<Unit>().sightRadius : 7f;
            int hits = wardPrefab != null ? wardPrefab.hits : 2;
            return $"place a ward up to {range:0.#}m away for {m.Duration(ValueAt(secondsByRank, rank)):0}s: sight in {sight:0}m, " +
                   $"reveals stealth and traps within {SentryWard.RevealRange:0}m; enemies kill it with {hits} attacks; {maxWards} at a time";
        }
    }
}
