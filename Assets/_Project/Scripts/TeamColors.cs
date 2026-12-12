using UnityEngine;

namespace Moba
{
    // Paints a unit in its team's colour (creeps share one prefab for both teams). Used by the creep spawner and,
    // on game-server clients, whenever the replicated team arrives.
    public class TeamColors : MonoBehaviour
    {
        public Material blue;
        public Material red;
        [Tooltip("Only these renderers take the team colour (empty = all), and the shots keep their own material.")]
        public Renderer[] only;

        public void Apply(Team team)
        {
            Material material = team == Team.Blue ? blue : red;
            if (material == null) return;
            if (only is { Length: > 0 })
            {
                foreach (Renderer r in only) if (r != null) r.sharedMaterial = material;
                return;
            }
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = material;
            if (TryGetComponent(out Attacker attacker) && attacker.projectileSpeed > 0f) attacker.projectileMaterial = material;
        }
    }
}
