using Moba.Abilities;
using UnityEngine;

namespace Moba.Objectives
{
    // Ironpass's War Cart: a siege mortar on the railway between the two bases. A team pushes it toward the enemy's end
    // by standing within `radius` with no enemy hero inside (more heroes push faster); with both teams there it stands
    // still, and left alone for `rollBackAfter` seconds it rolls back to the middle. At the enemy's end it shells the
    // foremost standing tower of every lane (the core once no tower can be hit), pays the team, and is gone until
    // ObjectiveSpawner brings the next one.
    //
    // Decided on the server (or offline). Clients get where it is on the rails as the objective's progress (0 = Blue's
    // end, 1 = Red's) and who pushed it last as its holder, both from ObjectiveSpawner, and move their copy smoothly.
    public class WarCart : MonoBehaviour, IObjective, IObjectiveHolder, IObjectiveProgress, IVisionArea
    {
        // Match history shows "kind" ids back to front ("shrine_ember" = Ember Shrine), so this one reads War Cart.
        public const string ObjectiveId = "cart_war";

        public static WarCart Instance { get; private set; }

        public float radius = 5f;
        [Tooltip("Metres per second with 1, 2, 3+ heroes pushing.")]
        public float[] pushSpeeds = { 1.2f, 1.5f, 1.8f };
        public float rollBackAfter = 8f;
        public float rollBackSpeed = 0.6f;
        [Tooltip("What its shells take off a tower, or the core, as a share of full health.")]
        public float towerShare = 0.35f, coreShare = 0.15f;
        public int teamGold = 75;
        public float teamXp = 75f;
        [Tooltip("The team that pushed it last sees this far round it.")]
        public float revealRadius = 9f;

        [Header("Looks")]
        public Renderer ring;
        public Renderer flag;
        public Material neutralMaterial, blueMaterial, redMaterial;
        [Tooltip("Turns to face the end it's being pushed to.")]
        public Transform mortar;
        public Transform[] wheels = System.Array.Empty<Transform>();
        public float wheelRadius = 0.45f;

        public int Spot { get; set; } = -1;

        const float Middle = 0.5f;

        Team _pusher = Team.Neutral;
        float _along = Middle, _shown = Middle, _leftAloneAt;
        bool _delivered, _placed;
        int _clientSpot = -1;

        public Team Holder => Net.NetSession.IsRemoteClient
            ? ClientSpot(out int s) ? ObjectiveSpawner.Instance.HolderOf(s) : Team.Neutral
            : _pusher;

        // Where it is on the rails: 0 = Blue's end, 1 = Red's.
        public float Progress => _along;
        public Team ProgressTeam => _pusher;

        public Team VisionTeam => Holder;
        public Vector3 VisionCenter => transform.position;
        public float VisionRadius => revealRadius;

        void OnEnable()
        {
            Instance = this;
            FogOfWar.Areas.Add(this);
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            FogOfWar.Areas.Remove(this);
        }

        void Update()
        {
            Railway rails = Railway.Instance;
            if (rails == null) return;
            if (Net.NetSession.IsRemoteClient)
            {
                // Four updates a second: glide to the last one. The first (a player who just joined) is a jump.
                float target = ClientSpot(out int s) && ObjectiveSpawner.Instance.HasServerState ? ObjectiveSpawner.Instance.ProgressOf(s) : -1f;
                if (target >= 0f)
                    _along = _placed ? Mathf.Lerp(_along, target, 1f - Mathf.Exp(-6f * Time.deltaTime)) : target;
                _placed |= target >= 0f;
            }
            else if (!_delivered && (GameManager.Instance == null || !GameManager.Instance.IsOver)) Push(rails);
            Show(rails);
        }

        void Push(Railway rails)
        {
            int blue = 0, red = 0;
            foreach (Unit u in Unit.All)
            {
                if (u.kind != UnitKind.Hero || !u.IsAlive || u.team == Team.Neutral) continue;
                Vector3 d = u.transform.position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude > radius * radius) continue;
                if (u.team == Team.Blue) blue++;
                else red++;
            }
            if (blue + red > 0) _leftAloneAt = Time.time + rollBackAfter;
            float length = Mathf.Max(1f, rails.Length);
            if (blue > 0 != red > 0)
            {
                _pusher = blue > 0 ? Team.Blue : Team.Red;
                float step = pushSpeeds[Mathf.Min(Mathf.Max(blue, red), pushSpeeds.Length) - 1] * Time.deltaTime / length;
                _along = Mathf.Clamp01(_along + (_pusher == Team.Blue ? step : -step));
                if (_along >= 1f || _along <= 0f) Deliver(_pusher);
            }
            else if (blue + red == 0 && _pusher != Team.Neutral && Time.time >= _leftAloneAt)
            {
                _along = Mathf.MoveTowards(_along, Middle, rollBackSpeed * Time.deltaTime / length);
                if (Mathf.Approximately(_along, Middle)) _pusher = Team.Neutral;
            }
        }

        void Deliver(Team team)
        {
            _delivered = true;
            bool hit = false;
            Unit core = null;
            // TakeDamage can't reach a tower whose outer one stands, so each lane's foremost tower is the targetable one.
            // Picked first, hit after: an outer tower that falls to a shell must not open the inner one to the same salvo.
            var targets = new System.Collections.Generic.List<Unit>();
            foreach (Unit u in Unit.All)
            {
                if (u.team == team || u.team == Team.Neutral || !u.IsTargetable) continue;
                if (u.kind == UnitKind.Tower) targets.Add(u);
                else if (u.kind == UnitKind.Core) core = u;
            }
            foreach (Unit tower in targets)
            {
                Shell(tower, towerShare);
                hit = true;
            }
            if (!hit && core != null) Shell(core, coreShare);
            ObjectiveRewards.PayTeam(team, teamGold, teamXp);
            ObjectiveEvents.Raise(ObjectiveEventKind.Taken, Spot, team);
            Destroy(gameObject);
        }

        void Shell(Unit target, float share)
        {
            WorldLook.Show(WorldLookKind.AimLine, DamageType.None, null, null, transform.position + Vector3.up * 2f, target.AimPoint, 0f, 0.5f);
            SpellLook.Play(SpellLookKind.Explosion, DamageType.Fire, null, target.transform.position, Vector3.forward, 3.5f, 0f);
            target.TakeDamage(target.maxHealth * share, null);
        }

        // The spot by its id, not by distance: the cart may be far from where it started when a player rejoins.
        bool ClientSpot(out int spot)
        {
            ObjectiveSpawner spawner = ObjectiveSpawner.Instance;
            if (spawner != null && _clientSpot < 0)
                _clientSpot = System.Array.FindIndex(spawner.spots, s => s.id == ObjectiveId);
            spot = _clientSpot;
            return spawner != null && spot >= 0;
        }

        void Show(Railway rails)
        {
            transform.SetPositionAndRotation(rails.PointAt(_along, out Vector3 forward), Quaternion.LookRotation(forward));
            float rolled = (_along - _shown) * rails.Length;
            _shown = _along;
            foreach (Transform w in wheels)
                if (w != null) w.Rotate(rolled / wheelRadius * Mathf.Rad2Deg, 0f, 0f, Space.Self);

            Team holder = Holder;
            Material m = holder == Team.Blue ? blueMaterial : holder == Team.Red ? redMaterial : neutralMaterial;
            if (m != null && ring != null && ring.sharedMaterial != m) ring.sharedMaterial = m;
            if (m != null && flag != null && flag.sharedMaterial != m) flag.sharedMaterial = m;
            if (mortar != null)
                mortar.localRotation = Quaternion.RotateTowards(mortar.localRotation,
                    Quaternion.Euler(0f, holder == Team.Red ? 180f : 0f, 0f), 180f * Time.deltaTime);
        }
    }
}
