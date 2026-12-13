using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Moba.Abilities
{
    // A wall of ice (Mirela): blocks walking for both teams for a while (a carving NavMeshObstacle); attacks, spells,
    // sight, dashes and leaps pass over it. Units standing where it rises are moved to the nearer side. It can slide
    // (Glacier), pushing what's in front of it. Runs where the game runs (offline, or on the game server); clients get
    // the look (WorldLook Wall / SlidingWall).
    public class IceWall : MonoBehaviour
    {
        public const float Thickness = 0.8f;

        static readonly List<IceWall> s_All = new();
        public static IReadOnlyList<IceWall> All => s_All;
        static readonly List<Unit> s_Units = new();

        public Unit Owner { get; private set; }
        Vector3 _a, _b;
        Vector3 _slide;          // metres per second, perpendicular to the wall
        float _slideLeft;        // seconds of sliding left
        float _remaining;
        int _look;
        NavMeshObstacle _obstacle;
        // Glacier: each enemy it pushes takes this once.
        float _pushDamage;
        SpellModifiers _mods;
        HashSet<Unit> _struck;

        public Vector3 A => _a;
        public Vector3 B => _b;

        // Raises a wall from a to b for `seconds`. Units in the way are moved to the nearer side; enemies of `owner` in
        // the way take `damage` (once). With `slideDistance` > 0 it slides that far over `seconds` toward its right-hand
        // side (seen from a looking at b) and is gone after, pushing what's in front and damaging enemies once each.
        public static IceWall Raise(Unit owner, Vector3 a, Vector3 b, float seconds, float damage, in SpellModifiers m,
            float slideDistance = 0f)
        {
            a.y = b.y = owner != null ? owner.transform.position.y : a.y;
            var go = new GameObject("IceWall");
            IceWall wall = go.AddComponent<IceWall>();
            wall.Owner = owner;
            wall._a = a;
            wall._b = b;
            wall._remaining = seconds;
            wall._mods = m;
            Vector3 along = b - a;
            along.y = 0f;
            go.transform.SetPositionAndRotation((a + b) * 0.5f, along.sqrMagnitude > 0.001f ? Quaternion.LookRotation(along) : Quaternion.identity);

            wall._obstacle = go.AddComponent<NavMeshObstacle>();
            wall._obstacle.shape = NavMeshObstacleShape.Box;
            wall._obstacle.size = new Vector3(Thickness, 2f, along.magnitude);
            wall._obstacle.center = new Vector3(0f, 1f, 0f);
            wall._obstacle.carving = true;
            wall._obstacle.carveOnlyStationary = slideDistance <= 0f;
            wall._obstacle.carvingMoveThreshold = 0.2f;

            if (slideDistance > 0f)
            {
                wall._slide = go.transform.right * (slideDistance / Mathf.Max(0.1f, seconds));
                wall._slideLeft = seconds;
                wall._pushDamage = damage;
                wall._struck = new HashSet<Unit>();
                wall._look = WorldLook.Show(WorldLookKind.SlidingWall, m.damageType, owner, null, a, b, slideDistance, seconds);
            }
            else wall._look = WorldLook.Show(WorldLookKind.Wall, m.damageType, owner, null, a, b, Thickness, seconds);

            wall.ClearFootprint(damage);
            return wall;
        }

        void OnEnable() => s_All.Add(this);
        void OnDisable() => s_All.Remove(this);

        void OnDestroy() => WorldLook.End(_look);

        void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            if (_slideLeft > 0f)
            {
                _slideLeft -= Time.deltaTime;
                Vector3 step = _slide * Time.deltaTime;
                _a += step;
                _b += step;
                transform.position += step;
                PushAhead();
            }
        }

        // How far `point` is from the wall's centre line (ground distance).
        public float DistanceTo(Vector3 point)
        {
            Vector3 p = point - _a, ab = _b - _a;
            p.y = ab.y = 0f;
            float t = ab.sqrMagnitude > 0.001f ? Mathf.Clamp01(Vector3.Dot(p, ab) / ab.sqrMagnitude) : 0f;
            return (p - ab * t).magnitude;
        }

        // Whether `owner`'s ice (any wall of theirs) is within `range` of `unit`'s edge.
        public static bool Near(Unit owner, Unit unit, float range)
        {
            foreach (IceWall w in s_All)
                if (w.Owner == owner && w.DistanceTo(unit.transform.position) - unit.radius - Thickness * 0.5f <= range) return true;
            return false;
        }

        // Every unit standing on the wall goes to the nearer side; enemies take `damage`.
        void ClearFootprint(float damage)
        {
            Vector3 normal = transform.right;
            s_Units.Clear();
            s_Units.AddRange(Unit.All);
            foreach (Unit u in s_Units)
            {
                if (u == null || !u.IsAlive || u.IsStructure) continue;
                Vector3 p = u.transform.position;
                if (DistanceTo(p) > Thickness * 0.5f + u.radius) continue;
                if (!Within(p)) continue;
                float side = Vector3.Dot(p - transform.position, normal) >= 0f ? 1f : -1f;
                Vector3 to = p + normal * side * (Thickness * 0.5f + u.radius + 0.3f - Mathf.Abs(Vector3.Dot(p - transform.position, normal)));
                Move(u, to);
                // A sliding wall's enemies are hit once: here or while it pushes them.
                if (damage > 0f && Owner != null && u.IsEnemyOf(Owner) && (_struck == null || _struck.Add(u)))
                    SpellHit.Deal(Owner, u, damage, _mods, transform.position);
            }
        }

        // Glacier: whatever is in front of the sliding wall goes along with it.
        void PushAhead()
        {
            Vector3 normal = _slide.normalized;
            s_Units.Clear();
            s_Units.AddRange(Unit.All);
            foreach (Unit u in s_Units)
            {
                if (u == null || !u.IsAlive || u.IsStructure) continue;
                Vector3 p = u.transform.position;
                if (!Within(p)) continue;
                float ahead = Vector3.Dot(p - transform.position, normal);
                float reach = Thickness * 0.5f + u.radius;
                if (ahead < -reach || ahead > reach) continue;
                Move(u, p + normal * (reach - ahead + 0.1f));
                if (_pushDamage > 0f && Owner != null && u.IsEnemyOf(Owner) && _struck.Add(u))
                    SpellHit.Deal(Owner, u, _pushDamage, _mods, transform.position);
            }
        }

        // Within the wall's length (not past either end).
        bool Within(Vector3 p)
        {
            Vector3 ab = _b - _a, ap = p - _a;
            ab.y = ap.y = 0f;
            float t = Vector3.Dot(ap, ab) / Mathf.Max(0.001f, ab.sqrMagnitude);
            return t >= 0f && t <= 1f;
        }

        // Terrain moves everyone, Unstoppable or not (it isn't crowd control): straight onto walkable ground.
        static void Move(Unit u, Vector3 to)
        {
            if (Leap.IsLeaping(u)) return;
            DashSpell.SnapTo(u, to);
        }
    }
}
