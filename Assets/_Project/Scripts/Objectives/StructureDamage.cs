using UnityEngine;

namespace Moba.Objectives
{
    // Hits on towers and cores deal `multiplier` times as much (the Juggernaut as an ally: a siege unit).
    [RequireComponent(typeof(Unit))]
    public class StructureDamage : MonoBehaviour, IOutgoingDamageModifier
    {
        public float multiplier = 3f;

        void Awake() => GetComponent<Unit>().AddDamageModifier(this);

        public float ModifyOutgoingDamage(Unit target, float amount) =>
            target != null && (target.kind == UnitKind.Tower || target.kind == UnitKind.Core) ? amount * multiplier : amount;
    }
}
