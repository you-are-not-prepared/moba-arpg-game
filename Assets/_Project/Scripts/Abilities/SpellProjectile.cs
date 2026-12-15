using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // A straight-flying spell projectile. On the first enemy it touches it explodes (area damage + burn + stun),
    // then, if it has forks left, splits into two projectiles leaving the target at ±ForkAngle.
    // A piercing projectile keeps flying, hitting each enemy along its path once (forks only on the first hit).
    // On a game server every projectile is also shown on the clients (LaunchVisual), which only fly it until the
    // server says it has ended.
    public class SpellProjectile : MonoBehaviour
    {
        public struct Payload
        {
            public Unit Caster;
            // Called with the unit a projectile of this cast hits directly (forks and extra projectiles too).
            public System.Action<Unit> OnDirectHit;
            public Team Team;
            public float Damage;
            public DamageType DamageType;
            public float ExplosionRadius;
            public float BurnDps;
            public float BurnDuration;
            public int ForksRemaining;
            public float ForkAngle;
            public bool Pierce;
            public float StunDuration;
            // Added to the stun on a target marked by the caster's team before this hit (Hunter's Mark).
            public float MarkedStunBonus;
            public float Slow;
            public float SlowSeconds;
            // The first hit shortens the caster's other basic cooldowns by this many seconds.
            public float CooldownRefund;
            public float Speed;
            public float MaxDistance;
            public float Size;
            public float Height;
            public Material ProjectileMaterial;
            public Material ExplosionMaterial;
            // Adaptive spells: drawn in this type's shape and the caster's colours (SpellLook) instead of the materials.
            public DamageType Look;
            // Chain (a charged spell, see StaticCharge): the first hit jumps to this many more enemies within ChainRange
            // for ChainFraction of the damage each.
            public int ChainJumps;
            public float ChainFraction;
            public float ChainRange;
            public Material BoltMaterial;
            // Shop spells (see ProjectileSpell).
            public float DistanceBonus;
            public float Root;
            public float AfflictTotal;
            public float AfflictSeconds;
            public bool AfflictSpreads;
            public string AfflictKey;
            public bool PullToCaster;
            public float AllyHeal;
            public bool TypeEffects;
            // The cast's modifiers (mods' hit bonuses and riders, through SpellHit; Sanctuary on healed allies).
            public SpellModifiers Mods;
            // Seeker: steers toward this unit every frame and hits only it; lost when the caster's team can't see it
            // or it gets further than HomingLoseRange from the projectile.
            public Unit Homing;
            public float HomingLoseRange;
            // Glaive: at MaxDistance it turns and flies back to the caster, hitting everything again on the way.
            public bool Returns;
            // Hex and Leash: only enemy heroes are hit (creeps are passed through).
            public bool HeroesOnly;
            // Hex: seconds of hex on the hero hit.
            public float Hex;
            // Rebound (mod): the damage on the way back, as a fraction (0 = full, Glaive).
            public float ReturnDamage;
            // Guided (mod): turns toward the nearest enemy ahead, up to this many degrees a second.
            public float GuideDegrees;
        }

        static readonly List<Unit> s_Targets = new();
        // Game-server clients: the projectiles shown, by the server's id.
        static readonly Dictionary<int, SpellProjectile> s_Visuals = new();

        Payload _p;
        Vector3 _dir;
        float _travelled;
        Unit _ignore;
        Renderer[] _renderers;
        HashSet<Unit> _pierced;
        // Whether it hit anything yet: forks, chains, pulls and callbacks happen on the first hit only (Glaive's way back too).
        bool _hitOnce;
        HashSet<Unit> _healed;
        int _netId;
        bool _visualOnly;
        bool _returning;

        // `ignore` can't be hit by this projectile (forks never hit the target they split from).
        public static void Launch(Vector3 groundOrigin, Vector3 direction, in Payload payload, Unit ignore)
        {
            Payload data = payload;
            // Rebound: a projectile that doesn't already follow or return comes back from its range.
            if (data.Mods.reboundFraction > 0f && !data.Returns && data.Homing == null)
            {
                data.Returns = true;
                data.ReturnDamage = data.Mods.reboundFraction;
            }
            if (data.Mods.guideDegrees > 0f && data.Homing == null) data.GuideDegrees = data.Mods.guideDegrees;
            SpellProjectile p = Create(groundOrigin + Vector3.up * data.Height, direction, data);
            p._ignore = ignore;
            p._netId = Net.NetworkMatch.Instance != null
                ? Net.NetworkMatch.Instance.BroadcastSpellProjectile(p.transform.position, p._dir, data)
                : 0;
        }

        // Game-server clients: a projectile the server launched. It only flies; the server ends it (EndVisual).
        public static void LaunchVisual(int netId, Vector3 position, Vector3 direction, in Payload payload)
        {
            SpellProjectile p = Create(position, direction, payload);
            p._visualOnly = true;
            p._netId = netId;
            s_Visuals[netId] = p;
        }

        public static void EndVisual(int netId, Vector3 position)
        {
            if (!s_Visuals.Remove(netId, out SpellProjectile p) || p == null) return;
            p.transform.position = position;
            Destroy(p.gameObject);
        }

        static SpellProjectile Create(Vector3 position, Vector3 direction, in Payload payload)
        {
            GameObject go;
            if (payload.Look != DamageType.None)
            {
                go = new GameObject("SpellProjectile");
                go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
                SpellLook.BuildProjectile(go.transform, payload.Look, SpellLook.ColorsOf(payload.Caster), payload.Size);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "SpellProjectile";
                DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
                go.transform.localScale = Vector3.one * payload.Size;
                if (payload.ProjectileMaterial != null) go.GetComponent<Renderer>().sharedMaterial = payload.ProjectileMaterial;
            }

            var p = go.AddComponent<SpellProjectile>();
            p._p = payload;
            p._dir = direction.normalized;
            p._renderers = go.GetComponentsInChildren<Renderer>();
            p.SetVisible(FogOfWar.ShouldShow(payload.Team, go.transform.position));
            return p;
        }

        void SetVisible(bool visible)
        {
            foreach (Renderer r in _renderers)
                if (r != null && r.enabled != visible) r.enabled = visible;
        }

        void OnDestroy()
        {
            if (_netId == 0) return;
            if (_visualOnly) s_Visuals.Remove(_netId);
            else if (Net.NetworkMatch.Instance != null) Net.NetworkMatch.Instance.BroadcastSpellProjectileEnd(_netId, transform.position);
        }

        void Update()
        {
            float step = _p.Speed * Time.deltaTime;
            if (!Steer()) return;
            Vector3 from = transform.position;
            Vector3 to = from + _dir * step;

            if (_visualOnly)
            {
                transform.position = to;
                SetVisible(FogOfWar.ShouldShow(_p.Team, to));
                _travelled += step;
                if (_travelled >= _p.MaxDistance && !_p.Returns && _p.Homing == null) Destroy(gameObject);
                else if (_travelled >= _p.MaxDistance && _p.Returns) _returning = true;
                return;
            }

            if (_p.AllyHeal > 0f) HealAllies(from, to);
            Unit hit = FirstHit(from, to, out float t);
            // A shield in the way stops the projectile before anything behind it is hit.
            if (ProjectileShield.TryBlock(_p.Team, from, hit != null ? Vector3.Lerp(from, to, t) : to, out _))
            {
                Destroy(gameObject);
                return;
            }
            if (hit != null)
            {
                transform.position = Vector3.Lerp(from, to, t);
                OnHit(hit);
                return;
            }

            transform.position = to;
            SetVisible(FogOfWar.ShouldShow(_p.Team, to));
            _travelled += step;
            // A homing projectile can fly a few times its distance chasing (then it gives up).
            if (_p.Homing != null && _travelled > _p.MaxDistance * 4f) Destroy(gameObject);
            if (_travelled < _p.MaxDistance || _returning || _p.Homing != null) return;
            if (!_p.Returns)
            {
                Destroy(gameObject);
                return;
            }
            // Glaive: turn back; everything can be hit once more.
            _returning = true;
            _pierced?.Clear();
        }

        // Homing and returning projectiles turn toward their unit each frame. False when the projectile ended here.
        bool Steer()
        {
            Unit toward = null;
            if (_p.Homing != null)
            {
                toward = _p.Homing;
                bool lost = toward == null || !toward.IsAlive
                            || (!_visualOnly && (!toward.IsTargetable || !Vision.CanSee(_p.Team, toward)))
                            || Flat(toward.transform.position - transform.position).magnitude > _p.HomingLoseRange;
                if (lost)
                {
                    if (!_visualOnly) Destroy(gameObject);
                    return !lost || _visualOnly;
                }
            }
            else if (_returning)
            {
                toward = _p.Caster;
                if (toward == null || !toward.IsAlive || Flat(toward.transform.position - transform.position).magnitude <= toward.radius + 0.3f)
                {
                    if (!_visualOnly || toward == null) Destroy(gameObject);
                    return false;
                }
            }
            bool guided = false;
            if (toward == null && _p.GuideDegrees > 0f && !_returning)
            {
                toward = GuideTarget();
                guided = toward != null;
            }
            if (toward == null) return true;
            Vector3 d = Flat(toward.transform.position - transform.position);
            if (d.sqrMagnitude > 0.0001f)
            {
                // Guided turns gently; homing and returning turn at once.
                _dir = guided ? Vector3.RotateTowards(_dir, d.normalized, _p.GuideDegrees * Mathf.Deg2Rad * Time.deltaTime, 0f).normalized
                    : d.normalized;
                transform.rotation = Quaternion.LookRotation(_dir);
            }
            return true;
        }

        // Guided (mod): the nearest enemy the team sees within 60° ahead and the distance left to fly.
        Unit GuideTarget()
        {
            Unit best = null;
            float bestDistance = Mathf.Max(3f, _p.MaxDistance - _travelled + 2f);
            foreach (Unit u in Unit.All)
            {
                if (u.team == _p.Team || u == _ignore || !u.IsTargetable) continue;
                if (_p.HeroesOnly && u.kind != UnitKind.Hero) continue;
                if (_pierced != null && _pierced.Contains(u)) continue;
                if (!Vision.CanSee(_p.Team, u)) continue;
                Vector3 to = Flat(u.transform.position - transform.position);
                float d = to.magnitude;
                if (d > bestDistance || d < 0.01f || Vector3.Angle(_dir, to) > 60f) continue;
                best = u;
                bestDistance = d;
            }
            return best;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        // Earliest enemy along this frame's movement (flat XZ swept circle).
        Unit FirstHit(Vector3 from, Vector3 to, out float bestT)
        {
            var a = new Vector2(from.x, from.z);
            Vector2 ab = new Vector2(to.x, to.z) - a;
            float len2 = ab.sqrMagnitude;
            float radius = _p.Size * 0.5f;
            Unit best = null;
            bestT = 1f;

            foreach (Unit u in Unit.All)
            {
                if (u.team == _p.Team || u == _ignore || !u.IsTargetable) continue;
                if (_p.Homing != null && u != _p.Homing) continue;
                if (_p.HeroesOnly && u.kind != UnitKind.Hero) continue;
                if (_pierced != null && _pierced.Contains(u)) continue;
                var c = new Vector2(u.transform.position.x, u.transform.position.z);
                float t = len2 > 0f ? Mathf.Clamp01(Vector2.Dot(c - a, ab) / len2) : 0f;
                if ((c - (a + ab * t)).magnitude > u.radius + radius) continue;
                if (best == null || t < bestT)
                {
                    best = u;
                    bestT = t;
                }
            }
            return best;
        }

        // Mending Wave: allied heroes (not the caster) the projectile passes this frame, once each.
        void HealAllies(Vector3 from, Vector3 to)
        {
            var a = new Vector2(from.x, from.z);
            Vector2 ab = new Vector2(to.x, to.z) - a;
            float len2 = ab.sqrMagnitude;
            float radius = _p.Size * 0.5f;
            foreach (Unit u in Unit.All)
            {
                if (u.team != _p.Team || u.kind != UnitKind.Hero || u == _p.Caster || !u.IsAlive) continue;
                if (_healed != null && _healed.Contains(u)) continue;
                var c = new Vector2(u.transform.position.x, u.transform.position.z);
                float t = len2 > 0f ? Mathf.Clamp01(Vector2.Dot(c - a, ab) / len2) : 0f;
                if ((c - (a + ab * t)).magnitude > u.radius + radius) continue;
                (_healed ??= new HashSet<Unit>()).Add(u);
                AllyMods.Heal(_p.Caster, u, _p.AllyHeal, _p.Mods);
                AllyMods.Touched(u, _p.Mods);
                SpellLook.Play(SpellLookKind.Pulse, _p.Look, _p.Caster, u.transform.position, Vector3.zero, 1.2f, 0f);
            }
        }

        // Damage grows with the distance flown (Lance; the Farshot mod adds to it).
        float DistanceMultiplier
        {
            get
            {
                float bonus = _p.DistanceBonus + _p.Mods.farshotBonus;
                return bonus > 0f && _p.MaxDistance > 0f ? 1f + bonus * Mathf.Clamp01(_travelled / _p.MaxDistance) : 1f;
            }
        }

        void OnHit(Unit hit)
        {
            Vector3 hitGround = hit.transform.position;
            bool firstHit = !_hitOnce;
            // Rebound: the hit on the way back is a weaker one (ReturnDamage, in Explode) and doesn't split, chain or
            // detonate; the spell's own effects (stun, pull, riders) still happen.
            bool splits = firstHit && !(_returning && _p.ReturnDamage > 0f);
            float distance = DistanceMultiplier;
            Explode(new Vector3(transform.position.x, hitGround.y, transform.position.z), hit);
            _hitOnce = true;
            if (splits && _p.Mods.detonateFraction > 0f && !_p.Pierce) Detonate(hit, distance);
            if (_p.ForksRemaining > 0 && splits)
            {
                Payload child = _p;
                child.ForksRemaining--;
                child.Homing = null;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 dir = Quaternion.Euler(0f, side * _p.ForkAngle, 0f) * _dir;
                    Launch(hitGround + dir * (hit.radius + 0.2f), dir, child, ignore: hit);
                }
            }

            if (_p.ChainJumps > 0 && splits) Chain(hit);
            if (_p.CooldownRefund > 0f && firstHit && _p.Caster != null && _p.Caster.TryGetComponent(out AbilityCaster abilities))
                abilities.ReduceBasicCooldowns(_p.CooldownRefund);
            if (_p.PullToCaster && firstHit) Pull(hit);
            if (firstHit) _p.OnDirectHit?.Invoke(hit);

            // A homing projectile is done once it reaches its target, even with Pierce.
            if (_p.Pierce && _p.Homing == null)
            {
                (_pierced ??= new HashSet<Unit>()).Add(hit);
                return;
            }
            Destroy(gameObject);
        }

        // Detonate (mod): the first hit also blasts everything else around the target, damage only.
        void Detonate(Unit hit, float distance)
        {
            float radius = _p.Mods.detonateRadius;
            float damage = _p.Damage * distance * _p.Mods.detonateFraction;
            if (radius <= 0f || damage <= 0f || _p.Caster == null) return;
            Vector3 center = hit.transform.position;
            SpellLook.Play(SpellLookKind.Explosion, _p.Look != DamageType.None ? _p.Look : _p.DamageType, _p.Caster, center, Vector3.zero, radius, 0f);
            foreach (Unit u in new List<Unit>(Unit.All))
            {
                if (u == hit || u.team == _p.Team || !u.IsTargetable || !_p.Caster.IsEnemyOf(u)) continue;
                if (Flat(u.transform.position - center).magnitude - u.radius > radius) continue;
                // Already caught in the projectile's own explosion.
                if (_p.ExplosionRadius > 0f && Flat(u.transform.position - transform.position).magnitude - u.radius <= _p.ExplosionRadius) continue;
                u.TakeDamage(damage, _p.Caster, _p.DamageType);
                SpellEvents.RaiseHit(_p.Caster, u, damage, _p.DamageType);
            }
        }

        // Hook: drags the target to just in front of the caster.
        void Pull(Unit target)
        {
            if (_p.Caster == null || !_p.Caster.IsAlive || target == null || !target.IsAlive) return;
            Vector3 casterPos = _p.Caster.transform.position;
            Vector3 dir = target.transform.position - casterPos;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;
            Vector3 to = casterPos + dir.normalized * (_p.Caster.radius + target.radius + 0.4f);
            float seconds = Mathf.Clamp(dir.magnitude / 25f, 0.1f, 0.5f);
            SpellLook.Play(SpellLookKind.Tether, _p.Look, _p.Caster, target.transform.position, Vector3.zero, 0f, 0f);
            Leap.Push(target, to, seconds, replacePush: true);
        }

        // Lightning jumping from the hit target to the nearest enemies not yet struck, one after another.
        void Chain(Unit from)
        {
            var struck = new HashSet<Unit> { from };
            Unit previous = from;
            for (int jump = 0; jump < _p.ChainJumps; jump++)
            {
                Unit next = null;
                float best = _p.ChainRange;
                foreach (Unit u in Unit.All)
                {
                    if (u.team == _p.Team || !u.IsTargetable || struck.Contains(u)) continue;
                    float d = previous.EdgeDistanceTo(u);
                    if (d <= best)
                    {
                        best = d;
                        next = u;
                    }
                }
                if (next == null) return;
                struck.Add(next);
                float damage = _p.Damage * _p.ChainFraction;
                if (_p.BoltMaterial != null) LightningBolt.Spawn(previous.AimPoint, next.AimPoint, _p.BoltMaterial, _p.Team);
                else SpellLook.Play(SpellLookKind.Arc, _p.Look, _p.Caster, previous.AimPoint, next.AimPoint - previous.AimPoint, 0f, 0f);
                next.TakeDamage(damage, _p.Caster, _p.DamageType);
                SpellEvents.RaiseHit(_p.Caster, next, damage, _p.DamageType);
                previous = next;
            }
        }

        void Explode(Vector3 center, Unit primary)
        {
            s_Targets.Clear();
            if (_p.ExplosionRadius <= 0f)
            {
                s_Targets.Add(primary);
            }
            else
            {
                foreach (Unit u in Unit.All)
                {
                    if (u.team == _p.Team || !u.IsTargetable) continue;
                    Vector3 d = u.transform.position - center;
                    d.y = 0f;
                    if (d.magnitude - u.radius <= _p.ExplosionRadius) s_Targets.Add(u);
                }
            }

            var targets = new List<Unit>(s_Targets);
            s_Targets.Clear();
            // Rebound: weaker on the way back (Glaive's return is full).
            float distance = DistanceMultiplier * (_returning && _p.ReturnDamage > 0f ? _p.ReturnDamage : 1f);
            Vector3 from = _p.Caster != null ? _p.Caster.transform.position : center - _dir;
            foreach (Unit u in targets)
            {
                if (u == null || !u.IsTargetable) continue;
                // Before the hit, since the hit itself marks it (Kael's Hunter's Mark).
                bool wasMarked = _p.MarkedStunBonus > 0f && Mark.IsHuntedBy(u, _p.Team);
                // Hex deals no damage.
                if (_p.Damage > 0f) SpellHit.Deal(_p.Caster, u, _p.Damage * distance, _p.Mods, _p.ExplosionRadius > 0f ? center : from);
                if (!u.IsAlive) continue;
                if (_p.BurnDps > 0f) Burning.Apply(u, _p.BurnDps, _p.BurnDuration, _p.Caster, _p.DamageType);
                if (_p.StunDuration > 0f) Stun.Apply(u, _p.Mods.Control(_p.StunDuration + (wasMarked ? _p.MarkedStunBonus : 0f)));
                if (_p.Slow > 0f) Slow.Apply(u, _p.Slow, _p.Mods.Control(_p.SlowSeconds));
                if (_p.Root > 0f) Root.Apply(u, _p.Mods.Control(_p.Root));
                if (_p.Hex > 0f) Moba.Hex.Apply(u, _p.Mods.Control(_p.Hex));
                if (_p.AfflictTotal > 0f && _p.AfflictSeconds > 0f)
                    Affliction.Apply(u, _p.Caster, _p.DamageType, _p.AfflictTotal, _p.AfflictSeconds, _p.AfflictKey, 1, _p.AfflictSpreads);
            }

            if (_p.ExplosionRadius <= 0f) return;
            if (_p.Look != DamageType.None)
                SpellLook.Play(SpellLookKind.Explosion, _p.Look, _p.Caster, center, Vector3.zero, _p.ExplosionRadius, 0f);
            else
                SpellExplosion.Spawn(center, _p.ExplosionRadius, _p.ExplosionMaterial);
        }
    }
}
