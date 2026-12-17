using UnityEngine;
using UnityEngine.UIElements;

namespace Moba.UI
{
    // Top-down map of the play area, drawn in layers: the map's picture (MapTerrain.minimap: walls, river, zones,
    // brush, lanes; or just the lanes on a map without one), fog of war, then units and the camera's view.
    // LMB (click or drag) moves the camera there; RMB orders the hero to move there.
    public class Minimap : VisualElement
    {
        public Vector2 worldMin = new(-70f, -70f);
        public Vector2 worldMax = new(70f, 70f);

        static readonly Color LaneColor = new(0.62f, 0.52f, 0.36f);
        static readonly Color AllyColor = new(0.3f, 0.6f, 1f);
        static readonly Color EnemyColor = new(0.95f, 0.3f, 0.25f);
        static readonly Color NeutralColor = new(0.95f, 0.76f, 0.3f);
        // Breach's cracked walls, while they stand (the map picture shows the gap they leave).
        static readonly Color CrackedWallColor = new(0.88f, 0.48f, 0.18f);
        static readonly Color SandbarColor = new(0.86f, 0.77f, 0.55f);
        readonly Vector3[] _corners = new Vector3[4];
        static readonly Color SelfColor = new(1f, 0.85f, 0.25f);
        static readonly Color ViewColor = new(1f, 1f, 1f, 0.85f);

        static readonly Vector2[] ViewportCorners = { new(0f, 0f), new(1f, 0f), new(1f, 1f), new(0f, 1f) };
        readonly Vector2[] _view = new Vector2[4];
        readonly VisualElement _terrain;
        readonly VisualElement _fog;
        readonly VisualElement _overlay;
        Texture2D _fogTexture;
        Texture2D _mapTexture;
        bool _dragging;

        public Minimap()
        {
            AddToClassList("minimap");

            _terrain = Layer();
            _terrain.generateVisualContent += DrawTerrain;
            _fog = Layer();
            _overlay = Layer();
            _overlay.generateVisualContent += DrawOverlay;

            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerUpEvent>(OnPointerUp);
        }

        VisualElement Layer()
        {
            var layer = new VisualElement { pickingMode = PickingMode.Ignore };
            layer.AddToClassList("minimap__layer");
            Add(layer);
            return layer;
        }

        // Called every frame by the HUD: redraws units/camera and picks up the fog texture once it exists.
        public void Refresh()
        {
            Texture2D fog = FogOfWar.Instance != null && FogOfWar.Instance.isActiveAndEnabled ? FogOfWar.Instance.Texture : null;
            if (fog != _fogTexture)
            {
                _fogTexture = fog;
                // The fog texture is runtime data, so it's assigned here rather than in USS.
                _fog.style.backgroundImage = fog != null ? new StyleBackground(fog) : new StyleBackground(StyleKeyword.None);
            }
            Texture2D map = MapTerrain.Instance != null ? MapTerrain.Instance.minimap : null;
            if (map != _mapTexture)
            {
                _mapTexture = map;
                _terrain.style.backgroundImage = map != null ? new StyleBackground(map) : new StyleBackground(StyleKeyword.None);
            }
            _terrain.MarkDirtyRepaint();
            _overlay.MarkDirtyRepaint();
        }

        public Vector2 WorldToLocal(Vector3 world)
        {
            Rect r = contentRect;
            return new Vector2(
                Mathf.InverseLerp(worldMin.x, worldMax.x, world.x) * r.width,
                (1f - Mathf.InverseLerp(worldMin.y, worldMax.y, world.z)) * r.height);
        }

        public Vector3 LocalToWorld(Vector2 local)
        {
            Rect r = contentRect;
            return new Vector3(
                Mathf.Lerp(worldMin.x, worldMax.x, local.x / r.width),
                0f,
                Mathf.Lerp(worldMin.y, worldMax.y, 1f - local.y / r.height));
        }

        void DrawTerrain(MeshGenerationContext ctx)
        {
            if (contentRect.width < 1f || contentRect.height < 1f || _mapTexture != null) return;
            MapLayout layout = MapLayout.Current;
            if (layout == null || layout.info?.lanes == null) return;

            Painter2D p = ctx.painter2D;
            p.strokeColor = LaneColor;
            p.lineWidth = 8f;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            foreach (LanePath lane in layout.info.lanes)
            {
                if (lane.points == null || lane.points.Length < 2) continue;
                p.BeginPath();
                p.MoveTo(WorldToLocal(lane.points[0]));
                for (int i = 1; i < lane.points.Length; i++) p.LineTo(WorldToLocal(lane.points[i]));
                p.Stroke();
            }
        }

        void DrawOverlay(MeshGenerationContext ctx)
        {
            if (contentRect.width < 1f || contentRect.height < 1f) return;
            GameManager game = GameManager.Instance;
            if (game == null) return;
            Painter2D p = ctx.painter2D;

            // Tidewater: the sandbars while the tide is out.
            Objectives.Tide tide = Objectives.Tide.Instance;
            if (tide != null && tide.BarsUp)
                foreach (Objectives.Tide.Segment s in tide.segments)
                {
                    Objectives.Tide.Corners(s, _corners);
                    p.fillColor = SandbarColor;
                    p.BeginPath();
                    p.MoveTo(WorldToLocal(_corners[0]));
                    for (int i = 1; i < 4; i++) p.LineTo(WorldToLocal(_corners[i]));
                    p.ClosePath();
                    p.Fill();
                }

            // Gloamwood: the lanterns; at night the lit ones with their light.
            bool night = Objectives.DayNight.IsNight;
            foreach (Objectives.Lantern lantern in Objectives.Lantern.All)
            {
                Vector2 at = WorldToLocal(lantern.transform.position);
                if (night && lantern.IsLit)
                    DrawDot(p, at, lantern.radius / (worldMax.x - worldMin.x) * contentRect.width, LanternLightColor);
                DrawDot(p, at, 1.6f, lantern.IsLit ? LanternColor : LanternOutColor);
            }

            foreach (Objectives.CrackedWall wall in Objectives.CrackedWall.All)
            {
                if (!wall.IsStanding) continue;
                wall.Corners(_corners);
                p.fillColor = CrackedWallColor;
                p.BeginPath();
                p.MoveTo(WorldToLocal(_corners[0]));
                for (int i = 1; i < 4; i++) p.LineTo(WorldToLocal(_corners[i]));
                p.ClosePath();
                p.Fill();
            }

            // Clockwork: the gates that are shut.
            Objectives.Gates gates = Objectives.Gates.Instance;
            if (gates != null)
                foreach (Objectives.Gates.Gate gate in gates.gates)
                {
                    if (gates.IsOpen(gate)) continue;
                    Objectives.Gates.Corners(gate, _corners);
                    p.strokeColor = gate.hall ? HallGateColor : GalleryGateColor;
                    p.lineWidth = 3f;
                    p.BeginPath();
                    p.MoveTo(WorldToLocal((_corners[0] + _corners[3]) * 0.5f));
                    p.LineTo(WorldToLocal((_corners[1] + _corners[2]) * 0.5f));
                    p.Stroke();
                }

            Unit self = game.hero != null ? game.hero.Unit : null;
            foreach (Unit u in Unit.All)
            {
                if (!u.IsAlive || u == self || !u.IsVisibleToPlayer || u.kind == UnitKind.Wall) continue;
                Color c = u.team == Team.Neutral ? NeutralColor : u.team == game.playerTeam ? AllyColor : EnemyColor;
                float radius = u.kind switch
                {
                    UnitKind.Core => 7f,
                    UnitKind.Tower => 5f,
                    UnitKind.Hero => 5f,
                    // Objectives are big; jungle camp monsters are small.
                    UnitKind.Monster => u.maxHealth >= 1000f ? 5.5f : 3f,
                    _ => 2.2f,
                };
                if (u.kind == UnitKind.Tower || u.kind == UnitKind.Core) DrawSquare(p, WorldToLocal(u.transform.position), radius, c);
                else DrawDot(p, WorldToLocal(u.transform.position), radius, c);
            }

            // Objectives that aren't units (Shrines, Essence Shards, the Reliquary), while up: a diamond in the
            // holder's colour.
            Objectives.ObjectiveSpawner spawner = Objectives.ObjectiveSpawner.Instance;
            if (spawner != null)
                for (int i = 0; i < spawner.spots.Length; i++)
                {
                    if (!spawner.spots[i].marker || spawner.SecondsUntil(i) >= 0f) continue;
                    Team holder = spawner.HolderOf(i);
                    Color c = holder == Team.Neutral ? NeutralColor : holder == game.playerTeam ? AllyColor : EnemyColor;
                    // Ironpass's War Cart is wherever it has been pushed to.
                    Objectives.WarCart cart = spawner.spots[i].id == Objectives.WarCart.ObjectiveId ? Objectives.WarCart.Instance : null;
                    Vector2 at = WorldToLocal(cart != null ? cart.transform.position : spawner.spots[i].position);
                    // Frontier: an outpost this hero could travel to from base right now (click it).
                    if (CanTravelTo(i, self, game))
                    {
                        p.strokeColor = Color.white;
                        p.lineWidth = 1.5f;
                        p.BeginPath();
                        p.Arc(at, TravelClickRadius, Angle.Degrees(0f), Angle.Degrees(360f));
                        p.Stroke();
                    }
                    DrawDiamond(p, at, 6f, Color.black);
                    DrawDiamond(p, at, 4.5f, c);
                }

            if (self != null && self.IsAlive)
            {
                Vector2 pos = WorldToLocal(self.transform.position);
                DrawDot(p, pos, 6f, Color.black);
                DrawDot(p, pos, 4.5f, SelfColor);
            }

            DrawCameraView(p);
        }

        void DrawCameraView(Painter2D p)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            var ground = new Plane(Vector3.up, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                Ray ray = cam.ViewportPointToRay(ViewportCorners[i]);
                if (!ground.Raycast(ray, out float t)) return;
                _view[i] = WorldToLocal(ray.GetPoint(t));
            }

            p.strokeColor = ViewColor;
            p.lineWidth = 1.5f;
            p.lineJoin = LineJoin.Miter;
            p.BeginPath();
            p.MoveTo(_view[0]);
            for (int i = 1; i < 4; i++) p.LineTo(_view[i]);
            p.ClosePath();
            p.Stroke();
        }

        static void DrawDot(Painter2D p, Vector2 center, float radius, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            p.Arc(center, radius, Angle.Degrees(0f), Angle.Degrees(360f));
            p.Fill();
        }

        static void DrawDiamond(Painter2D p, Vector2 center, float half, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            p.MoveTo(center + new Vector2(0f, -half));
            p.LineTo(center + new Vector2(half, 0f));
            p.LineTo(center + new Vector2(0f, half));
            p.LineTo(center + new Vector2(-half, 0f));
            p.ClosePath();
            p.Fill();
        }

        static void DrawSquare(Painter2D p, Vector2 center, float half, Color color)
        {
            p.fillColor = Color.black;
            p.BeginPath();
            p.MoveTo(center + new Vector2(-half - 1.5f, -half - 1.5f));
            p.LineTo(center + new Vector2(half + 1.5f, -half - 1.5f));
            p.LineTo(center + new Vector2(half + 1.5f, half + 1.5f));
            p.LineTo(center + new Vector2(-half - 1.5f, half + 1.5f));
            p.ClosePath();
            p.Fill();
            p.fillColor = color;
            p.BeginPath();
            p.MoveTo(center + new Vector2(-half, -half));
            p.LineTo(center + new Vector2(half, -half));
            p.LineTo(center + new Vector2(half, half));
            p.LineTo(center + new Vector2(-half, half));
            p.ClosePath();
            p.Fill();
        }

        static readonly Color HallGateColor = new(1f, 0.66f, 0.22f), GalleryGateColor = new(0.25f, 0.85f, 0.8f);
        static readonly Color LanternColor = new(1f, 0.82f, 0.48f), LanternOutColor = new(0.25f, 0.24f, 0.22f),
            LanternLightColor = new(1f, 0.82f, 0.48f, 0.22f);

        const float TravelClickRadius = 9f;

        // An outpost the hero's team holds, while the hero stands in its own base.
        static bool CanTravelTo(int spot, Unit self, GameManager game) =>
            self != null && !game.IsOver && Objectives.Outpost.All.Count > 0
            && Objectives.ObjectiveSpawner.Instance.HolderOf(spot) == self.team
            && Objectives.Outpost.AtSpot(spot) != null && Objectives.Waygate.InBase(self);

        // A left click on one sets off for it.
        bool TryTravel(Vector2 local, GameManager game)
        {
            Objectives.ObjectiveSpawner spawner = Objectives.ObjectiveSpawner.Instance;
            if (spawner == null || game.hero == null || Objectives.Outpost.All.Count == 0) return false;
            for (int i = 0; i < spawner.spots.Length; i++)
            {
                if (Vector2.Distance(WorldToLocal(spawner.spots[i].position), local) > TravelClickRadius) continue;
                if (!CanTravelTo(i, game.hero.Unit, game)) continue;
                game.hero.OrderTravel(i);
                return true;
            }
            return false;
        }

        void OnPointerDown(PointerDownEvent evt)
        {
            GameManager game = GameManager.Instance;
            if (game == null) return;
            Vector3 world = LocalToWorld(evt.localPosition);

            if (evt.button == 0 && TryTravel(evt.localPosition, game))
            {
                evt.StopPropagation();
                return;
            }
            if (evt.button == 0 && game.cameraRig != null)
            {
                game.cameraRig.FocusOn(world);
                _dragging = true;
                this.CapturePointer(evt.pointerId);
            }
            else if (evt.button == 1 && game.hero != null && !game.IsOver)
            {
                game.hero.OrderMove(world);
            }
            evt.StopPropagation();
        }

        void OnPointerMove(PointerMoveEvent evt)
        {
            if (!_dragging) return;
            GameManager game = GameManager.Instance;
            if (game != null && game.cameraRig != null) game.cameraRig.FocusOn(LocalToWorld(evt.localPosition));
        }

        void OnPointerUp(PointerUpEvent evt)
        {
            if (!_dragging || evt.button != 0) return;
            _dragging = false;
            this.ReleasePointer(evt.pointerId);
        }
    }
}
