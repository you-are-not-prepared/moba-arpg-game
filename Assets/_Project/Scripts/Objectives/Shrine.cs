using UnityEngine;

namespace Moba.Objectives
{
    // A Shrine (game#51): a stone circle that a team captures by standing in it with no enemy hero inside (8s alone,
    // 6s with two, 5s with three or more). Taking one the enemy holds takes twice as long: their hold runs down
    // first, then the shrine is neutral and the capture starts. Both teams inside: nothing moves. While held, every
    // hero on the team gets `goldPerSecond` and `xpPerSecond` (or, on Zones, the zone's buff), and the shrine reveals
    // the ground around it. Shrines never go away; they change hands. Frontier's Outposts are
    // captured the same way (Outpost, on the same object). Decided on the server; clients draw the
    // state ObjectiveSpawner sends them.
    public class Shrine : MonoBehaviour, IObjective, IObjectiveHolder, IObjectiveProgress, IVisionArea
    {
        public float radius = 4f;
        [Tooltip("Capture seconds with 1, 2, 3+ heroes inside.")]
        public float[] captureSeconds = { 8f, 6f, 5f };
        public float revealRadius = 12f;
        public int goldPerSecond = 1;
        public float xpPerSecond = 2f;

        [Header("Zone buff (instead of gold and XP)")]
        public bool zoneBuff;
        public TimedBuff.Stats buff;

        [Header("Looks")]
        public Renderer ring;
        public Material neutralMaterial, blueMaterial, redMaterial;
        public Transform captureBar;
        public Renderer captureBarRenderer;

        public int Spot { get; set; } = -1;

        Team _owner = Team.Neutral, _capturer = Team.Neutral;
        float _progress, _nextTick;
        int _clientSpot = -1;

        public Team Holder => Net.NetSession.IsRemoteClient ? ClientSpawner(out int s) ? ObjectiveSpawner.Instance.HolderOf(s) : Team.Neutral : _owner;
        public float Progress => _progress;
        public Team ProgressTeam => _capturer;

        public Team VisionTeam => Holder;
        public Vector3 VisionCenter => transform.position;
        public float VisionRadius => revealRadius;

        // Every shrine on the map (bots look for them).
        public static readonly System.Collections.Generic.List<Shrine> All = new();

        void OnEnable()
        {
            FogOfWar.Areas.Add(this);
            All.Add(this);
        }

        void OnDisable()
        {
            FogOfWar.Areas.Remove(this);
            All.Remove(this);
        }

        void Update()
        {
            if (Net.NetSession.IsRemoteClient)
            {
                if (ClientSpawner(out int s))
                {
                    ObjectiveSpawner spawner = ObjectiveSpawner.Instance;
                    ShowState(spawner.HolderOf(s), spawner.ProgressOf(s), spawner.ProgressTeamOf(s));
                }
                return;
            }

            int blue = 0, red = 0;
            foreach (Unit u in Unit.All)
            {
                if (u.kind != UnitKind.Hero || !u.IsAlive || u.team == Team.Neutral) continue;
                Vector3 d = u.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > radius) continue;
                if (u.team == Team.Blue) blue++;
                else red++;
            }
            if ((blue > 0) != (red > 0))
            {
                Team present = blue > 0 ? Team.Blue : Team.Red;
                int count = Mathf.Max(blue, red);
                float step = Time.deltaTime / Mathf.Max(0.1f, captureSeconds[Mathf.Min(count, captureSeconds.Length) - 1]);
                Advance(present, step);
            }

            if (_owner != Team.Neutral && Time.time >= _nextTick)
            {
                _nextTick = Time.time + 1f;
                Reward(_owner);
            }
            ShowState(_owner, _progress, _capturer);
        }

        void Advance(Team present, float step)
        {
            if (present == _owner)
            {
                // The owners stand in it: their hold builds back up.
                _capturer = _owner;
                _progress = Mathf.Min(1f, _progress + step);
                return;
            }
            if (_capturer != present && _progress > 0f)
            {
                // Someone else's progress (or the owners' hold) runs down first.
                _progress -= step;
                if (_progress > 0f) return;
                _progress = 0f;
                _owner = Team.Neutral;
                _capturer = present;
                return;
            }
            _capturer = present;
            _progress += step;
            if (_progress < 1f) return;
            _progress = 1f;
            _owner = present;
            _nextTick = Time.time + 1f;
            ObjectiveEvents.Raise(ObjectiveEventKind.Taken, Spot, present);
        }

        void Reward(Team team)
        {
            if (!zoneBuff)
            {
                if (goldPerSecond <= 0 && xpPerSecond <= 0f) return; // an Outpost: its value is position
                ObjectiveRewards.PayTeam(team, goldPerSecond, xpPerSecond);
                return;
            }
            GameManager game = GameManager.Instance;
            if (game == null) return;
            foreach (HeroController hero in game.heroes)
                if (hero != null && hero.Unit.team == team)
                    TimedBuff.Apply(hero.Unit, $"shrine_{Spot}", 1.5f, buff, showRing: false);
        }

        bool ClientSpawner(out int spot)
        {
            ObjectiveSpawner spawner = ObjectiveSpawner.Instance;
            if (spawner != null && _clientSpot < 0) _clientSpot = spawner.SpotNear(transform.position);
            spot = _clientSpot;
            return spawner != null && spot >= 0;
        }

        void ShowState(Team owner, float progress, Team capturer)
        {
            if (ring != null)
            {
                Material m = owner == Team.Blue ? blueMaterial : owner == Team.Red ? redMaterial : neutralMaterial;
                if (m != null && ring.sharedMaterial != m) ring.sharedMaterial = m;
            }
            if (captureBar == null) return;
            // The bar shows a capture in progress (or a hold being run down), not a full, quiet hold.
            bool show = progress > 0f && (progress < 1f || owner != capturer);
            captureBar.gameObject.SetActive(show);
            if (!show) return;
            Vector3 s = captureBar.localScale;
            captureBar.localScale = new Vector3(Mathf.Max(0.001f, progress * 3f), s.y, s.z);
            if (captureBarRenderer != null)
            {
                Material m = capturer == Team.Blue ? blueMaterial : capturer == Team.Red ? redMaterial : neutralMaterial;
                if (m != null && captureBarRenderer.sharedMaterial != m) captureBarRenderer.sharedMaterial = m;
            }
        }
    }
}
