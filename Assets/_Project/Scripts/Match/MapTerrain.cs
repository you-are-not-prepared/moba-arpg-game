using System;
using UnityEngine;

namespace Moba
{
    // The map's terrain as data, written by GameBuilder from the layout: which cells of the sight grid hold a wall
    // (walls block sight), the brush patches, and the minimap picture. Fog of war, bots and the minimap read it.
    // The game server has the same scene, so it agrees with every client about what a wall hides.
    public class MapTerrain : MonoBehaviour
    {
        [Serializable]
        public struct BrushPatch
        {
            public Vector3 center;
            public float radius;
        }

        public static MapTerrain Instance { get; private set; }

        public Vector2 worldMin = new(-70f, -70f);
        [Tooltip("Metres per cell of the sight grid.")]
        public float cellSize = 1f;
        public int width = 140;
        public int height = 140;
        [Tooltip("One bit per cell (row by row from worldMin): 1 = a wall that blocks sight.")]
        [HideInInspector] public byte[] sightBlocked = Array.Empty<byte>();
        public BrushPatch[] brush = Array.Empty<BrushPatch>();
        [Tooltip("The layout seen from above, for the minimap.")]
        public Texture2D minimap;

        // The brush patch each cell is in (-1 = none).
        short[] _brushCell;

        void Awake()
        {
            Instance = this;
            _brushCell = new short[width * height];
            for (int i = 0; i < _brushCell.Length; i++) _brushCell[i] = -1;
            for (short b = 0; b < brush.Length; b++)
            {
                BrushPatch patch = brush[b];
                for (int z = 0; z < height; z++)
                for (int x = 0; x < width; x++)
                {
                    Vector3 c = CellCenter(x, z);
                    float dx = c.x - patch.center.x, dz = c.z - patch.center.z;
                    if (dx * dx + dz * dz <= patch.radius * patch.radius) _brushCell[z * width + x] = b;
                }
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public Vector3 CellCenter(int x, int z) =>
            new(worldMin.x + (x + 0.5f) * cellSize, 0f, worldMin.y + (z + 0.5f) * cellSize);

        public bool CellOf(Vector3 world, out int x, out int z)
        {
            x = Mathf.FloorToInt((world.x - worldMin.x) / cellSize);
            z = Mathf.FloorToInt((world.z - worldMin.y) / cellSize);
            return x >= 0 && z >= 0 && x < width && z < height;
        }

        public bool IsBlocked(int x, int z)
        {
            if (x < 0 || z < 0 || x >= width || z >= height) return false;
            int i = z * width + x;
            return (i >> 3) < sightBlocked.Length && (sightBlocked[i >> 3] & (1 << (i & 7))) != 0;
        }

        // Whether nothing blocks sight between two points (the cells the two points stand in don't count, so a unit
        // pressed against a wall still sees and is seen).
        public bool HasLineOfSight(Vector3 from, Vector3 to)
        {
            CellOf(from, out int fx, out int fz);
            CellOf(to, out int tx, out int tz);
            float dx = to.x - from.x, dz = to.z - from.z;
            float length = Mathf.Sqrt(dx * dx + dz * dz);
            if (length < cellSize) return true;
            int steps = Mathf.CeilToInt(length / (cellSize * 0.5f));
            for (int s = 1; s < steps; s++)
            {
                float t = (float)s / steps;
                CellOf(new Vector3(from.x + dx * t, 0f, from.z + dz * t), out int x, out int z);
                if ((x == fx && z == fz) || (x == tx && z == tz)) continue;
                if (IsBlocked(x, z)) return false;
            }
            return true;
        }

        // The brush patch a point is in, or -1.
        public int BrushAt(Vector3 world)
        {
            if (_brushCell == null || !CellOf(world, out int x, out int z)) return -1;
            return _brushCell[z * width + x];
        }
    }
}
