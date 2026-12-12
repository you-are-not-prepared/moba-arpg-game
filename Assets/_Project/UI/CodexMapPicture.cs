using UnityEngine;
using UnityEngine.UIElements;

namespace Moba.UI
{
    // A map in the Codex: its minimap picture (walls, river, zones, brush) with the lanes, both cores, the jungle
    // camps and the objectives drawn on top, all from the layout's data.
    public class CodexMapPicture : VisualElement
    {
        // The area the minimap picture covers (GameBuilder's MapHalfSize).
        const float HalfSize = 70f;

        static readonly Color LaneColor = new(0.85f, 0.75f, 0.5f, 0.55f);
        static readonly Color BlueColor = new(0.3f, 0.6f, 1f);
        static readonly Color RedColor = new(0.95f, 0.3f, 0.25f);
        static readonly Color CampColor = new(0.95f, 0.85f, 0.35f);
        static readonly Color ObjectiveColor = new(1f, 0.82f, 0.3f);

        MapLayoutInfo _layout;

        public CodexMapPicture()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("codex-map");
            generateVisualContent += Draw;
        }

        public void Show(MapLayoutInfo layout)
        {
            _layout = layout;
            // The picture is data, so it's set here rather than in USS.
            style.backgroundImage = layout?.minimap != null ? new StyleBackground(layout.minimap) : new StyleBackground(StyleKeyword.None);
            MarkDirtyRepaint();
        }

        Vector2 ToLocal(Vector3 world)
        {
            Rect r = contentRect;
            return new Vector2(
                Mathf.InverseLerp(-HalfSize, HalfSize, world.x) * r.width,
                (1f - Mathf.InverseLerp(-HalfSize, HalfSize, world.z)) * r.height);
        }

        void Draw(MeshGenerationContext ctx)
        {
            if (_layout == null || contentRect.width < 1f) return;
            Painter2D p = ctx.painter2D;

            // Lanes: thin, so the picture underneath stays readable.
            p.strokeColor = LaneColor;
            p.lineWidth = 3f;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            foreach (LanePath lane in _layout.lanes ?? System.Array.Empty<LanePath>())
            {
                if (lane.points == null || lane.points.Length < 2) continue;
                p.BeginPath();
                p.MoveTo(ToLocal(lane.points[0]));
                for (int i = 1; i < lane.points.Length; i++) p.LineTo(ToLocal(lane.points[i]));
                p.Stroke();
            }

            foreach (Vector3 camp in _layout.jungleCamps ?? System.Array.Empty<Vector3>()) Dot(p, ToLocal(camp), 4f, CampColor);
            foreach (MapObjectiveSpot spot in _layout.objectives ?? System.Array.Empty<MapObjectiveSpot>())
                Diamond(p, ToLocal(spot.position), 8f, ObjectiveColor);
            Dot(p, ToLocal(_layout.blueCore), 9f, BlueColor);
            Dot(p, ToLocal(_layout.redCore), 9f, RedColor);
        }

        static void Dot(Painter2D p, Vector2 at, float radius, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            p.Arc(at, radius, 0f, 360f);
            p.Fill();
            p.strokeColor = new Color(0f, 0f, 0f, 0.7f);
            p.lineWidth = 1.5f;
            p.Stroke();
        }

        static void Diamond(Painter2D p, Vector2 at, float size, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            p.MoveTo(at + new Vector2(0f, -size));
            p.LineTo(at + new Vector2(size, 0f));
            p.LineTo(at + new Vector2(0f, size));
            p.LineTo(at + new Vector2(-size, 0f));
            p.ClosePath();
            p.Fill();
            p.strokeColor = new Color(0f, 0f, 0f, 0.8f);
            p.lineWidth = 1.5f;
            p.Stroke();
        }
    }
}
