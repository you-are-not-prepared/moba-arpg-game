using System;
using System.Collections.Generic;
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

        // Goes up whenever sight changes during the match (a cracked wall breaks, a gate turns), so caches of the grid know to rebuild.
        public int Version { get; private set; }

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

        // Clears the sight cells inside a rectangle (centre, half size along its own x and z, turned by `rotation`):
        // a cracked wall broke. The scene's grid is a copy per match, so this lasts only until the scene unloads.
        public void Open(Vector3 center, Vector2 halfSize, Quaternion rotation)
        {
            SetBlocked(CellsIn(center, halfSize, rotation), false);
        }

        // The cells inside such a rectangle that no wall blocks: what a gate there shuts and opens again (SetBlocked),
        // without touching the walls it stands between.
        public int[] OpenCellsIn(Vector3 center, Vector2 halfSize, Quaternion rotation)
        {
            List<int> cells = CellsIn(center, halfSize, rotation);
            cells.RemoveAll(i => (sightBlocked[i >> 3] & (1 << (i & 7))) != 0);
            return cells.ToArray();
        }

        public void SetBlocked(IReadOnlyList<int> cells, bool blocked)
        {
            bool changed = false;
            for (int k = 0; k < cells.Count; k++)
            {
                int i = cells[k];
                byte bit = (byte)(1 << (i & 7));
                if ((sightBlocked[i >> 3] & bit) != 0 == blocked) continue;
                sightBlocked[i >> 3] ^= bit;
                changed = true;
            }
            if (changed) Version++;
        }

        List<int> CellsIn(Vector3 center, Vector2 halfSize, Quaternion rotation)
        {
            var cells = new List<int>();
            Quaternion inverse = Quaternion.Inverse(rotation);
            float reach = halfSize.magnitude + cellSize;
            CellOf(center - new Vector3(reach, 0f, reach), out int x0, out int z0);
            CellOf(center + new Vector3(reach, 0f, reach), out int x1, out int z1);
            for (int z = Mathf.Max(0, z0); z <= Mathf.Min(height - 1, z1); z++)
            for (int x = Mathf.Max(0, x0); x <= Mathf.Min(width - 1, x1); x++)
            {
                Vector3 local = inverse * (CellCenter(x, z) - new Vector3(center.x, 0f, center.z));
                // Half a cell of slack, so cells the wall only partly covers count too.
                if (Mathf.Abs(local.x) > halfSize.x + cellSize * 0.5f || Mathf.Abs(local.z) > halfSize.y + cellSize * 0.5f) continue;
                int i = z * width + x;
                if ((i >> 3) < sightBlocked.Length) cells.Add(i);
            }
            return cells;
        }

        // The brush patch a point is in, or -1.
        public int BrushAt(Vector3 world)
        {
            if (_brushCell == null || !CellOf(world, out int x, out int z)) return -1;
            return _brushCell[z * width + x];
        }
    }
}
