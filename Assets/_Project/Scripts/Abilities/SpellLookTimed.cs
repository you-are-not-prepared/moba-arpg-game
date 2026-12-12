using UnityEngine;

namespace Moba.Abilities
{
    // Short-lived shapes for SpellLook: a lingering zone disc, a flash along a line, a growing ring, a chain. Visual
    // only; SpellLook.Play has already told the game server's clients.
    public class SpellLookTimed : MonoBehaviour
    {
        enum Mode { Zone, Line, Pulse, Tether }

        const float LineSeconds = 0.35f;
        const float PulseSeconds = 0.35f;
        const float TetherSeconds = 0.3f;
        const float ZoneFade = 0.3f;

        Mode _mode;
        float _age, _life, _size;
        Team _team;
        Renderer _renderer;
        Vector3 _scale;
        LineRenderer _line;
        Unit _caster;
        Vector3 _end;

        public static void Zone(Vector3 center, float radius, float seconds, Team team, Material material)
        {
            GameObject go = Disc("SpellZone", center, radius * 2f, material);
            SpellLookTimed t = go.AddComponent<SpellLookTimed>();
            t._mode = Mode.Zone;
            t._life = Mathf.Max(0.1f, seconds);
            t._team = team;
            t._renderer = go.GetComponent<Renderer>();
            t._scale = go.transform.localScale;
            t._renderer.enabled = FogOfWar.ShouldShow(team, center);
        }

        // A glowing bar lying from `start` along `along` (its length), `width` wide, that thins out.
        public static void Line(Vector3 start, Vector3 along, float width, Material material)
        {
            along.y = 0f;
            if (along.sqrMagnitude < 0.01f) return;
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "SpellLine";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetPositionAndRotation(start + along * 0.5f + Vector3.up * 0.25f, Quaternion.LookRotation(along));
            go.transform.localScale = new Vector3(width, 0.15f, along.magnitude);
            SetUp(go.GetComponent<Renderer>(), material);
            SpellLookTimed t = go.AddComponent<SpellLookTimed>();
            t._mode = Mode.Line;
            t._life = LineSeconds;
            t._scale = go.transform.localScale;
        }

        public static void Pulse(Vector3 center, float radius, Material material)
        {
            GameObject go = Disc("SpellPulse", center, 0.1f, material);
            SpellLookTimed t = go.AddComponent<SpellLookTimed>();
            t._mode = Mode.Pulse;
            t._life = PulseSeconds;
            t._size = radius * 2f;
        }

        public static void Tether(Unit caster, Vector3 end, Color start, Color tail)
        {
            var go = new GameObject("SpellTether");
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = SpellLook.Lines;
            line.positionCount = 2;
            line.widthMultiplier = 0.15f;
            line.startColor = start;
            line.endColor = tail;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            SpellLookTimed t = go.AddComponent<SpellLookTimed>();
            t._mode = Mode.Tether;
            t._life = TetherSeconds;
            t._line = line;
            t._caster = caster;
            t._end = end + Vector3.up * 1f;
            t.UpdateTether();
        }

        static GameObject Disc(string name, Vector3 center, float diameter, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = center + Vector3.up * 0.06f;
            go.transform.localScale = new Vector3(diameter, 0.01f, diameter);
            SetUp(go.GetComponent<Renderer>(), material);
            return go;
        }

        static void SetUp(Renderer renderer, Material material)
        {
            if (material != null) renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _life)
            {
                Destroy(gameObject);
                return;
            }
            float p = _age / _life;
            switch (_mode)
            {
                case Mode.Zone:
                    _renderer.enabled = FogOfWar.ShouldShow(_team, transform.position);
                    float fade = Mathf.Clamp01((_life - _age) / ZoneFade);
                    transform.localScale = new Vector3(_scale.x * fade, _scale.y, _scale.z * fade);
                    break;
                case Mode.Line:
                    transform.localScale = new Vector3(_scale.x * (1f - p), _scale.y, _scale.z);
                    break;
                case Mode.Pulse:
                    float d = Mathf.Lerp(0.2f, _size, Mathf.Sqrt(p));
                    transform.localScale = new Vector3(d, 0.01f, d);
                    break;
                case Mode.Tether:
                    UpdateTether();
                    _line.widthMultiplier = Mathf.Lerp(0.15f, 0.03f, p);
                    break;
            }
        }

        void UpdateTether()
        {
            Vector3 from = _caster != null ? _caster.AimPoint : _end;
            _line.SetPosition(0, from);
            _line.SetPosition(1, _end);
        }
    }
}
