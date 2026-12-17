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
            [Tooltip("The kind's id for match history (\"juggernaut\", \"shrine_ember\", \"shard\").")]
            public string id;
            public string displayName;
            public GameObject prefab;
            public Vector3 position;
            public float yaw;
            public float firstSpawn = 240f;
            public float respawn = 300f;
            [Tooltip("Spots with the same group share one entry in the HUD's top bar (\"Shrines\", \"Essence Shards\").")]
            public string group;
            [Tooltip("The banner when it appears (empty: \"The <name> has appeared\").")]
            public string spawnBanner;
            [Tooltip("More than 0: a banner this many seconds before it appears.")]
            public float warnSeconds;
            [Tooltip("Drawn on the minimap while up (objectives that aren't units).")]
            public bool marker;
            [Tooltip("Spawns in waves every `respawn` seconds from `firstSpawn`, whether or not the last one was taken; " +
                     "a new wave replaces a leftover (Essence Shards: every spot of a wave is the same kind).")]
            public bool fixedWaves;
            [Tooltip("More than 0 (fixed waves only): a wave nobody took is gone this many seconds after it appeared " +
                     "(Tidewater's shards, washed away by the tide).")]
            public float lifetime;

            public string Label => string.IsNullOrEmpty(group) ? displayName : group;
        }

        public static ObjectiveSpawner Instance { get; private set; }

        public Spot[] spots = Array.Empty<Spot>();

        // Often enough for a capture bar to move smoothly-ish.
        const float SyncInterval = 0.25f;

        GameObject[] _occupant;
        bool[] _occupied;
        float[] _nextAt;
        int[] _wave;
        // Game-server clients: seconds until each spawn (-1 = up) when the server last said, and who holds it.
        float[] _remoteSeconds;
        Team[] _remoteHolder;
        float[] _remoteProgress;
        Team[] _remoteProgressTeam;
        byte[] _remoteVariant;
        float _remoteAt, _nextSync;

        void Awake()
        {
            Instance = this;
            _occupant = new GameObject[spots.Length];
            _occupied = new bool[spots.Length];
            _nextAt = new float[spots.Length];
            _wave = new int[spots.Length];
            _remoteSeconds = new float[spots.Length];
            _remoteHolder = new Team[spots.Length];
            _remoteProgress = new float[spots.Length];
            _remoteProgressTeam = new Team[spots.Length];
            _remoteVariant = new byte[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                _nextAt[i] = spots[i].firstSpawn;
                _wave[i] = -1;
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
                if (spots[i].fixedWaves)
                {
                    UpdateWaves(i);
                    continue;
                }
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
                var progressTeams = new byte[spots.Length];
                var variants = new byte[spots.Length];
                for (int i = 0; i < spots.Length; i++)
                {
                    seconds[i] = SecondsUntil(i);
                    holders[i] = (byte)HolderOf(i);
                    progress[i] = ProgressOf(i);
                    progressTeams[i] = (byte)ProgressTeamOf(i);
                    variants[i] = VariantOf(i);
                }
                Net.NetworkMatch.Instance?.BroadcastObjectiveTimers(seconds, holders, progress, progressTeams, variants);
            }
        }

        void UpdateWaves(int i)
        {
            Spot spot = spots[i];
            if (_occupied[i] && _occupant[i] == null) _occupied[i] = false;
            if (Now < spot.firstSpawn) return;
            int wave = Mathf.FloorToInt((Now - spot.firstSpawn) / Mathf.Max(1f, spot.respawn));
            _nextAt[i] = spot.firstSpawn + (wave + 1) * Mathf.Max(1f, spot.respawn);
            if (spot.lifetime > 0f && _occupant[i] != null && wave == _wave[i]
                && Now >= spot.firstSpawn + wave * Mathf.Max(1f, spot.respawn) + spot.lifetime)
            {
                Destroy(_occupant[i]);
                _occupant[i] = null;
                _occupied[i] = false;
            }
            if (wave <= _wave[i]) return;
            _wave[i] = wave;
            if (_occupant[i] != null) Destroy(_occupant[i]);
            Spawn(i);
        }

        // Which wave a fixed-wave spot is on (0 = the first), for the objective's kind.
        public int WaveOf(int spot) => spot >= 0 && spot < spots.Length ? Mathf.Max(0, _wave[spot]) : 0;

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
            if (_occupant[spot] == null) return Team.Neutral;
            if (_occupant[spot].TryGetComponent(out Unit u)) return u.team;
            return _occupant[spot].TryGetComponent(out IObjectiveHolder h) ? h.Holder : Team.Neutral;
        }

        // The team whose progress ProgressOf is (a Shrine's capturer; Neutral when it has none).
        public Team ProgressTeamOf(int spot)
        {
            if (Net.NetSession.IsRemoteClient) return _remoteProgressTeam[spot];
            return _occupant[spot] != null && _occupant[spot].TryGetComponent(out IObjectiveProgress p) ? p.ProgressTeam : Team.Neutral;
        }

        // A small number the objective's look depends on (an Essence Shard's kind).
        public byte VariantOf(int spot)
        {
            if (Net.NetSession.IsRemoteClient) return _remoteVariant[spot];
            return _occupant[spot] != null && _occupant[spot].TryGetComponent(out IObjectiveVariant v) ? v.Variant : (byte)0;
        }

        // The spot an objective at `position` belongs to (game-server clients, where spots aren't handed out).
        public int SpotNear(Vector3 position)
        {
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < spots.Length; i++)
            {
                float d = Vector3.Distance(spots[i].position, position);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = i;
                }
            }
            return best;
        }

        // The holder's IObjectiveProgress (the Reliquary's opening): -1 = not ready or none, otherwise 0..1.
        public float ProgressOf(int spot)
        {
            if (Net.NetSession.IsRemoteClient) return _remoteProgress[spot];
            return _occupant[spot] != null && _occupant[spot].TryGetComponent(out IObjectiveProgress p) ? p.Progress : -1f;
        }

        // A client has had the server's state at least once (a player who just joined hasn't yet, for up to a quarter second).
        public bool HasServerState => !Net.NetSession.IsRemoteClient || _remoteAt > 0f;

        public void SetFromServer(float[] seconds, byte[] holders, float[] progress, byte[] progressTeams, byte[] variants)
        {
            _remoteAt = Time.unscaledTime;
            for (int i = 0; i < spots.Length && i < seconds.Length; i++)
            {
                _remoteProgress[i] = progress != null && i < progress.Length ? progress[i] : -1f;
                _remoteProgressTeam[i] = progressTeams != null && i < progressTeams.Length ? (Team)progressTeams[i] : Team.Neutral;
                _remoteVariant[i] = variants != null && i < variants.Length ? variants[i] : (byte)0;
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

    // An objective that isn't a unit but can be held by a team (a Shrine).
    public interface IObjectiveHolder
    {
        Team Holder { get; }
    }

    // See ObjectiveSpawner.VariantOf.
    public interface IObjectiveVariant
    {
        byte Variant { get; }
    }
}
