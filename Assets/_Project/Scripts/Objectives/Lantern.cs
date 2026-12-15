using System.Collections.Generic;
using UnityEngine;

namespace Moba.Objectives
{
    // A lantern on Gloamwood's lanes (game#107). At night it lights a circle of `radius` metres: whoever stands in it is
    // seen from as far as by day (DayNight.SightToward). `hits` attacks by heroes put it out for `darkSeconds`; then it
    // lights itself again. Spells, creeps and towers do nothing to it, and nothing attacks it unless a player orders it.
    //
    // Its health is its state, so clients (and players who rejoin) get it like any unit's: one point per attack it still
    // takes, plus one that never goes; only that one left means it's out. IVisualOnly: it stays on for clients.
    [RequireComponent(typeof(Unit))]
    public class Lantern : MonoBehaviour, IDamageAbsorber, IVisualOnly
    {
        public static readonly List<Lantern> All = new();
        // Goes up whenever a lantern goes out or lights again (the fog rebuilds its picture of the light).
        public static int Version { get; private set; }

        public float radius = 6f;
        public int hits = 3;
        public float darkSeconds = 60f;

        [Header("Looks")]
        public Light lamp;
        public float lampIntensity = 3f;
        public Renderer flame;
        public Material litMaterial, darkMaterial;

        Unit _unit;
        bool _lit = true;
        float _relightAt, _glow;

        public bool IsLit => _lit;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _unit.AddAbsorber(this);
            Attacker.AnyLanded += OnLanded;
        }

        void OnDestroy() => Attacker.AnyLanded -= OnLanded;

        void OnEnable()
        {
            All.Add(this);
            Version++;
        }

        void OnDisable()
        {
            All.Remove(this);
            Version++;
        }

        // Whether a lit lantern shines on a point (nothing shines by day).
        public static bool Lights(Vector3 at)
        {
            if (All.Count == 0 || !DayNight.IsNight) return false;
            foreach (Lantern l in All)
            {
                if (!l._lit) continue;
                Vector3 d = at - l.transform.position;
                d.y = 0f;
                if (d.sqrMagnitude <= l.radius * l.radius) return true;
            }
            return false;
        }

        // Damage does nothing: attacks count instead (OnLanded).
        public float Absorb(float amount, Unit source) => 0f;

        void OnLanded(Unit attacker, Unit target)
        {
            if (target != _unit || Net.NetSession.IsRemoteClient || !_lit) return;
            if (attacker == null || attacker.kind != UnitKind.Hero) return;
            _unit.SetHealthFromServer(Mathf.Max(1f, _unit.Health - 1f), hits + 1);
            if (_unit.Health > 1.5f) return;
            _relightAt = Time.time + darkSeconds;
            if (attacker.TryGetComponent(out HeroController hero) && hero.AttackTarget == _unit) hero.Stop();
        }

        void Update()
        {
            if (!Net.NetSession.IsRemoteClient && _relightAt > 0f && Time.time >= _relightAt)
            {
                _relightAt = 0f;
                _unit.SetHealthFromServer(hits + 1, hits + 1);
            }
            bool lit = _unit.Health > 1.5f;
            if (lit == _lit) return;
            _lit = lit;
            Version++;
            SetGlow(_glow);
        }

        // Called as the light changes: lanterns shine as it gets dark.
        public void SetGlow(float dark)
        {
            _glow = dark;
            float power = _lit ? dark : 0f;
            if (lamp != null)
            {
                lamp.enabled = power > 0.01f;
                lamp.intensity = lampIntensity * power;
            }
            if (flame != null) flame.sharedMaterial = power > 0.2f ? litMaterial : darkMaterial;
        }
    }
}
