using System;
using UnityEngine;
using UnityEngine.AI;

namespace Moba.Objectives
{
    // Tidewater's tide (game#83; proposal in moba-arpg-ideas maps-and-layouts/tidewater-and-breach). Low tide comes
    // every `period` seconds from `firstLow`, lasts `lowSeconds`, and the water takes `returnSeconds` to come back. While
    // the tide is out the sandbars are walkable; when it comes back, units still on one are washed to the nearest dry
    // ground (not hurt) and carving obstacles close the bars again.
    //
    // Everything follows match time, which game-server clients get from the server, so clients show the same tide with
    // no messages of their own; washing units ashore, the obstacles and the NavMesh area masks run on the server (or
    // offline). Sandbars are baked as their own NavMesh area: creeps and monsters never use it, bots only when they
    // have time to get off before the water returns.
    public class Tide : MonoBehaviour
    {
        public enum Phase { High, Low, Returning }

        // The sandbars' NavMesh area (named "Sandbar" in the project's areas).
        public const int SandbarArea = 3;
        const int SandbarMask = 1 << SandbarArea;

        [Serializable]
        public class Segment
        {
            public Vector3 a, b;
            public float halfWidth;
        }

        public static Tide Instance { get; private set; }

        [Header("Timing (seconds of match time)")]
        public float firstLow = 60f;
        public float period = 120f;
        public float lowSeconds = 40f;
        public float returnSeconds = 3f;
        public float warnSeconds = 10f;
        [Tooltip("Bots only walk onto a sandbar when at least this long is left before the water is back.")]
        public float botMargin = 12f;

        [Header("Map")]
        [Tooltip("The sandbars, one box per straight piece (the minimap draws them at low tide).")]
        public Segment[] segments = Array.Empty<Segment>();
        [Tooltip("Carve the sandbars shut while the tide is in.")]
        public NavMeshObstacle[] obstacles = Array.Empty<NavMeshObstacle>();
        // Two bit grids over the map: water (the lagoon with the sandbars) and sandbar cells.
        public Vector2 worldMin;
        public float cellSize = 0.5f;
        public int size;
        public byte[] wetBits = Array.Empty<byte>();
        public byte[] barBits = Array.Empty<byte>();

        [Header("Looks")]
        [Tooltip("The sandbars' sand: under the water at high tide, raised to sandUpY at low tide.")]
        public Transform[] sand = Array.Empty<Transform>();
        public float sandDownY = -0.03f, sandUpY = -0.008f;
        [Tooltip("Pale shallows over the sandbars, shown while the tide is in.")]
        public GameObject[] shallows = Array.Empty<GameObject>();

        // The scene starts at high tide, with the obstacles carving.
        bool _barsOpen;
        float _carveAt = -1f, _nextMasks;
        float _shownRise = -1f;
        bool _shownShallows, _looksShown;

        void Awake() => Instance = this;

        // Game-server clients don't path, so they don't carve.
        void Start()
        {
            if (Net.NetSession.IsRemoteClient) SetCarving(false);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        float Now => GameManager.Instance != null ? GameManager.Instance.MatchTime : Time.timeSinceLevelLoad;

        // The tide at match time `t`, and the seconds until that phase ends.
        public Phase PhaseAt(float t, out float secondsLeft)
        {
            if (t < firstLow)
            {
                secondsLeft = firstLow - t;
                return Phase.High;
            }
            float s = (t - firstLow) % period;
            if (s < lowSeconds)
            {
                secondsLeft = lowSeconds - s;
                return Phase.Low;
            }
            if (s < lowSeconds + returnSeconds)
            {
                secondsLeft = lowSeconds + returnSeconds - s;
                return Phase.Returning;
            }
            secondsLeft = period - s;
            return Phase.High;
        }

        public Phase Current(out float secondsLeft) => PhaseAt(Now, out secondsLeft);

        // Sandbars are walkable while the tide is out and while the water is coming back.
        public bool BarsUp => Current(out _) != Phase.High;

        // Seconds left before the sandbars close (0 at high tide).
        public float SecondsUntilClosed()
        {
            Phase phase = Current(out float left);
            return phase == Phase.Low ? left + returnSeconds : phase == Phase.Returning ? left : 0f;
        }

        // A bot may use a sandbar now: the tide is out, with time to cross before the water is back.
        public bool SafeForBots => SecondsUntilClosed() > botMargin;

        public bool IsWet(Vector3 p) => Bit(wetBits, p);
        public bool OnSandbar(Vector3 p) => Bit(barBits, p);

        bool Bit(byte[] bits, Vector3 p)
        {
            int x = Mathf.FloorToInt((p.x - worldMin.x) / cellSize), z = Mathf.FloorToInt((p.z - worldMin.y) / cellSize);
            if (x < 0 || z < 0 || x >= size || z >= size) return false;
            int i = z * size + x;
            return (i >> 3) < bits.Length && (bits[i >> 3] & (1 << (i & 7))) != 0;
        }

        // A sandbar piece's corners on the ground (for the minimap).
        public static void Corners(Segment s, Vector3[] corners)
        {
            Vector3 along = s.b - s.a;
            along.y = 0f;
            Vector3 side = new Vector3(-along.z, 0f, along.x).normalized * s.halfWidth;
            corners[0] = s.a - side;
            corners[1] = s.b - side;
            corners[2] = s.b + side;
            corners[3] = s.a + side;
        }

        void Update()
        {
            UpdateLooks();
            if (Net.NetSession.IsRemoteClient) return;

            bool open = BarsUp;
            if (open && !_barsOpen)
            {
                _barsOpen = true;
                _carveAt = -1f;
                SetCarving(false);
            }
            else if (!open && _barsOpen)
            {
                _barsOpen = false;
                // Nobody paths onto a sandbar from now on; everyone on one hops off, then the bars close once they've landed.
                UpdateAreaMasks();
                WashAshore();
                _carveAt = Time.time + 0.75f;
            }
            if (_carveAt > 0f && Time.time >= _carveAt)
            {
                _carveAt = -1f;
                WashAshore();
                SetCarving(true);
            }
            if (Time.time >= _nextMasks)
            {
                _nextMasks = Time.time + 0.5f;
                UpdateAreaMasks();
                // Anyone who still ended up on a closed sandbar (a leap or a push that landed there): wash them off too.
                if (!open && _carveAt < 0f) WashAshore();
            }
        }

        void SetCarving(bool on)
        {
            foreach (NavMeshObstacle o in obstacles)
                if (o != null) o.enabled = on;
        }

        // Everyone still on a sandbar when the water is back: a quick hop to the nearest dry ground.
        void WashAshore()
        {
            foreach (Unit u in Unit.All)
            {
                if (u == null || !u.IsAlive || u.IsStructure || Leap.IsLeaping(u) || !OnSandbar(u.transform.position)) continue;
                if (!u.TryGetComponent(out NavMeshAgent agent) || !agent.enabled) continue;
                if (!NearestDry(u.transform.position, out Vector3 to)) continue;
                float distance = Vector3.Distance(u.transform.position, to);
                Leap.Perform(u, to, Mathf.Clamp(distance / 14f, 0.3f, 0.7f), 0.5f, null);
            }
        }

        // The nearest walkable spot off the water, searched in rings of 0.5m.
        bool NearestDry(Vector3 from, out Vector3 point)
        {
            for (float r = 0.5f; r <= 30f; r += 0.5f)
            {
                int steps = Mathf.Max(12, Mathf.CeilToInt(r * 6f));
                for (int k = 0; k < steps; k++)
                {
                    float a = k * Mathf.PI * 2f / steps;
                    Vector3 q = from + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                    if (IsWet(q) || !NavMesh.SamplePosition(q, out NavMeshHit hit, 0.4f, NavMesh.AllAreas)
                        || IsWet(hit.position)) continue;
                    point = hit.position;
                    return true;
                }
            }
            point = from;
            return false;
        }

        // While the tide is in nobody paths over sandbars. While it's out, creeps and monsters still don't, and bots
        // only while there's time to get across. A bot standing on one keeps it, so it can walk off.
        void UpdateAreaMasks()
        {
            bool open = BarsUp, botsMay = SafeForBots;
            foreach (Unit u in Unit.All)
            {
                if (u == null || !u.IsAlive || !u.TryGetComponent(out NavMeshAgent agent)) continue;
                bool allow;
                if (u.kind == UnitKind.Creep || u.kind == UnitKind.Monster) allow = false;
                else if (u.kind == UnitKind.Hero && u.GetComponent<Bots.BotBrain>() != null)
                    allow = botsMay || OnSandbar(u.transform.position);
                else allow = open;
                int mask = allow ? agent.areaMask | SandbarMask : agent.areaMask & ~SandbarMask;
                if (mask != agent.areaMask) agent.areaMask = mask;
            }
        }

        // The sand rises in 2s as the tide goes out and sinks as the water comes back; the shallows show while it's in.
        void UpdateLooks()
        {
            Phase phase = Current(out float left);
            float rise = phase switch
            {
                Phase.Low => Mathf.Clamp01((lowSeconds - left) / 2f),
                Phase.Returning => Mathf.Clamp01(left / Mathf.Max(0.01f, returnSeconds)),
                _ => 0f,
            };
            if (!Mathf.Approximately(rise, _shownRise))
            {
                _shownRise = rise;
                float y = Mathf.Lerp(sandDownY, sandUpY, rise);
                foreach (Transform t in sand)
                    if (t != null) t.localPosition = new Vector3(t.localPosition.x, y, t.localPosition.z);
            }
            bool showShallows = rise < 0.5f;
            if (showShallows != _shownShallows || !_looksShown)
            {
                _looksShown = true;
                _shownShallows = showShallows;
                foreach (GameObject s in shallows)
                    if (s != null) s.SetActive(showShallows);
            }
        }
    }
}
