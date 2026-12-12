using System.Collections.Generic;
using UnityEngine;

namespace Moba.Objectives
{
    // The Reliquary (game#51): a sealed vault watched by keepers (neutrals that fight together). Once they are dead,
    // a hero who stands at the vault for `openSeconds` without taking damage opens it; an enemy hero there too
    // pauses it. Every hero on the opener's team gets `teamGold` and a pick of 1 of 3 mods (RelicPicks). The vault
    // is gone once opened, and the spot respawns. Decided on the server; clients show the state ObjectiveSpawner
    // sends them (the glow and the progress bar).
    public class Reliquary : MonoBehaviour, IObjective, IObjectiveProgress
    {
        public GameObject[] keeperPrefabs = System.Array.Empty<GameObject>();
        public float keeperDistance = 3.5f;
        public float openSeconds = 3f;
        [Tooltip("Edge distance from the vault a hero must be within to open it.")]
        public float openRange = 2f;
        public float radius = 1f;
        public int teamGold = 150;

        [Header("Looks")]
        public Transform progressBar;
        public Renderer glow;
        public Material sealedMaterial, readyMaterial;

        public int Spot { get; set; } = -1;

        // Every Reliquary on the map (bots look for them).
        public static readonly List<Reliquary> All = new();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        // The keepers are dead and the vault can be opened by standing next to it.
        public bool CanOpen => !_opened && !KeepersAlive;
        public float OpenDistance => radius + openRange;

        // -1 while the keepers live; otherwise how far the opening is (0..1).
        public float Progress => KeepersAlive ? -1f : _progress;

        readonly List<Unit> _keepers = new();
        float _progress;
        Unit _opener;
        bool _opened;
        int _clientSpot = -1;

        bool KeepersAlive
        {
            get
            {
                foreach (Unit k in _keepers)
                    if (k != null && k.IsAlive) return true;
                return false;
            }
        }

        void Start()
        {
            if (Net.NetSession.IsRemoteClient) return;
            var group = new List<NeutralAI>();
            for (int i = 0; i < keeperPrefabs.Length; i++)
            {
                float angle = 360f * i / keeperPrefabs.Length;
                Vector3 offset = Quaternion.Euler(0f, angle + transform.eulerAngles.y, 0f) * Vector3.forward * keeperDistance;
                Vector3 at = transform.position + offset;
                if (UnityEngine.AI.NavMesh.SamplePosition(at, out UnityEngine.AI.NavMeshHit hit, 2f, UnityEngine.AI.NavMesh.AllAreas))
                    at = hit.position;
                GameObject keeper = Instantiate(keeperPrefabs[i], at, Quaternion.LookRotation(offset.sqrMagnitude > 0.01f ? offset : Vector3.forward));
                keeper.name = keeperPrefabs[i].name;
                if (keeper.TryGetComponent(out Unit unit)) _keepers.Add(unit);
                if (keeper.TryGetComponent(out NeutralAI ai)) group.Add(ai);
                if (Net.NetSession.IsNetworked && keeper.TryGetComponent(out Unity.Netcode.NetworkObject networkObject))
                    networkObject.Spawn(destroyWithScene: true);
            }
            foreach (NeutralAI ai in group) ai.group = group;
            Unit.AnyDamaged += OnAnyDamaged;
        }

        void OnDestroy() => Unit.AnyDamaged -= OnAnyDamaged;

        // Damage to the hero opening it starts the opening over.
        void OnAnyDamaged(Unit victim, Unit source, float amount)
        {
            if (victim != null && victim == _opener && amount > 0f) _progress = 0f;
        }

        void Update()
        {
            if (Net.NetSession.IsRemoteClient)
            {
                ShowState(ClientProgress());
                return;
            }
            if (_opened) return;
            if (KeepersAlive)
            {
                _opener = null;
                _progress = 0f;
                ShowState(-1f);
                return;
            }

            bool blue = false, red = false;
            Unit closest = null;
            float closestDistance = float.MaxValue;
            foreach (Unit u in Unit.All)
            {
                if (u.kind != UnitKind.Hero || !u.IsAlive || u.team == Team.Neutral) continue;
                float d = EdgeDistance(u);
                if (d > openRange) continue;
                if (u.team == Team.Blue) blue = true;
                else red = true;
                if (d < closestDistance)
                {
                    closestDistance = d;
                    closest = u;
                }
            }
            if (_opener == null || !_opener.IsAlive || EdgeDistance(_opener) > openRange)
            {
                _opener = closest;
                _progress = 0f;
            }
            if (_opener != null && !(blue && red))
            {
                _progress += Time.deltaTime / Mathf.Max(0.1f, openSeconds);
                if (_progress >= 1f) Open(_opener);
            }
            ShowState(_progress);
        }

        float EdgeDistance(Unit u)
        {
            Vector3 d = u.transform.position - transform.position;
            d.y = 0f;
            return d.magnitude - radius - u.radius;
        }

        void Open(Unit opener)
        {
            Team team = opener.team;
            _opened = true;
            ObjectiveRewards.PayTeam(team, teamGold, 0f);
            GameManager game = GameManager.Instance;
            if (game != null)
                foreach (HeroController hero in game.heroes)
                    if (hero != null && hero.Unit.team == team) RelicPicks.Offer(hero);
            ObjectiveEvents.Raise(ObjectiveEventKind.Taken, Spot, team, by: opener);
            Destroy(gameObject);
        }

        // Game-server clients: this vault's spot is the one at its position.
        float ClientProgress()
        {
            ObjectiveSpawner spawner = ObjectiveSpawner.Instance;
            if (spawner == null) return -1f;
            if (_clientSpot < 0)
            {
                float best = float.MaxValue;
                for (int i = 0; i < spawner.spots.Length; i++)
                {
                    float d = Vector3.Distance(spawner.spots[i].position, transform.position);
                    if (d < best)
                    {
                        best = d;
                        _clientSpot = i;
                    }
                }
            }
            return _clientSpot >= 0 ? spawner.ProgressOf(_clientSpot) : -1f;
        }

        void ShowState(float progress)
        {
            if (glow != null)
            {
                Material m = progress < 0f ? sealedMaterial : readyMaterial;
                if (m != null && glow.sharedMaterial != m) glow.sharedMaterial = m;
            }
            if (progressBar != null)
            {
                float p = Mathf.Clamp01(progress);
                progressBar.gameObject.SetActive(p > 0f);
                Vector3 s = progressBar.localScale;
                progressBar.localScale = new Vector3(Mathf.Max(0.001f, p * 2f), s.y, s.z);
            }
        }
    }

    // An objective whose state clients need to draw (the Reliquary's opening): -1 = not ready, otherwise 0..1.
    public interface IObjectiveProgress
    {
        float Progress { get; }
        // Whose progress it is (Neutral: nobody's in particular).
        Team ProgressTeam => Team.Neutral;
    }
}
