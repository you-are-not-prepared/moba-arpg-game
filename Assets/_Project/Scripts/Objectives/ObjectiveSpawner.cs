using System;
using UnityEngine;

namespace Moba.Objectives
{
    // The map's objectives (game#51): each spot spawns its prefab at `firstSpawn` seconds of match time, and again
    // `respawn` seconds after whatever holds the spot is gone (the Juggernaut's spot is held by its ally after it
    // falls). Runs on the server (or offline); game-server clients get the timers from it through NetworkMatch.
    public class ObjectiveSpawner : MonoBehaviour
    {
        [Serializable]
        public class Spot
        {
            public string displayName;
            public GameObject prefab;
            public Vector3 position;
            public float yaw;
            public float firstSpawn = 240f;
            public float respawn = 300f;
        }

        public static ObjectiveSpawner Instance { get; private set; }

        public Spot[] spots = Array.Empty<Spot>();

        const float SyncInterval = 1f;

        GameObject[] _occupant;
        bool[] _occupied;
        float[] _nextAt;
        // Game-server clients: seconds until each spawn (-1 = up) when the server last said, and who holds it.
        float[] _remoteSeconds;
        Team[] _remoteHolder;
        float[] _remoteProgress;
        float _remoteAt, _nextSync;

        void Awake()
        {
            Instance = this;
            _occupant = new GameObject[spots.Length];
            _occupied = new bool[spots.Length];
            _nextAt = new float[spots.Length];
            _remoteSeconds = new float[spots.Length];
            _remoteHolder = new Team[spots.Length];
            _remoteProgress = new float[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                _nextAt[i] = spots[i].firstSpawn;
                _remoteSeconds[i] = spots[i].firstSpawn;
                _remoteHolder[i] = Team.Neutral;
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        float Now => GameManager.Instance != null ? GameManager.Instance.MatchTime : Time.timeSinceLevelLoad;

        void Update()
        {
            if (Net.NetSession.IsRemoteClient) return;
            for (int i = 0; i < spots.Length; i++)
            {
                if (_occupied[i])
                {
                    if (_occupant[i] != null) continue;
                    _occupied[i] = false;
                    _nextAt[i] = Now + spots[i].respawn;
                }
                if (Now >= _nextAt[i]) Spawn(i);
            }
            if (Net.NetSession.IsNetworked && Time.unscaledTime >= _nextSync)
            {
                _nextSync = Time.unscaledTime + SyncInterval;
                var seconds = new float[spots.Length];
                var holders = new byte[spots.Length];
                var progress = new float[spots.Length];
                for (int i = 0; i < spots.Length; i++)
                {
                    seconds[i] = SecondsUntil(i);
                    holders[i] = (byte)HolderOf(i);
                    progress[i] = ProgressOf(i);
                }
                Net.NetworkMatch.Instance?.BroadcastObjectiveTimers(seconds, holders, progress);
            }
        }

        void Spawn(int i)
        {
            Spot spot = spots[i];
            if (spot.prefab == null) return;
            GameObject go = Instantiate(spot.prefab, spot.position, Quaternion.Euler(0f, spot.yaw, 0f));
            go.name = spot.prefab.name;
            foreach (IObjective objective in go.GetComponents<IObjective>()) objective.Spot = i;
            _occupant[i] = go;
            _occupied[i] = true;
            if (Net.NetSession.IsNetworked && go.TryGetComponent(out Unity.Netcode.NetworkObject networkObject))
                networkObject.Spawn(destroyWithScene: true);
            ObjectiveEvents.Raise(ObjectiveEventKind.Spawned, i, Team.Neutral);
        }

        // What holds a spot changes (the Juggernaut's ally takes over from the neutral).
        public void Replace(int spot, GameObject next)
        {
            if (spot < 0 || spot >= spots.Length) return;
            _occupant[spot] = next;
            _occupied[spot] = next != null;
        }

        // Seconds until the spot's next spawn, or -1 while something holds it.
        public float SecondsUntil(int spot)
        {
            if (Net.NetSession.IsRemoteClient)
                return _remoteSeconds[spot] < 0f ? -1f : Mathf.Max(0f, _remoteSeconds[spot] - (Time.unscaledTime - _remoteAt));
            return _occupied[spot] ? -1f : Mathf.Max(0f, _nextAt[spot] - Now);
        }

        // The team the spot's current holder fights for (Neutral while unclaimed or empty).
        public Team HolderOf(int spot)
        {
            if (Net.NetSession.IsRemoteClient) return _remoteHolder[spot];
            return _occupant[spot] != null && _occupant[spot].TryGetComponent(out Unit u) ? u.team : Team.Neutral;
        }

        // The holder's IObjectiveProgress (the Reliquary's opening): -1 = not ready or none, otherwise 0..1.
        public float ProgressOf(int spot)
        {
            if (Net.NetSession.IsRemoteClient) return _remoteProgress[spot];
            return _occupant[spot] != null && _occupant[spot].TryGetComponent(out IObjectiveProgress p) ? p.Progress : -1f;
        }

        public void SetFromServer(float[] seconds, byte[] holders, float[] progress)
        {
            _remoteAt = Time.unscaledTime;
            for (int i = 0; i < spots.Length && i < seconds.Length; i++)
            {
                _remoteProgress[i] = progress != null && i < progress.Length ? progress[i] : -1f;
                _remoteSeconds[i] = seconds[i];
                _remoteHolder[i] = i < holders.Length ? (Team)holders[i] : Team.Neutral;
            }
        }
    }

    // A component on an objective's prefab that wants to know its spot (to hand it over, as the Juggernaut does).
    public interface IObjective
    {
        int Spot { get; set; }
    }
}
