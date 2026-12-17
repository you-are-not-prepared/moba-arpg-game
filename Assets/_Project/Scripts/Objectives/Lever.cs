using System.Collections.Generic;
using UnityEngine;

namespace Moba.Objectives
{
    // A lever of Clockwork's Gates, by the middle of the lane. A hero pulls it by standing still within `radius`
    // for `pullSeconds`, not attacking, with no enemy hero there (so a fight next to it doesn't pull it by accident);
    // stepping away lets it fall back. Pulled all the way it swaps the gates and both levers are locked until the gates can
    // turn again. Whoever stood there then has to step off before they can pull it again, or a hero left at it (a player
    // who went away) would swap the gates every time they unlock. Decided on the server; clients get the pull as the
    // objective's progress and the gates' state as its variant.
    public class Lever : MonoBehaviour, IObjective, IObjectiveProgress, IObjectiveVariant
    {
        public const string ObjectiveId = "lever";

        // Both levers (bots look for them).
        public static readonly List<Lever> All = new();

        public float radius = 2f;
        public float pullSeconds = 2.5f;

        [Header("Looks")]
        public Transform handle;
        public Renderer knob;
        public Renderer ring;
        public Material readyMaterial, lockedMaterial;
        public Transform bar;
        [Tooltip("The handle's tilt, one way or the other with the gates.")]
        public float tilt = 35f;

        public int Spot { get; set; } = -1;

        float _pull;
        int _clientSpot = -1;
        // Heroes who were at the lever when it went over and haven't left its ring since.
        readonly List<Unit> _spent = new();

        public float Progress => _pull;
        public byte Variant => Gates.Instance != null ? Gates.Instance.State : (byte)0;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Update()
        {
            Gates gates = Gates.Instance;
            if (gates == null) return;
            if (Net.NetSession.IsRemoteClient)
            {
                ObjectiveSpawner spawner = ObjectiveSpawner.Instance;
                if (spawner != null && _clientSpot < 0) _clientSpot = spawner.SpotNear(transform.position);
                if (spawner != null && _clientSpot >= 0) _pull = Mathf.Max(0f, spawner.ProgressOf(_clientSpot));
            }
            else if (GameManager.Instance == null || !GameManager.Instance.IsOver) Pull(gates);
            Show(gates);
        }

        void Pull(Gates gates)
        {
            for (int i = _spent.Count - 1; i >= 0; i--)
                if (_spent[i] == null || !_spent[i].IsAlive || !InRing(_spent[i])) _spent.RemoveAt(i);
            if (gates.Locked)
            {
                _pull = 0f;
                return;
            }
            bool blue = false, red = false, pulling = false;
            if (GameManager.Instance == null) return;
            foreach (HeroController hero in GameManager.Instance.heroes)
            {
                Unit u = hero != null ? hero.Unit : null;
                if (u == null || !u.IsAlive || u.team == Team.Neutral || !InRing(u)) continue;
                if (u.team == Team.Blue) blue = true;
                else red = true;
                pulling |= hero.IsIdle && !_spent.Contains(u);
            }
            if (blue && red) return;
            float step = Time.deltaTime / Mathf.Max(0.1f, pullSeconds);
            _pull = pulling ? _pull + step : Mathf.Max(0f, _pull - 2f * step);
            if (_pull < 1f) return;
            _pull = 0f;
            gates.Pull();
            foreach (HeroController hero in GameManager.Instance.heroes)
                if (hero != null && hero.Unit.IsAlive && InRing(hero.Unit) && !_spent.Contains(hero.Unit)) _spent.Add(hero.Unit);
        }

        bool InRing(Unit u)
        {
            Vector3 d = u.transform.position - transform.position;
            d.y = 0f;
            return d.sqrMagnitude <= radius * radius;
        }

        void Show(Gates gates)
        {
            bool locked = gates.Locked;
            Material m = locked ? lockedMaterial : readyMaterial;
            if (knob != null && knob.sharedMaterial != m) knob.sharedMaterial = m;
            if (ring != null && ring.sharedMaterial != m) ring.sharedMaterial = m;
            if (handle != null)
            {
                // Over to the other side as it's pulled, and there once the gates are turning.
                bool over = gates.HallOpen != gates.Turning;
                float side = over ? 1f : -1f, at = side * Mathf.Lerp(1f, -1f, _pull);
                handle.localRotation = Quaternion.RotateTowards(handle.localRotation, Quaternion.Euler(0f, 0f, at * tilt), 240f * Time.deltaTime);
            }
            if (bar == null) return;
            bar.gameObject.SetActive(_pull > 0f);
            Vector3 s = bar.localScale;
            bar.localScale = new Vector3(Mathf.Max(0.001f, _pull * 2f), s.y, s.z);
        }
    }
}
