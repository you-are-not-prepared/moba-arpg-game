using System.Collections.Generic;
using UnityEngine;

namespace Moba.Objectives
{
    // Gloamwood's day and night (game#107; proposal in moba-arpg-ideas maps-and-layouts/three-more-maps). A day of
    // `daySeconds`, then a night of `nightSeconds`, starting with day. At night units see only `nightSight` as far,
    // except towers, cores and Sentry wards, and except toward what stands in a lantern's light (Lantern), which is seen
    // from full distance. Camp monsters pay and hit harder at night.
    //
    // Everything follows match time, which game-server clients get from the server, so they show the same night with no
    // messages of their own; only the camps' numbers are the server's (or offline game's) work.
    public class DayNight : MonoBehaviour
    {
        public static DayNight Instance { get; private set; }

        [Header("Timing (seconds of match time)")]
        public float daySeconds = 150f;
        public float nightSeconds = 90f;
        [Tooltip("The light fades over the last seconds of the day and of the night; a banner announces it.")]
        public float fadeSeconds = 10f;

        [Header("Night")]
        [Range(0.1f, 1f)] public float nightSight = 0.6f;
        public float campReward = 1.5f, campDamage = 1.25f;

        [System.Serializable]
        public struct Look
        {
            public Color sun, sky, equator, ground;
            public float sunIntensity;
        }

        [Header("Looks")]
        public Light sun;
        public Look day, night;
        [Tooltip("Will-o'-the-wisps drifting in the trees at night.")]
        public Transform[] wisps = System.Array.Empty<Transform>();

        struct Camp
        {
            public int Gold;
            public float Xp, Damage;
        }

        readonly Dictionary<Unit, Camp> _camps = new();
        readonly List<Unit> _gone = new();
        Vector3[] _wispHomes;
        float _nextCamps, _shown = -1f;

        void Awake()
        {
            Instance = this;
            _wispHomes = new Vector3[wisps.Length];
            for (int i = 0; i < wisps.Length; i++)
                if (wisps[i] != null) _wispHomes[i] = wisps[i].position;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        float Now => GameManager.Instance != null ? GameManager.Instance.MatchTime : Time.timeSinceLevelLoad;

        // Whether it's night at match time `t`, and the seconds until that changes.
        public bool NightAt(float t, out float secondsLeft)
        {
            float s = Mathf.Repeat(Mathf.Max(0f, t), daySeconds + nightSeconds);
            bool isNight = s >= daySeconds;
            secondsLeft = isNight ? daySeconds + nightSeconds - s : daySeconds - s;
            return isNight;
        }

        public bool Current(out float secondsLeft) => NightAt(Now, out secondsLeft);

        public static bool IsNight => Instance != null && Instance.Current(out _);

        // How dark it looks, 0 (day) to 1 (night).
        public float Darkness()
        {
            bool isNight = Current(out float left);
            float fade = Mathf.Clamp01(1f - left / Mathf.Max(0.1f, fadeSeconds));
            return isNight ? 1f - fade : fade;
        }

        // How far a unit sees right now. Towers, cores and Sentry wards see as far at night as by day.
        public static float SightOf(Unit unit)
        {
            if (unit.sightRadius <= 0f || unit.IsStructure || !IsNight || unit.GetComponent<SentryWard>() != null) return unit.sightRadius;
            return unit.sightRadius * Instance.nightSight;
        }

        // Whether `viewer` sees as far as `distance` toward something standing at `at`.
        public static bool InSight(Unit viewer, float distance, Vector3 at)
        {
            if (distance > viewer.sightRadius) return false;
            return Instance == null || distance <= SightToward(viewer, at);
        }

        // How far `viewer` sees something standing at `at`: lantern light shows it from full distance.
        public static float SightToward(Unit viewer, Vector3 at)
        {
            float sight = SightOf(viewer);
            return sight < viewer.sightRadius && Lantern.Lights(at) ? viewer.sightRadius : sight;
        }

        void Update()
        {
            ShowLight(Darkness());
            if (Net.NetSession.IsRemoteClient || Time.time < _nextCamps) return;
            _nextCamps = Time.time + 0.5f;
            UpdateCamps(IsNight);
        }

        // Camp monsters by night: more gold and XP, harder hits. Their own numbers come back at dawn.
        void UpdateCamps(bool isNight)
        {
            foreach (Unit u in Unit.All)
            {
                if (u.kind != UnitKind.Monster || u.GetComponent<CampMonster>() == null || !u.TryGetComponent(out Attacker attacker)) continue;
                if (!_camps.TryGetValue(u, out Camp own))
                    _camps[u] = own = new Camp { Gold = u.goldBounty, Xp = u.xpBounty, Damage = attacker.damage };
                u.goldBounty = isNight ? Mathf.RoundToInt(own.Gold * campReward) : own.Gold;
                u.xpBounty = isNight ? own.Xp * campReward : own.Xp;
                attacker.damage = isNight ? own.Damage * campDamage : own.Damage;
            }
            _gone.Clear();
            foreach (Unit u in _camps.Keys)
                if (u == null) _gone.Add(u);
            foreach (Unit u in _gone) _camps.Remove(u);
        }

        void ShowLight(float dark)
        {
            if (Application.isBatchMode) return;
            if (!Mathf.Approximately(dark, _shown))
            {
                _shown = dark;
                if (sun != null)
                {
                    sun.color = Color.Lerp(day.sun, night.sun, dark);
                    sun.intensity = Mathf.Lerp(day.sunIntensity, night.sunIntensity, dark);
                }
                RenderSettings.ambientSkyColor = Color.Lerp(day.sky, night.sky, dark);
                RenderSettings.ambientEquatorColor = Color.Lerp(day.equator, night.equator, dark);
                RenderSettings.ambientGroundColor = Color.Lerp(day.ground, night.ground, dark);
                foreach (Lantern lantern in Lantern.All) lantern.SetGlow(dark);
                foreach (Transform w in wisps)
                    if (w != null) w.gameObject.SetActive(dark > 0.5f);
            }
            if (dark <= 0.5f) return;
            for (int i = 0; i < wisps.Length; i++)
            {
                if (wisps[i] == null) continue;
                float t = Time.time * 0.35f + i * 1.7f;
                wisps[i].position = _wispHomes[i] + new Vector3(Mathf.Sin(t) * 2f, Mathf.Sin(t * 2.3f) * 0.4f, Mathf.Cos(t * 0.8f) * 2f);
            }
        }
    }
}
