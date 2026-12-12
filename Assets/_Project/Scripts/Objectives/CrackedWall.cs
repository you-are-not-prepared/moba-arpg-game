using System.Collections.Generic;
using UnityEngine;

namespace Moba.Objectives
{
    // A cracked wall (Breach, game#82): a neutral unit that stands in a gap of a wall. While it stands it blocks walking
    // (a carving NavMeshObstacle) and sight (its cells are blocked in MapTerrain's sight grid, baked with the scene).
    // Only heroes and their summons damage it; creeps and towers never pick it (it's neutral). When it breaks, the gap
    // opens for the rest of the match: the obstacle goes with the object, the sight cells open, and rubble shows.
    // On game-server clients the server's despawn destroys it with zero health, so the same happens there.
    [RequireComponent(typeof(Unit))]
    public class CrackedWall : MonoBehaviour, IDamageAbsorber, IVisualOnly
    {
        static readonly List<CrackedWall> s_All = new();
        public static IReadOnlyList<CrackedWall> All => s_All;

        // (wall): a wall broke (for the HUD's banner).
        public static event System.Action<CrackedWall> AnyBroken;

        [Tooltip("Half the wall's length (its local x) and thickness (its local z), in metres.")]
        public Vector2 halfSize = new(4f, 2.25f);
        [Tooltip("Shown once the wall breaks (outside the wall, so it isn't destroyed with it).")]
        public GameObject rubble;

        Unit _unit;
        bool _broken;

        public Unit Unit => _unit;
        public bool IsStanding => !_broken && _unit != null && _unit.IsAlive;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _unit.AddAbsorber(this);
        }

        void OnEnable() => s_All.Add(this);
        void OnDisable() => s_All.Remove(this);

        // Hits from anything but a hero or a summon do nothing.
        public float Absorb(float amount, Unit source) =>
            source != null && (source.kind == UnitKind.Hero || source.kind == UnitKind.Summon) ? amount : 0f;

        // Destroyed with no health left: it broke (offline and on the server through Unit.Die, on clients through
        // NetworkUnit's despawn). Destroyed with health left: the scene is unloading.
        void OnDestroy()
        {
            if (_unit == null || _unit.IsAlive) return;
            Break(announce: true);
        }

        // A player rejoining a running match: the wall broke before they came back. Open the gap without a banner
        // (GameClient then destroys the wall, and OnDestroy finds it already broken).
        public void BreakQuietly() => Break(announce: false);

        void Break(bool announce)
        {
            if (_broken) return;
            _broken = true;
            if (MapTerrain.Instance != null) MapTerrain.Instance.Open(transform.position, halfSize, transform.rotation);
            if (rubble != null) rubble.SetActive(true);
            if (announce) AnyBroken?.Invoke(this);
        }

        // The wall's corners on the ground (for the minimap).
        public void Corners(Vector3[] corners)
        {
            Vector3 c = transform.position;
            Vector3 x = transform.rotation * Vector3.right * halfSize.x, z = transform.rotation * Vector3.forward * halfSize.y;
            corners[0] = c - x - z;
            corners[1] = c + x - z;
            corners[2] = c + x + z;
            corners[3] = c - x + z;
        }
    }
}
