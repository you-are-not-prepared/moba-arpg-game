using System.Collections.Generic;
using Moba.Abilities;
using UnityEngine;

namespace Moba.Objectives
{
    // Frontier's outposts (game#107): timber forts that are captured like a Shrine (the Shrine on the same object does
    // that, its colours and its sight). While a team holds one it shoots that team's enemies within `range`, creeps and
    // summons first like a tower, and the team's heroes can travel to it from their base (Waygate). It can't be
    // destroyed and pays nothing. The server (or offline game) shoots; clients see the shots as lines.
    [RequireComponent(typeof(Shrine))]
    public class Outpost : MonoBehaviour
    {
        public float range = 6f;
        [Tooltip("About half a tower's shot.")]
        public float damage = 42f;
        public float shotsPerSecond = 0.9f;
        public Vector3 muzzle = new(0f, 4.4f, 0f);
        [Tooltip("Takes the holder's colour, like the ring.")]
        public Renderer flag;

        Shrine _shrine;
        Unit _target;
        float _nextShot;

        // Every outpost on the map.
        public static readonly List<Outpost> All = new();

        public Team Holder => _shrine.Holder;
        public Shrine Shrine => _shrine;

        void Awake() => _shrine = GetComponent<Shrine>();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Update()
        {
            if (flag != null && _shrine.ring != null && flag.sharedMaterial != _shrine.ring.sharedMaterial)
                flag.sharedMaterial = _shrine.ring.sharedMaterial;
            if (Net.NetSession.IsRemoteClient || Holder == Team.Neutral) return;
            if (GameManager.Instance != null && GameManager.Instance.IsOver) return;
            if (!CanShoot(_target)) _target = FindTarget();
            if (_target == null || Time.time < _nextShot) return;
            _nextShot = Time.time + 1f / shotsPerSecond;
            WorldLook.Show(WorldLookKind.AimLine, DamageType.None, null, null, transform.position + muzzle, _target.AimPoint, 0f, 0.15f);
            _target.TakeDamage(damage, null);
        }

        bool CanShoot(Unit u)
        {
            if (u == null || !u.IsTargetable || u.team == Holder || u.team == Team.Neutral || u.IsStructure) return false;
            return Distance(u) <= range && !Stealth.IsHiddenFrom(u, Holder) && !Vision.HiddenInBrush(u, Holder)
                   && Vision.HasLineOfSight(transform.position, u.transform.position);
        }

        Unit FindTarget()
        {
            Unit best = null;
            float bestDistance = float.MaxValue;
            bool bestSoft = false;
            foreach (Unit u in Unit.All)
            {
                if (!CanShoot(u)) continue;
                bool soft = u.kind != UnitKind.Hero;
                float d = Distance(u);
                if (best != null && (bestSoft && !soft || bestSoft == soft && d >= bestDistance)) continue;
                best = u;
                bestDistance = d;
                bestSoft = soft;
            }
            return best;
        }

        // To the unit's edge, flat.
        float Distance(Unit u)
        {
            Vector3 d = u.transform.position - transform.position;
            d.y = 0f;
            return d.magnitude - u.radius;
        }

        // The outpost at an ObjectiveSpawner spot, if it's up.
        public static Outpost AtSpot(int spot)
        {
            ObjectiveSpawner spawner = ObjectiveSpawner.Instance;
            if (spawner == null || spot < 0 || spot >= spawner.spots.Length) return null;
            foreach (Outpost o in All)
                if ((o.transform.position - spawner.spots[spot].position).sqrMagnitude < 1f) return o;
            return null;
        }
    }
}
