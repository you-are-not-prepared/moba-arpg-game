using System;
using System.Collections.Generic;
using Moba.Abilities;
using UnityEngine;
using UnityEngine.AI;

namespace Moba.Objectives
{
    // Skyreach's wind currents (game#107; proposal in moba-arpg-ideas maps-and-layouts/three-more-maps). Each current
    // joins two rings on different islands, both ways. A hero that stands in a ring for `startDelay` is carried along an
    // arc to the other one in `rideSeconds`: it can't act on the way, but it can be hit. The landing ring glows
    // `warnSeconds` before the hero arrives, for everyone who can see it. Whoever just landed has to step out of the
    // ring before it carries them again.
    //
    // The server (or the offline game) runs the rides; clients see them through the position sync. Bots path over the
    // currents as NavMesh links (an area of their own), and only ride where their path goes. Players choose: their
    // orders never path through the wind. Creeps and monsters don't use it.
    public class WindCurrents : MonoBehaviour
    {
        // The links' NavMesh area (named "Wind" in the project's areas).
        public const int WindArea = 4;
        const int WindMask = 1 << WindArea;

        [Serializable]
        public class Current
        {
            public Vector3 a, b;
            [Tooltip("Wisps drifting along the arc (looks only): the first half from a to b, the rest back.")]
            public Transform[] wisps = Array.Empty<Transform>();
        }

        public static WindCurrents Instance { get; private set; }

        public Current[] currents = Array.Empty<Current>();
        public float ringRadius = 2f;
        public float startDelay = 0.3f;
        public float rideSeconds = 1.2f;
        public float warnSeconds = 0.5f;
        [Tooltip("How high the arc goes.")]
        public float height = 4f;
        [Tooltip("The clouds below the islands, drifting slowly (looks only).")]
        public Transform clouds;

        class Rider
        {
            // Looked up once: they don't change during a match.
            public bool Bot;
            public NavMeshAgent Agent;
            // The ring the hero stands in (current * 2, + 1 for its b end), or -1.
            public int Ring = -1;
            public float Since;
            // Just carried here: no ride until it has stepped out.
            public bool Landed;
        }

        readonly Dictionary<Unit, Rider> _riders = new();
        float _nextMasks;

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // The ring a point is in, or -1.
        public int RingAt(Vector3 p)
        {
            for (int i = 0; i < currents.Length; i++)
            {
                if (InRing(p, currents[i].a)) return i * 2;
                if (InRing(p, currents[i].b)) return i * 2 + 1;
            }
            return -1;
        }

        bool InRing(Vector3 p, Vector3 ring) => Distance(p, ring) <= ringRadius;

        static float Distance(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }

        // How far it is from one place to another for someone who rides the wind (straight lines, at most one ride).
        // Bots use it to judge what's near: islands far apart on foot are close by current.
        public float Travel(Vector3 from, Vector3 to)
        {
            const float ride = 2f; // what a ride costs, as a walk
            float best = Distance(from, to);
            foreach (Current c in currents)
            {
                best = Mathf.Min(best, Distance(from, c.a) + ride + Distance(c.b, to));
                best = Mathf.Min(best, Distance(from, c.b) + ride + Distance(c.a, to));
            }
            return best;
        }

        // Where an order to go to `goal` really leads: the goal if the hero can walk there (bots: or ride), otherwise the
        // last ground it can reach on the straight line to it, i.e. the edge of its island. (Unity's own partial paths
        // end wherever suits the pathfinder.) Returns the goal on maps without currents.
        public static Vector3 Reachable(Unit unit, Vector3 goal) => Instance != null ? Instance.FindReachable(unit, goal) : goal;

        Vector3 FindReachable(Unit unit, Vector3 goal)
        {
            // Chases ask every frame. A goal that can't be reached takes a search, so its answer is kept for longer, also
            // while the target moves a little.
            if (_reached.TryGetValue(unit, out var last) && Time.time < last.Until && Distance(last.Goal, goal) < last.Slack) return last.Point;
            _path ??= new NavMeshPath();
            int mask = RiderOf(unit).Bot ? NavMesh.AllAreas : NavMesh.AllAreas & ~WindMask;
            Vector3 from = unit.transform.position, point = from;
            bool direct = false;
            if (NavMesh.SamplePosition(from, out NavMeshHit start, 2f, mask))
            {
                float length = Distance(from, goal);
                for (float d = 0f; d <= length; d += 1f)
                {
                    Vector3 p = Vector3.MoveTowards(new Vector3(goal.x, 0f, goal.z), from, d);
                    if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 1.2f, mask)) continue;
                    if (!NavMesh.CalculatePath(start.position, hit.position, mask, _path) || _path.status != NavMeshPathStatus.PathComplete) continue;
                    point = hit.position;
                    direct = d == 0f;
                    break;
                }
            }
            _reached[unit] = direct ? (goal, point, Time.time + 0.25f, 0.3f) : (goal, point, Time.time + 0.5f, 2f);
            return point;
        }

        readonly Dictionary<Unit, (Vector3 Goal, Vector3 Point, float Until, float Slack)> _reached = new();
        NavMeshPath _path;

        // A point on a current's arc (t from 0 at a to 1 at b).
        public Vector3 PointOn(Current c, float t) =>
            Vector3.Lerp(c.a, c.b, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * height);

        void Update()
        {
            UpdateLooks();
            if (Net.NetSession.IsRemoteClient) return;
            if (Time.time >= _nextMasks)
            {
                _nextMasks = Time.time + 0.25f;
                UpdateAreaMasks();
            }
            foreach (Unit u in Unit.All)
                if (u.kind == UnitKind.Hero) UpdateHero(u);
        }

        Rider RiderOf(Unit u)
        {
            if (!_riders.TryGetValue(u, out Rider r))
                _riders[u] = r = new Rider { Bot = u.GetComponent<Bots.BotBrain>() != null, Agent = u.GetComponent<NavMeshAgent>() };
            return r;
        }

        void UpdateHero(Unit u)
        {
            Rider r = RiderOf(u);
            if (!u.IsAlive || Leap.IsLeaping(u))
            {
                r.Since = Time.time;
                return;
            }
            int ring = RingAt(u.transform.position);
            if (ring != r.Ring)
            {
                r.Ring = ring;
                r.Since = Time.time;
                r.Landed = false;
            }
            if (ring < 0) return;
            bool onLink = r.Agent != null && r.Agent.enabled && r.Agent.isOnOffMeshLink;
            // A bot rides where its path crosses; a player by standing in a ring it didn't just land in.
            bool wants = r.Bot ? onLink : !r.Landed;
            if (!wants || Stun.IsStunned(u) || Root.IsRooted(u) || Channel.IsChanneling(u))
            {
                r.Since = Time.time;
                return;
            }
            if (Time.time - r.Since >= startDelay) Ride(u, r);
        }

        void Ride(Unit u, Rider r)
        {
            Current c = currents[r.Ring / 2];
            bool fromA = r.Ring % 2 == 0;
            Vector3 to = fromA ? c.b : c.a;
            r.Ring = fromA ? r.Ring + 1 : r.Ring - 1;
            r.Landed = true;
            SpellLook.Play(SpellLookKind.Pulse, DamageType.Air, u, u.transform.position, Vector3.zero, ringRadius, 0f);
            Leap.Carry(u, to, rideSeconds, height);
            Delayed.Run(Mathf.Max(0f, rideSeconds - warnSeconds), () =>
                WorldLook.Show(WorldLookKind.Ring, DamageType.Air, null, null, to, to, ringRadius, warnSeconds + 0.2f));
        }

        // Bots path over the links and wait at their start for the ride; nobody else's path uses them.
        void UpdateAreaMasks()
        {
            foreach (Unit u in Unit.All)
            {
                if (u == null || !u.TryGetComponent(out NavMeshAgent agent)) continue;
                bool bot = u.kind == UnitKind.Hero && u.GetComponent<Bots.BotBrain>() != null;
                int mask = bot ? agent.areaMask | WindMask : agent.areaMask & ~WindMask;
                if (mask != agent.areaMask) agent.areaMask = mask;
                if (agent.autoTraverseOffMeshLink) agent.autoTraverseOffMeshLink = false;
            }
        }

        // Wisps drifting along each arc, both ways, and the clouds below.
        void UpdateLooks()
        {
            if (Application.isBatchMode) return;
            for (int i = 0; i < currents.Length; i++)
            {
                Current c = currents[i];
                int half = Mathf.Max(1, c.wisps.Length / 2);
                for (int k = 0; k < c.wisps.Length; k++)
                {
                    if (c.wisps[k] == null) continue;
                    float t = Mathf.Repeat(Time.time / (rideSeconds * 2f) + (k % half) / (float)half + i * 0.13f, 1f);
                    if (k >= half) t = 1f - t;
                    Vector3 at = PointOn(c, t), next = PointOn(c, t + (k >= half ? -0.02f : 0.02f));
                    c.wisps[k].SetPositionAndRotation(at + Vector3.up * 0.4f, Quaternion.LookRotation(next - at));
                }
            }
            if (clouds != null) clouds.localPosition = new Vector3(Mathf.Sin(Time.time * 0.03f) * 8f, 0f, Mathf.Cos(Time.time * 0.02f) * 5f);
        }
    }
}
