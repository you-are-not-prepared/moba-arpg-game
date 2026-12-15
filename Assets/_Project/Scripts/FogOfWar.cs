using System.Collections.Generic;
using UnityEngine;

namespace Moba
{
    // MOBA-style fog of war for the local player's team: allies reveal circles (Unit.sightRadius) that stop at
    // walls (MapTerrain); everything else is fogged. Brush hides enemies inside it (see Vision). Enemy heroes/creeps in fog are hidden and unclickable; structures stay visible but dimmed.
    // A low-res texture (alpha = darkness) drives the ground overlay and the minimap; props are dimmed to match.
    [DefaultExecutionOrder(-60)] // before HeroController and the HUD read visibility
    public class FogOfWar : MonoBehaviour
    {
        public static FogOfWar Instance { get; private set; }

        // Vision that doesn't come from a unit (a held Shrine reveals the ground around it).
        public static readonly List<IVisionArea> Areas = new();

        public Vector2 worldMin = new(-70f, -70f);
        public Vector2 worldMax = new(70f, 70f);
        [Tooltip("Texels per side of the fog texture.")]
        public int resolution = 128;
        [Range(0f, 1f)] public float fogDarkness = 0.6f;
        [Tooltip("Width (m) of the soft edge at the rim of each vision circle.")]
        public float edgeSoftness = 2f;
        [Tooltip("How fast fog edges fade in/out (per second).")]
        public float fadeSpeed = 5f;
        [Tooltip("Ground overlay that renders the fog texture.")]
        public Renderer overlay;
        [Tooltip("Props under these roots (rocks, structures, shops) are dimmed while in fog.")]
        public Transform[] tintRoots;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int MainTexId = Shader.PropertyToID("_MainTex");

        Team _team;
        bool[] _visible;
        float[] _target;
        float[] _shown;
        Color32[] _pixels;
        readonly List<Unit> _sources = new();
        readonly Dictionary<Unit, UnitVisual> _unitVisuals = new();
        readonly List<Unit> _stale = new();
        readonly List<TintedProp> _props = new();
        MaterialPropertyBlock _block;

        public Texture2D Texture { get; private set; }

        struct UnitVisual
        {
            public Renderer[] Renderers;
            public Collider[] Colliders;
            public bool Shown;
        }

        sealed class TintedProp
        {
            public Renderer Renderer;
            public Color BaseColor;
            public int Texel;
            public float Applied = -1f;
        }

        // Whether a point is inside the player's vision (true when there's no fog).
        public static bool IsPointVisible(Vector3 world) =>
            Instance == null || !Instance.isActiveAndEnabled || Instance.IsVisible(world);

        // The local player's team (Blue when there's no fog of war, e.g. on a game server).
        public static Team LocalTeam => Instance != null && Instance.isActiveAndEnabled ? Instance._team : Team.Blue;

        // Whether something belonging to `team` at `world` should be drawn for the local player.
        public static bool ShouldShow(Team team, Vector3 world) =>
            Instance == null || !Instance.isActiveAndEnabled || team == Instance._team || Instance.IsVisible(world);

        void Awake()
        {
            Instance = this;
            int n = resolution * resolution;
            _visible = new bool[n];
            _target = new float[n];
            _shown = new float[n];
            _pixels = new Color32[n];
            for (int i = 0; i < n; i++) _shown[i] = fogDarkness;

            Texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false)
            {
                name = "FogOfWar",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            _block = new MaterialPropertyBlock();
        }

        void Start()
        {
            _team = GameManager.Instance != null ? GameManager.Instance.playerTeam : Team.Blue;
            if (overlay != null)
            {
                overlay.GetPropertyBlock(_block);
                _block.SetTexture(MainTexId, Texture);
                overlay.SetPropertyBlock(_block);
            }
            CollectProps();
        }

        void OnDisable()
        {
            // Without fog everything is visible again.
            foreach (KeyValuePair<Unit, UnitVisual> pair in _unitVisuals)
                if (pair.Key != null) Show(pair.Key, pair.Value, true);
            _unitVisuals.Clear();
            if (overlay != null) overlay.enabled = false;
        }

        void OnEnable()
        {
            if (overlay != null) overlay.enabled = true;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (Texture != null) Destroy(Texture);
        }

        void Update()
        {
            // The local player's team (on a game server it's known once their hero arrives).
            if (GameManager.Instance != null) _team = GameManager.Instance.playerTeam;
            GatherSources();
            UpdateUnits();
            UpdateGrid();
            UpdateProps();
        }

        public bool IsVisible(Vector3 world) => _visible[TexelAt(world)];

        void GatherSources()
        {
            _sources.Clear();
            foreach (Unit u in Unit.All)
                if (u.team == _team && u.IsAlive && u.sightRadius > 0f) _sources.Add(u);
            _areas.Clear();
            foreach (IVisionArea a in Areas)
                if (a.VisionTeam == _team && a.VisionRadius > 0f) _areas.Add((a.VisionCenter, a.VisionRadius));
        }

        readonly List<(Vector3 Center, float Radius)> _areas = new();

        bool SeenBySources(Unit target)
        {
            Vector3 p = target.transform.position;
            foreach (Unit s in _sources)
            {
                Vector3 d = p - s.transform.position;
                d.y = 0f;
                if (Objectives.DayNight.InSight(s, d.magnitude - target.radius, p) && Vision.HasLineOfSight(s.transform.position, p)) return true;
            }
            foreach ((Vector3 c, float r) in _areas)
            {
                Vector3 d = p - c;
                d.y = 0f;
                if (d.magnitude - target.radius <= r && Vision.HasLineOfSight(c, p)) return true;
            }
            return false;
        }

        void UpdateUnits()
        {
            foreach (Unit u in Unit.All)
            {
                bool structure = u.IsStructure;
                // Stealthed enemies stay hidden even in vision (a shimmer shows them up close, see Stealth).
                // Dead enemy heroes stay hidden (their controller hides them; fog mustn't show them again).
                // Brush hides enemies too, unless someone of ours is in it or right next to them.
                bool visible = u.team == _team || structure
                               || (u.IsAlive && !Stealth.IsHiddenFrom(u, _team)
                                   && (Mark.IsMarkedBy(u, _team) || SeenBySources(u) && !Vision.HiddenInBrush(u, _team)));
                u.IsVisibleToPlayer = visible;
                if (u.team == _team || structure)
                {
                    // An ally the fog hid while the player's team wasn't known yet (on a game server the team comes with
                    // the player's hero, e.g. a red player whose allies spawned first, or who rejoined): show it again.
                    if (_unitVisuals.Remove(u, out UnitVisual hidden) && !hidden.Shown && u.IsAlive) Show(u, hidden, true);
                    continue;
                }

                if (!_unitVisuals.TryGetValue(u, out UnitVisual visual))
                {
                    visual = new UnitVisual
                    {
                        Renderers = u.GetComponentsInChildren<Renderer>(true),
                        Colliders = u.GetComponentsInChildren<Collider>(true),
                        Shown = true,
                    };
                }
                // Also re-hide when something else switched a hidden unit's renderers back on (e.g. a hero respawning).
                if (visual.Shown != visible || (!visible && AnyRendererOn(visual))) Show(u, visual, visible);
                visual.Shown = visible;
                _unitVisuals[u] = visual;
            }

            _stale.Clear();
            foreach (Unit u in _unitVisuals.Keys)
                if (u == null) _stale.Add(u);
            foreach (Unit u in _stale) _unitVisuals.Remove(u);
        }

        static bool AnyRendererOn(UnitVisual visual)
        {
            foreach (Renderer r in visual.Renderers)
                if (r != null && r.enabled) return true;
            return false;
        }

        static void Show(Unit unit, UnitVisual visual, bool shown)
        {
            foreach (Renderer r in visual.Renderers) if (r != null) r.enabled = shown;
            foreach (Collider c in visual.Colliders) if (c != null) c.enabled = shown;
        }

        // Clears fog in a circle (a unit's sight, or a vision area); with walls on the map, only what the centre can see.
        void Reveal(Vector3 p, float r, float cellX, float cellZ)
        {
            if (MapTerrain.Instance != null)
            {
                RevealAroundWalls(MapTerrain.Instance, p, r, cellX, cellZ);
                return;
            }
            float inner = Mathf.Max(0f, r - edgeSoftness);
            int x0 = Mathf.Max(0, Mathf.FloorToInt((p.x - r - worldMin.x) / cellX));
            int x1 = Mathf.Min(resolution - 1, Mathf.FloorToInt((p.x + r - worldMin.x) / cellX));
            int z0 = Mathf.Max(0, Mathf.FloorToInt((p.z - r - worldMin.y) / cellZ));
            int z1 = Mathf.Min(resolution - 1, Mathf.FloorToInt((p.z + r - worldMin.y) / cellZ));
            float r2 = r * r;
            float inner2 = inner * inner;
            for (int z = z0; z <= z1; z++)
            {
                float dz = worldMin.y + (z + 0.5f) * cellZ - p.z;
                for (int x = x0; x <= x1; x++)
                {
                    float dx = worldMin.x + (x + 0.5f) * cellX - p.x;
                    float d2 = dx * dx + dz * dz;
                    if (d2 > r2) continue;
                    int i = z * resolution + x;
                    if (_onlyLit && !_lanternLight[i]) continue;
                    _visible[i] = true;
                    // Fully clear inside, fading to fog over the last edgeSoftness metres.
                    float darkness = d2 <= inner2 ? 0f : fogDarkness * Mathf.InverseLerp(inner, r, Mathf.Sqrt(d2));
                    if (darkness < _target[i]) _target[i] = darkness;
                }
            }
        }

        // Walls on the fog grid (from MapTerrain), built on first use and again when the terrain changes (a wall broke).
        bool[] _walls;
        int _wallsVersion;
        // What each sight circle revealed last, reused while its centre stays in the same texel (towers never move).
        readonly Dictionary<(int Texel, float Radius), Revealed> _revealCache = new();
        readonly HashSet<(int, float)> _usedReveals = new();
        readonly List<(int, float)> _staleReveals = new();
        // Reused so moving sources don't make garbage: forgotten circles go back to the pool, and one scratch map.
        readonly Stack<Revealed> _revealPool = new();
        readonly Dictionary<int, float> _best = new();

        sealed class Revealed
        {
            public readonly List<int> Texels = new();
            public readonly List<float> Darkness = new();
        }

        bool[] Walls(MapTerrain terrain)
        {
            if (_walls != null && _wallsVersion == terrain.Version) return _walls;
            _wallsVersion = terrain.Version;
            _walls = new bool[resolution * resolution];
            float cellX = (worldMax.x - worldMin.x) / resolution, cellZ = (worldMax.y - worldMin.y) / resolution;
            for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
            {
                terrain.CellOf(new Vector3(worldMin.x + (x + 0.5f) * cellX, 0f, worldMin.y + (z + 0.5f) * cellZ), out int tx, out int tz);
                _walls[z * resolution + x] = terrain.IsBlocked(tx, tz);
            }
            return _walls;
        }

        // Casts rays out from the centre; each stops at the first wall texel, which it still lights (so walls show).
        void RevealAroundWalls(MapTerrain terrain, Vector3 p, float r, float cellX, float cellZ)
        {
            if (_walls != null && _wallsVersion != terrain.Version) ForgetReveals();
            float fx = (p.x - worldMin.x) / cellX, fz = (p.z - worldMin.y) / cellZ;
            int startX = Mathf.FloorToInt(fx), startZ = Mathf.FloorToInt(fz);
            int startTexel = startZ * resolution + startX;
            var key = (startTexel, r);
            _usedReveals.Add(key);
            if (!_revealCache.TryGetValue(key, out Revealed revealed))
            {
                revealed = _revealPool.Count > 0 ? _revealPool.Pop() : new Revealed();
                _revealCache[key] = revealed;
                bool[] walls = Walls(terrain);
                float inner = Mathf.Max(0f, r - edgeSoftness);
                // Measured in texels from here on (the centre of the start texel, so the result fits anyone in it).
                float rt = r / Mathf.Min(cellX, cellZ);
                float innerT = inner / Mathf.Min(cellX, cellZ);
                const float step = 0.7f;
                int rays = Mathf.Max(16, Mathf.CeilToInt(2f * Mathf.PI * rt / step));
                int steps = Mathf.CeilToInt(rt / step);
                Dictionary<int, float> best = _best;
                best.Clear();
                for (int k = 0; k < rays; k++)
                {
                    float angle = k * (2f * Mathf.PI / rays);
                    float dx = Mathf.Cos(angle), dz = Mathf.Sin(angle);
                    for (int st = 0; st <= steps; st++)
                    {
                        float d = Mathf.Min(st * step, rt);
                        int x = (int)Mathf.Floor(startX + 0.5f + dx * d), z = (int)Mathf.Floor(startZ + 0.5f + dz * d);
                        if (x < 0 || z < 0 || x >= resolution || z >= resolution) break;
                        int i = z * resolution + x;
                        float darkness = d <= innerT ? 0f : fogDarkness * Mathf.InverseLerp(innerT, rt, d);
                        if (!best.TryGetValue(i, out float b) || darkness < b) best[i] = darkness;
                        if (i != startTexel && walls[i]) break;
                    }
                }
                foreach (KeyValuePair<int, float> pair in best)
                {
                    revealed.Texels.Add(pair.Key);
                    revealed.Darkness.Add(pair.Value);
                }
            }
            for (int n = 0; n < revealed.Texels.Count; n++)
            {
                int i = revealed.Texels[n];
                if (_onlyLit && !_lanternLight[i]) continue;
                _visible[i] = true;
                if (revealed.Darkness[n] < _target[i]) _target[i] = revealed.Darkness[n];
            }
        }

        // The terrain changed: every cached circle may now reach further.
        void ForgetReveals()
        {
            foreach (Revealed stale in _revealCache.Values)
            {
                stale.Texels.Clear();
                stale.Darkness.Clear();
                _revealPool.Push(stale);
            }
            _revealCache.Clear();
            _walls = null;
        }

        // The texels in lantern light, built again when a lantern goes out or lights up.
        bool[] _lanternLight;
        int _lanternVersion = -1;
        bool _onlyLit;

        void UpdateLanternLight(float cellX, float cellZ)
        {
            if (_lanternLight != null && _lanternVersion == Objectives.Lantern.Version) return;
            _lanternVersion = Objectives.Lantern.Version;
            _lanternLight ??= new bool[resolution * resolution];
            for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
                _lanternLight[z * resolution + x] =
                    Objectives.Lantern.Lights(new Vector3(worldMin.x + (x + 0.5f) * cellX, 0f, worldMin.y + (z + 0.5f) * cellZ));
        }

        void UpdateGrid()
        {
            System.Array.Clear(_visible, 0, _visible.Length);
            for (int i = 0; i < _target.Length; i++) _target[i] = fogDarkness;
            float cellX = (worldMax.x - worldMin.x) / resolution;
            float cellZ = (worldMax.y - worldMin.y) / resolution;

            _usedReveals.Clear();
            foreach (Unit s in _sources)
            {
                float sight = Objectives.DayNight.SightOf(s);
                Reveal(s.transform.position, sight, cellX, cellZ);
                // Gloamwood at night: further off, only what the lanterns light.
                if (sight >= s.sightRadius) continue;
                UpdateLanternLight(cellX, cellZ);
                _onlyLit = true;
                Reveal(s.transform.position, s.sightRadius, cellX, cellZ);
                _onlyLit = false;
            }
            foreach ((Vector3 c, float r) in _areas) Reveal(c, r, cellX, cellZ);
            // Forget circles nobody stands in any more.
            if (_revealCache.Count > _usedReveals.Count + 64)
            {
                _staleReveals.Clear();
                foreach ((int, float) key in _revealCache.Keys)
                    if (!_usedReveals.Contains(key)) _staleReveals.Add(key);
                foreach ((int, float) key in _staleReveals)
                {
                    Revealed stale = _revealCache[key];
                    stale.Texels.Clear();
                    stale.Darkness.Clear();
                    _revealPool.Push(stale);
                    _revealCache.Remove(key);
                }
            }

            float step = fadeSpeed * fogDarkness * Time.unscaledDeltaTime;
            for (int i = 0; i < _shown.Length; i++)
            {
                _shown[i] = Mathf.MoveTowards(_shown[i], _target[i], step);
                _pixels[i] = new Color32(0, 0, 0, (byte)(_shown[i] * 255f));
            }
            Texture.SetPixels32(_pixels);
            Texture.Apply(false);
        }

        void CollectProps()
        {
            _props.Clear();
            if (tintRoots == null) return;
            foreach (Transform root in tintRoots)
            {
                if (root == null) continue;
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    Material m = r.sharedMaterial;
                    if (m == null || !m.HasProperty(BaseColorId)) continue;
                    _props.Add(new TintedProp
                    {
                        Renderer = r,
                        BaseColor = m.GetColor(BaseColorId),
                        Texel = TexelAt(r.bounds.center),
                    });
                }
            }
        }

        void UpdateProps()
        {
            foreach (TintedProp prop in _props)
            {
                if (prop.Renderer == null) continue;
                // Quantize so the property block is only rewritten when the tint visibly changes.
                float dim = Mathf.Round(_shown[prop.Texel] * 20f) / 20f;
                if (Mathf.Approximately(dim, prop.Applied)) continue;
                prop.Applied = dim;
                Color c = prop.BaseColor * (1f - dim);
                c.a = prop.BaseColor.a;
                prop.Renderer.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, c);
                prop.Renderer.SetPropertyBlock(_block);
            }
        }

        int TexelAt(Vector3 world)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt((world.x - worldMin.x) / (worldMax.x - worldMin.x) * resolution), 0, resolution - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt((world.z - worldMin.y) / (worldMax.y - worldMin.y) * resolution), 0, resolution - 1);
            return z * resolution + x;
        }
    }

    // A circle of vision for one team that isn't a unit's sight (FogOfWar.Areas).
    public interface IVisionArea
    {
        Team VisionTeam { get; }
        Vector3 VisionCenter { get; }
        float VisionRadius { get; }
    }
}
