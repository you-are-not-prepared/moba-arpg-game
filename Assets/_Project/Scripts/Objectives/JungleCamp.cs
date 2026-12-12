using System.Collections.Generic;
using UnityEngine;

namespace Moba.Objectives
{
    // A jungle camp (game#50): a small group of neutral monsters that appears at `firstSpawn` seconds of match time
    // and comes back `respawn` seconds after the last one dies. Each monster pays its bounty (Unit.goldBounty,
    // xpBounty) to the hero that lands the last hit, like a creep. Hitting one provokes the whole camp. No banner, no HUD timer: camps are the jungle's
    // everyday gold, not an objective. Runs on the server (or offline); clients get the monsters as network objects.
    public class JungleCamp : MonoBehaviour
    {
        public GameObject[] monsters = System.Array.Empty<GameObject>();
        [Tooltip("Where each monster stands, from the camp's centre.")]
        public Vector3[] offsets = System.Array.Empty<Vector3>();
        public float firstSpawn = 60f;
        public float respawn = 90f;

        public static readonly List<JungleCamp> All = new();

        readonly List<Unit> _alive = new();
        float _nextAt;
        bool _up;

        void Awake() => _nextAt = firstSpawn;
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        float Now => GameManager.Instance != null ? GameManager.Instance.MatchTime : Time.timeSinceLevelLoad;

        void Update()
        {
            if (Net.NetSession.IsRemoteClient) return;
            if (_up)
            {
                _alive.RemoveAll(u => u == null || !u.IsAlive);
                if (_alive.Count > 0) return;
                _up = false;
                _nextAt = Now + respawn;
            }
            if (Now >= _nextAt) Spawn();
        }

        void Spawn()
        {
            _up = true;
            var group = new List<NeutralAI>();
            for (int i = 0; i < monsters.Length; i++)
            {
                if (monsters[i] == null) continue;
                Vector3 offset = i < offsets.Length ? offsets[i] : Vector3.zero;
                Vector3 facing = -offset;
                facing.y = 0f;
                Quaternion rotation = facing.sqrMagnitude > 0.01f ? Quaternion.LookRotation(facing) : transform.rotation;
                GameObject go = Instantiate(monsters[i], transform.position + offset, rotation);
                go.name = monsters[i].name;
                if (Net.NetSession.IsNetworked && go.TryGetComponent(out Unity.Netcode.NetworkObject networkObject))
                    networkObject.Spawn(destroyWithScene: true);
                if (go.TryGetComponent(out Unit unit)) _alive.Add(unit);
                if (go.TryGetComponent(out NeutralAI ai))
                {
                    ai.group = group;
                    group.Add(ai);
                }
            }
        }
    }
}
