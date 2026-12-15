using System.Collections.Generic;
using UnityEngine;

namespace Moba.Abilities
{
    // Link: a crackling line from `owner` (or point a) to `target` (or point b). Afterimage: a pale copy of the owner's
    // body at a. Wall: a block of ice from a to b, `size` thick. Trap: a small marker at a, `size` wide, seen by the
    // owner's team, and by enemies only within TrapRevealRange. AimLine: a thin red line from a to b that both teams see.
    // Ring: a circle of `size` radius at a. SlidingWall: an ice wall from a to b that slides `size` metres to its right
    // over `seconds` (Glacier).
    public enum WorldLookKind : byte { Link, Afterimage, Wall, Trap, AimLine, Ring, SlidingWall }

    // Things in the world that last a while and can be ended early (tethers, afterimages, walls, traps), unlike
    // SpellLook's fire-and-forget effects. Visual only: the server (or offline game) runs what they do. Show returns an
    // id to End them with; on a game server both reach every client.
    public class WorldLook : MonoBehaviour
    {
        public const float TrapRevealRange = 1.5f;

        static int s_NextId;
        static readonly Dictionary<int, WorldLook> s_Live = new();

        WorldLookKind _kind;
        Unit _owner, _target;
        Vector3 _a, _b;
        float _remaining;
        Team _team;
        LineRenderer _line;
        Renderer[] _renderers;
        Vector3 _velocity;

        // Shows it here and on a game server's clients. `seconds` <= 0: until End.
        public static int Show(WorldLookKind kind, DamageType type, Unit owner, Unit target, Vector3 a, Vector3 b,
            float size, float seconds)
        {
            int id = ++s_NextId;
            Net.NetworkMatch.Instance?.BroadcastWorldLook(id, kind, type, owner, target, a, b, size, seconds);
            ShowLocal(id, kind, type, owner, target, a, b, size, seconds);
            return id;
        }

        public static void End(int id)
        {
            if (id == 0) return;
            Net.NetworkMatch.Instance?.BroadcastWorldLookEnd(id);
            EndLocal(id);
        }

        public static void EndLocal(int id)
        {
            if (s_Live.TryGetValue(id, out WorldLook look) && look != null) Destroy(look.gameObject);
            s_Live.Remove(id);
        }

        public static void ShowLocal(int id, WorldLookKind kind, DamageType type, Unit owner, Unit target, Vector3 a,
            Vector3 b, float size, float seconds)
        {
            EndLocal(id);
            Color[] colors = SpellLook.ColorsOf(owner);
            var go = new GameObject($"WorldLook_{kind}");
            WorldLook look = go.AddComponent<WorldLook>();
            look._kind = kind;
            look._owner = owner;
            look._target = target;
            look._a = a;
            look._b = b;
            look._remaining = seconds > 0f ? seconds : float.PositiveInfinity;
            look._team = owner != null ? owner.team : Team.Neutral;
            s_Live[id] = look;

            switch (kind)
            {
                case WorldLookKind.Link:
                case WorldLookKind.AimLine:
                    look._line = go.AddComponent<LineRenderer>();
                    look._line.sharedMaterial = SpellLook.Lines;
                    look._line.positionCount = 2;
                    look._line.widthMultiplier = kind == WorldLookKind.AimLine ? 0.12f : 0.14f;
                    look._line.startColor = kind == WorldLookKind.AimLine ? new Color(1f, 0.15f, 0.1f) : colors[2];
                    look._line.endColor = kind == WorldLookKind.AimLine ? new Color(1f, 0.3f, 0.2f) : colors[0];
                    look._line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    look._line.receiveShadows = false;
                    break;
                case WorldLookKind.Afterimage:
                {
                    Color c = colors[1];
                    c.a = 0.35f;
                    float r = owner != null ? owner.radius : 0.5f;
                    SpellLook.Part(go.transform, PrimitiveType.Capsule, new Vector3(0f, 1f, 0f), new Vector3(r * 2f, 1f, r * 2f),
                        SpellLook.Glow(c, 0.6f));
                    go.transform.position = a;
                    break;
                }
                case WorldLookKind.Wall:
                case WorldLookKind.SlidingWall:
                {
                    Vector3 along = b - a;
                    along.y = 0f;
                    go.transform.SetPositionAndRotation((a + b) * 0.5f, along.sqrMagnitude > 0.001f ? Quaternion.LookRotation(along) : Quaternion.identity);
                    Color ice = Color.Lerp(colors[0], Color.white, 0.5f);
                    float thick = kind == WorldLookKind.Wall ? size : IceWall.Thickness;
                    SpellLook.Part(go.transform, PrimitiveType.Cube, new Vector3(0f, 0.9f, 0f), new Vector3(thick, 1.8f, along.magnitude),
                        SpellLook.Glow(ice, 0.4f));
                    if (kind == WorldLookKind.SlidingWall && seconds > 0f) look._velocity = go.transform.right * (size / seconds);
                    break;
                }
                case WorldLookKind.Trap:
                    go.transform.position = a;
                    SpellLook.Part(go.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0f), new Vector3(size, 0.04f, size),
                        SpellLook.Ring(colors[0]));
                    SpellLook.Part(go.transform, PrimitiveType.Cube, new Vector3(0f, 0.15f, 0f), new Vector3(size * 0.35f, 0.2f, size * 0.35f),
                        SpellLook.Glow(colors[1], 0.8f));
                    break;
                case WorldLookKind.Ring:
                    go.transform.position = a;
                    SpellLook.Part(go.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0f), new Vector3(size * 2f, 0.02f, size * 2f),
                        SpellLook.Ring(colors[1]));
                    break;
            }
            look._renderers = go.GetComponentsInChildren<Renderer>();
            look.Refresh();
        }

        void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f || (_kind == WorldLookKind.Link && _target == null && _owner == null))
            {
                Destroy(gameObject);
                return;
            }
            if (_velocity != Vector3.zero) transform.position += _velocity * Time.deltaTime;
            Refresh();
        }

        void OnDestroy()
        {
            // Drop the entry if it's still this one.
            int key = 0;
            foreach (KeyValuePair<int, WorldLook> kv in s_Live)
                if (kv.Value == this) { key = kv.Key; break; }
            if (key != 0) s_Live.Remove(key);
        }

        void Refresh()
        {
            switch (_kind)
            {
                case WorldLookKind.Link:
                {
                    Vector3 from = _owner != null ? _owner.AimPoint : _a + Vector3.up;
                    Vector3 to = _target != null ? _target.AimPoint : _b + Vector3.up;
                    _line.SetPosition(0, from);
                    _line.SetPosition(1, to);
                    _line.widthMultiplier = 0.1f + 0.05f * Mathf.Sin(Time.time * 30f);
                    _line.enabled = (_owner == null || _owner.IsVisibleToPlayer) || (_target != null && _target.IsVisibleToPlayer);
                    break;
                }
                case WorldLookKind.AimLine:
                    _line.SetPosition(0, _a + Vector3.up * 0.1f);
                    _line.SetPosition(1, _b + Vector3.up * 0.1f);
                    break;
                case WorldLookKind.Trap:
                    SetShown(TrapSeen());
                    break;
                default:
                    SetShown(FogOfWar.ShouldShow(_team, transform.position) || _kind is WorldLookKind.Wall or WorldLookKind.SlidingWall);
                    break;
            }
        }

        // The owner's team (and anyone offline watching their own traps) always; enemies only up close.
        bool TrapSeen()
        {
            Team local = FogOfWar.LocalTeam;
            if (local == _team) return true;
            foreach (Unit u in Unit.All)
            {
                if (u.team != local || u.kind != UnitKind.Hero || !u.IsAlive) continue;
                Vector3 d = u.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude <= TrapRevealRange + u.radius) return true;
            }
            // A Sentry ward of the local team nearby.
            return SentryWard.Reveals(local, transform.position, 0f);
        }

        void SetShown(bool shown)
        {
            foreach (Renderer r in _renderers)
                if (r != null) r.enabled = shown;
        }
    }
}
