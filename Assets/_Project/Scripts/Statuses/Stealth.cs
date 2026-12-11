using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Invisible to the enemy team (Vanish): they can't see, click, attack or single-target the unit, and creeps, towers
    // and bots ignore it; areas and skillshots still hit. Enemy towers within TowerReveal metres reveal it. Enemies
    // within ShimmerRange see a faint shimmer where it stands. Attacking or casting ends it, and the first hit after
    // that (within AmbushWindow) deals more damage and slows.
    // Game-server clients get the stealthed flag from the server and work out what their own team sees from it.
    [DisallowMultipleComponent]
    public class Stealth : MonoBehaviour, IOutgoingDamageModifier
    {
        public const float TowerReveal = 7f;
        public const float ShimmerRange = 4f;
        public const float AmbushWindow = 1.5f;
        public const string SpeedKey = "stealth";

        Unit _unit;
        float _remaining;
        float _ambushUntil;
        float _ambushBonus, _ambushSlow, _ambushSlowSeconds;
        int _startFrame;
        bool _fromServer;
        StatusRing _allyRing;
        Transform _shimmer;
        Renderer _shimmerRenderer;

        public static void Apply(Unit unit, float duration, float ambushBonus, float ambushSlow, float ambushSlowSeconds)
        {
            if (unit == null || !unit.IsAlive || duration <= 0f) return;
            Stealth s = Get(unit);
            s._fromServer = false;
            s._remaining = duration;
            s._ambushBonus = ambushBonus;
            s._ambushSlow = ambushSlow;
            s._ambushSlowSeconds = ambushSlowSeconds;
            s._ambushUntil = 0f;
            s._startFrame = Time.frameCount;
            s.enabled = true;
        }

        public static bool IsStealthed(Unit unit) =>
            unit != null && unit.TryGetComponent(out Stealth s) && s.enabled && s._remaining > 0f;

        // Whether `team` can't see or target `unit`: it's stealthed, an enemy of `team`, and no tower of `team` is
        // close enough to reveal it.
        public static bool IsHiddenFrom(Unit unit, Team team)
        {
            if (unit == null || unit.team == team || !IsStealthed(unit)) return false;
            foreach (Unit u in Unit.All)
            {
                if (u.kind != UnitKind.Tower || u.team != team || !u.IsAlive) continue;
                if (u.EdgeDistanceTo(unit) <= TowerReveal) return false;
            }
            return true;
        }

        // Ends stealth now (an attack or a cast); the ambush window starts.
        public static void Break(Unit unit)
        {
            if (unit != null && unit.TryGetComponent(out Stealth s) && s.enabled && !s._fromServer) s.End(ambush: true);
        }

        // Game-server clients: stealthed for as long as the server says.
        public static void SetFromServer(Unit unit, bool stealthed)
        {
            if (!stealthed && !unit.TryGetComponent(out Stealth _)) return;
            Stealth s = Get(unit);
            s._fromServer = true;
            s._remaining = stealthed ? float.PositiveInfinity : 0f;
            s.enabled = stealthed;
        }

        static Stealth Get(Unit unit) => unit.TryGetComponent(out Stealth s) ? s : unit.gameObject.AddComponent<Stealth>();

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _unit.AddDamageModifier(this);
            if (TryGetComponent(out Attacker attacker)) attacker.Hit += _ => OnAction();
            if (TryGetComponent(out AbilityCaster caster)) caster.Casted += _ => OnAction();
            _allyRing = new StatusRing(_unit, "Stealthed", new Color(0.55f, 0.5f, 0.85f, 1f), 0.6f, pulse: 0.1f);
            enabled = false;
        }

        void OnDestroy()
        {
            if (_unit != null) _unit.RemoveDamageModifier(this);
            if (_shimmer != null) Destroy(_shimmer.gameObject);
        }

        void OnEnable() => _allyRing?.Show(true);

        void OnDisable()
        {
            _allyRing?.Show(false);
            if (_shimmer != null) _shimmer.gameObject.SetActive(false);
        }

        void OnAction()
        {
            // The cast that started it doesn't end it.
            if (enabled && !_fromServer && Time.frameCount != _startFrame) End(ambush: true);
        }

        void End(bool ambush)
        {
            _remaining = 0f;
            enabled = false;
            if (ambush) _ambushUntil = Time.time + AmbushWindow;
            TimedBuff.Remove(_unit, SpeedKey);
        }

        void Update()
        {
            if (!_fromServer)
            {
                _remaining -= Time.deltaTime;
                if (_remaining <= 0f || !_unit.IsAlive)
                {
                    End(ambush: false);
                    return;
                }
            }
            UpdateVisuals();
        }

        // The stealthed unit's own team sees a ring under it; the other team sees a shimmer when close.
        void UpdateVisuals()
        {
            Team viewer = GameManager.Instance != null ? GameManager.Instance.playerTeam : Team.Blue;
            _allyRing.Show(viewer == _unit.team);
            _allyRing.Tick();

            bool shimmer = viewer != _unit.team && IsHiddenFrom(_unit, viewer) && FogOfWar.IsPointVisible(transform.position)
                           && NearViewer(viewer);
            if (shimmer && _shimmer == null)
            {
                // Not parented to the unit: fog of war hides the unit's own renderers.
                var go = new GameObject("StealthShimmer");
                _shimmer = SpellLook.Part(go.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0f),
                    new Vector3(_unit.radius * 2f + 0.5f, 0.01f, _unit.radius * 2f + 0.5f),
                    SpellLook.Ring(new Color(0.8f, 0.85f, 1f, 0.35f))).parent;
                SpellLook.Part(_shimmer, PrimitiveType.Sphere, new Vector3(0f, _unit.barHeight * 0.45f, 0f),
                    new Vector3(_unit.radius * 2f, _unit.barHeight * 0.7f, _unit.radius * 2f),
                    SpellLook.Bubble(new Color(0.75f, 0.8f, 1f, 0.12f)));
                _shimmerRenderer = _shimmer.GetComponentInChildren<Renderer>();
            }
            if (_shimmer == null) return;
            _shimmer.gameObject.SetActive(shimmer);
            if (shimmer) _shimmer.position = transform.position;
        }

        bool NearViewer(Team viewer)
        {
            foreach (Unit u in Unit.All)
                if (u.team == viewer && u.kind == UnitKind.Hero && u.IsAlive && u.EdgeDistanceTo(_unit) <= ShimmerRange) return true;
            return false;
        }

        // The ambush: the first hit within the window after stealth ends deals more and slows.
        public float ModifyOutgoingDamage(Unit target, float amount)
        {
            if (_ambushUntil <= 0f || Time.time > _ambushUntil || target == null || !target.IsEnemyOf(_unit)) return amount;
            _ambushUntil = 0f;
            if (_ambushSlow > 0f) Slow.Apply(target, _ambushSlow, _ambushSlowSeconds);
            return amount * (1f + _ambushBonus);
        }
    }
}
