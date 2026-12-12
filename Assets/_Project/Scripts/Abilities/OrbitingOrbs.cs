using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // Storm Orbs: orbs circling a unit at chest height. Where the match is simulated (offline, the game server) each orb
    // hits the first enemy it touches and is gone; game-server clients get a look-only copy (NetworkMatch.BroadcastOrbs)
    // and are told when an orb is spent. A new cast replaces the caster's orbs.
    public class OrbitingOrbs : MonoBehaviour
    {
        static readonly Dictionary<Unit, OrbitingOrbs> s_ByCaster = new();

        Unit _caster;
        Transform[] _orbs;
        float _remaining;
        float _radius;
        float _degreesPerSecond;
        float _angle;
        float _size;
        float _damage;
        SpellModifiers _mods;
        StaticCharge _charge;
        bool _lookOnly;

        public static void Start(Unit caster, int count, float seconds, float radius, float turnsPerSecond, float size,
            float damage, in SpellModifiers mods, StaticCharge charge)
        {
            OrbitingOrbs o = Spawn(caster, count, seconds, radius, turnsPerSecond, size, mods.damageType, lookOnly: false);
            if (o == null) return;
            o._damage = damage;
            o._mods = mods;
            o._charge = charge;
            Net.NetworkMatch.Instance?.BroadcastOrbs(caster, count, seconds, radius, turnsPerSecond, size, mods.damageType);
        }

        // Game-server clients: the look of the server's orbs.
        public static void StartFromServer(Unit caster, int count, float seconds, float radius, float turnsPerSecond,
            float size, DamageType type) =>
            Spawn(caster, count, seconds, radius, turnsPerSecond, size, type, lookOnly: true);

        // Game-server clients: the server spent this orb.
        public static void SpendFromServer(Unit caster, int index)
        {
            if (caster != null && s_ByCaster.TryGetValue(caster, out OrbitingOrbs o) && o != null) o.Spend(index);
        }

        public static int OrbsLeft(Unit caster)
        {
            if (caster == null || !s_ByCaster.TryGetValue(caster, out OrbitingOrbs o) || o == null) return 0;
            int n = 0;
            foreach (Transform t in o._orbs) if (t != null) n++;
            return n;
        }

        static OrbitingOrbs Spawn(Unit caster, int count, float seconds, float radius, float turnsPerSecond, float size,
            DamageType type, bool lookOnly)
        {
            if (caster == null || !caster.IsAlive || count <= 0 || seconds <= 0f) return null;
            if (s_ByCaster.TryGetValue(caster, out OrbitingOrbs old) && old != null) Destroy(old.gameObject);

            var go = new GameObject("StormOrbs");
            var o = go.AddComponent<OrbitingOrbs>();
            o._caster = caster;
            o._remaining = seconds;
            o._radius = radius;
            o._degreesPerSecond = turnsPerSecond * 360f;
            o._size = size;
            o._lookOnly = lookOnly;
            o._orbs = new Transform[count];
            Color[] colors = SpellLook.ColorsOf(caster);
            for (int i = 0; i < count; i++)
            {
                var orb = new GameObject($"Orb{i}").transform;
                orb.SetParent(go.transform, false);
                SpellLook.BuildProjectile(orb, type != DamageType.None ? type : DamageType.Lightning, colors, size);
                o._orbs[i] = orb;
            }
            s_ByCaster[caster] = o;
            o.Place();
            return o;
        }

        void Update()
        {
            _remaining -= Time.deltaTime;
            if (_caster == null || !_caster.IsAlive || _remaining <= 0f || OrbsLeftHere() == 0)
            {
                Destroy(gameObject);
                return;
            }
            _angle += _degreesPerSecond * Time.deltaTime;
            Place();
            if (!_lookOnly) HitEnemies();
        }

        void OnDestroy()
        {
            if (_caster != null && s_ByCaster.TryGetValue(_caster, out OrbitingOrbs o) && o == this) s_ByCaster.Remove(_caster);
        }

        int OrbsLeftHere()
        {
            int n = 0;
            foreach (Transform t in _orbs) if (t != null) n++;
            return n;
        }

        Vector3 OrbPosition(int i)
        {
            float a = (_angle + i * 360f / _orbs.Length) * Mathf.Deg2Rad;
            return _caster.transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * _radius
                   + Vector3.up * (_caster.barHeight * 0.45f);
        }

        void Place()
        {
            bool shown = _caster.IsVisibleToPlayer;
            for (int i = 0; i < _orbs.Length; i++)
            {
                if (_orbs[i] == null) continue;
                Vector3 p = OrbPosition(i);
                Vector3 tangent = Vector3.Cross(Vector3.up, p - _caster.transform.position);
                _orbs[i].SetPositionAndRotation(p, tangent.sqrMagnitude > 0.001f ? Quaternion.LookRotation(-tangent) : Quaternion.identity);
                if (_orbs[i].gameObject.activeSelf != shown) _orbs[i].gameObject.SetActive(shown);
            }
        }

        void HitEnemies()
        {
            for (int i = 0; i < _orbs.Length; i++)
            {
                if (_orbs[i] == null) continue;
                Vector3 p = OrbPosition(i);
                Unit hit = null;
                foreach (Unit u in Unit.All)
                {
                    if (!u.IsTargetable || !u.IsEnemyOf(_caster) || Stealth.IsHiddenFrom(u, _caster.team)) continue;
                    if (u.kind == UnitKind.Tower || u.kind == UnitKind.Core) continue;
                    Vector3 d = u.transform.position - p;
                    d.y = 0f;
                    if (d.magnitude <= u.radius + _size * 0.6f)
                    {
                        hit = u;
                        break;
                    }
                }
                if (hit == null) continue;
                Unit caster = _caster;
                SpellHit.Deal(caster, hit, _damage, _mods, p);
                SpellLook.Play(SpellLookKind.Explosion, _mods.damageType, caster, hit.AimPoint, Vector3.zero, 0.9f, 0f);
                if (_charge != null)
                {
                    Chain(hit);
                    _charge = null;
                }
                Spend(i);
                Net.NetworkMatch.Instance?.BroadcastOrbSpent(caster, i);
            }
        }

        // A charged cast (Static Charge): the first orb hit jumps to more enemies.
        void Chain(Unit from)
        {
            var struck = new HashSet<Unit> { from };
            Unit previous = from;
            for (int jump = 0; jump < _charge.jumps; jump++)
            {
                Unit next = null;
                float best = _charge.range;
                foreach (Unit u in Unit.All)
                {
                    if (u.team == _caster.team || u.team == Team.Neutral || !u.IsTargetable || struck.Contains(u)) continue;
                    float d = previous.EdgeDistanceTo(u);
                    if (d <= best)
                    {
                        best = d;
                        next = u;
                    }
                }
                if (next == null) return;
                struck.Add(next);
                float damage = _damage * _charge.fraction;
                if (_charge.boltMaterial != null) LightningBolt.Spawn(previous.AimPoint, next.AimPoint, _charge.boltMaterial, _caster.team);
                next.TakeDamage(damage, _caster, _mods.damageType);
                SpellEvents.RaiseHit(_caster, next, damage, _mods.damageType);
                previous = next;
            }
        }

        void Spend(int index)
        {
            if (index < 0 || index >= _orbs.Length || _orbs[index] == null) return;
            Destroy(_orbs[index].gameObject);
            _orbs[index] = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_ByCaster.Clear();
    }
}
