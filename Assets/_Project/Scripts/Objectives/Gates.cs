using System;
using UnityEngine;
using UnityEngine.AI;

namespace Moba.Objectives
{
    // Clockwork's gates: two sets, of which one is always open and the other shut. The hall gates join the two side
    // chambers to the middle of the lane; the gallery gates join them to the galleries behind each base. Heroes swap the
    // sets with a Lever: the gates turn `warnSeconds` later, and the levers stay locked for `lockSeconds` after that.
    // A shut gate blocks walking (a carving NavMeshObstacle) and sight (its cells in MapTerrain's grid). Every room has a
    // way out in both states, so nobody is shut in; whoever stands in a closing gate is pushed out of it.
    //
    // The server (or offline game) decides. Clients read the state from the levers' variant (ObjectiveSpawner), where 0
    // is the state the match starts in.
    public class Gates : MonoBehaviour
    {
        public static Gates Instance { get; private set; }

        [Serializable]
        public class Gate
        {
            public Transform door;
            public NavMeshObstacle obstacle;
            [Tooltip("Half the gate's length (its local x) and thickness (its local z), in metres.")]
            public Vector2 halfSize;
            [Tooltip("A hall gate (to the lane); otherwise a gallery gate.")]
            public bool hall;
            [NonSerialized] public int[] Cells = Array.Empty<int>();
        }

        public Gate[] gates = Array.Empty<Gate>();
        public float warnSeconds = 3f;
        public float lockSeconds = 40f;

        [Header("Rooms between the two sets (bots)")]
        public Vector3[] chambers = Array.Empty<Vector3>();
        public float chamberRadius = 10f;

        [Header("Looks")]
        [Tooltip("The doors sink this far into the floor to open.")]
        public float openDepth = 3.2f;
        public float moveSeconds = 1.2f;
        [Tooltip("Turn while the gates move.")]
        public Transform[] gears = Array.Empty<Transform>();

        const byte HallBit = 1, TurningBit = 2, LockedBit = 4;

        bool _hallOpen;
        float _turnAt = -1f, _lockedUntil, _carveAt = -1f, _nextCheck;
        bool _applied, _appliedHall;
        // 0 = the gallery gates are open, 1 = the hall gates.
        float _shown;
        int _clientSpot = -1;

        public bool HallOpen => (State & HallBit) != 0;
        // A lever was pulled: the sets are about to swap.
        public bool Turning => (State & TurningBit) != 0;
        // The levers can't be pulled right now.
        public bool Locked => (State & LockedBit) != 0;

        // What the levers send to clients.
        public byte State
        {
            get
            {
                if (Net.NetSession.IsRemoteClient)
                {
                    ObjectiveSpawner spawner = ObjectiveSpawner.Instance;
                    if (spawner == null) return 0;
                    if (_clientSpot < 0) _clientSpot = Array.FindIndex(spawner.spots, s => s.id == Lever.ObjectiveId);
                    return _clientSpot >= 0 ? spawner.VariantOf(_clientSpot) : (byte)0;
                }
                bool turning = _turnAt >= 0f;
                return (byte)((_hallOpen ? HallBit : 0) | (turning ? TurningBit : 0) | (turning || Time.time < _lockedUntil ? LockedBit : 0));
            }
        }

        public bool IsOpen(Gate gate) => gate.hall == HallOpen;

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            if (MapTerrain.Instance == null) return;
            foreach (Gate g in gates)
                g.Cells = MapTerrain.Instance.OpenCellsIn(g.obstacle.transform.position, g.halfSize, g.obstacle.transform.rotation);
        }

        // A lever was pulled all the way (server or offline).
        public void Pull()
        {
            if (Locked) return;
            _turnAt = Time.time + warnSeconds;
        }

        void Update()
        {
            bool server = !Net.NetSession.IsRemoteClient;
            if (server && _turnAt >= 0f && Time.time >= _turnAt)
            {
                _turnAt = -1f;
                _hallOpen = !_hallOpen;
                _lockedUntil = Time.time + lockSeconds;
            }

            // A player who just joined: wait for the server's state, or the doors would move when it arrives.
            if (!server && (ObjectiveSpawner.Instance == null || !ObjectiveSpawner.Instance.HasServerState)) return;
            bool hall = HallOpen;
            if (!_applied || hall != _appliedHall) Apply(hall, server);
            if (server && _carveAt >= 0f && Time.time >= _carveAt)
            {
                _carveAt = -1f;
                PushOut();
                foreach (Gate g in gates) g.obstacle.enabled = !IsOpen(g);
            }
            // A leap or a push that ended in a shut gate.
            if (server && _carveAt < 0f && Time.time >= _nextCheck)
            {
                _nextCheck = Time.time + 0.5f;
                PushOut();
            }
            MoveDoors(hall ? 1f : 0f);
        }

        void Apply(bool hall, bool server)
        {
            bool first = !_applied;
            _applied = true;
            _appliedHall = hall;
            if (MapTerrain.Instance != null)
                foreach (Gate g in gates) MapTerrain.Instance.SetBlocked(g.Cells, !IsOpen(g));
            if (first)
            {
                // The match's first state, or the one a player joins in: no doors moving. Clients don't path.
                _shown = hall ? 1f : 0f;
                foreach (Gate g in gates) g.obstacle.enabled = server && !IsOpen(g);
                return;
            }
            if (!server) return;
            // Open at once; shut once whoever stands in the way has landed.
            foreach (Gate g in gates)
                if (IsOpen(g)) g.obstacle.enabled = false;
            PushOut();
            _carveAt = Time.time + 0.5f;
        }

        // Everyone standing in a shut gate: a hop to the side of it they're nearer to.
        void PushOut()
        {
            foreach (Gate g in gates)
            {
                if (IsOpen(g)) continue;
                Transform at = g.obstacle.transform;
                foreach (Unit u in Unit.All)
                {
                    if (u == null || !u.IsAlive || u.IsStructure) continue;
                    Vector3 local = Quaternion.Inverse(at.rotation) * (u.transform.position - at.position);
                    if (Mathf.Abs(local.x) > g.halfSize.x || Mathf.Abs(local.z) > g.halfSize.y + u.radius * 0.5f) continue;
                    if (Leap.IsLeaping(u)) continue;
                    if (!u.TryGetComponent(out NavMeshAgent agent) || !agent.enabled) continue;
                    local.z = (local.z >= 0f ? 1f : -1f) * (g.halfSize.y + u.radius + 0.6f);
                    local.y = 0f;
                    if (!NavMesh.SamplePosition(at.position + at.rotation * local, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)) continue;
                    Leap.Perform(u, hit.position, 0.25f, 0.3f, null);
                }
            }
        }

        void MoveDoors(float target)
        {
            if (!Mathf.Approximately(_shown, target))
                foreach (Transform gear in gears)
                    if (gear != null) gear.Rotate(0f, (target > 0.5f ? 140f : -140f) * Time.deltaTime, 0f, Space.Self);
            _shown = Mathf.MoveTowards(_shown, target, Time.deltaTime / Mathf.Max(0.01f, moveSeconds));
            float eased = Mathf.SmoothStep(0f, 1f, _shown);
            foreach (Gate g in gates)
            {
                if (g.door == null) continue;
                float open = g.hall ? eased : 1f - eased;
                Vector3 p = g.door.localPosition;
                g.door.localPosition = new Vector3(p.x, -openDepth * open, p.z);
            }
        }

        // ---------- For bots ----------

        bool InChamber(Vector3 p)
        {
            foreach (Vector3 c in chambers)
                if ((new Vector3(p.x, 0f, p.z) - c).sqrMagnitude <= chamberRadius * chamberRadius) return true;
            return false;
        }

        // Roughly how far it is to walk, squared. A chamber whose gates are open is worth a longer walk from the lane; one
        // whose gates are shut is out of reach (a long way round). Only going in counts as nearer: if leaving did too, a bot
        // in the gateway would be pulled both ways.
        public float TravelSqr(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            d.y = 0f;
            bool fromIn = InChamber(from), toIn = InChamber(to);
            if (fromIn == toIn) return d.sqrMagnitude;
            Vector3 outside = fromIn ? to : from, chamber = fromIn ? from : to;
            bool laneSide = Mathf.Abs(outside.x) < Mathf.Abs(chamber.x);
            if (laneSide != HallOpen) return float.MaxValue;
            return laneSide && toIn ? d.sqrMagnitude * 0.36f : d.sqrMagnitude;
        }

        // A gate's corners on the ground (for the minimap).
        public static void Corners(Gate gate, Vector3[] corners)
        {
            Transform at = gate.obstacle.transform;
            Vector3 x = at.rotation * Vector3.right * gate.halfSize.x, z = at.rotation * Vector3.forward * gate.halfSize.y;
            corners[0] = at.position - x - z;
            corners[1] = at.position + x - z;
            corners[2] = at.position + x + z;
            corners[3] = at.position - x + z;
        }
    }
}
