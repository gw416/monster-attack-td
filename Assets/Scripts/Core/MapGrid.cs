using System.Collections.Generic;
using UnityEngine;

namespace MonsterAttackTD
{
    public enum TileType { Buildable, Path, Rock, Water }

    /// <summary>
    /// The tile grid: which tiles are path, buildable or blocked, which tower sits where,
    /// and conversion between grid cells and world positions. One tile = one world unit.
    /// </summary>
    public class MapGrid : MonoBehaviour
    {
        static readonly Color GrassA = new Color32(0x4E, 0x8C, 0x3A, 0xFF);
        static readonly Color GrassB = new Color32(0x56, 0x96, 0x40, 0xFF);
        static readonly Color PathColor = new Color32(0xC9, 0xA6, 0x6B, 0xFF);
        static readonly Color RockColor = new Color32(0x7C, 0x7C, 0x80, 0xFF);
        static readonly Color WaterColor = new Color32(0x3A, 0x6E, 0xA5, 0xFF);

        public int Width { get; private set; }
        public int Height { get; private set; }
        public IReadOnlyList<Vector3> PathPoints => pathPoints;
        public CityLandmark City { get; private set; }
        public Vector3 CityPosition { get; private set; }
        public Vector3 SpawnPosition { get; private set; }

        TileType[,] tiles;
        Tower[,] towers;
        Vector3 origin;
        readonly List<Vector3> pathPoints = new List<Vector3>();
        HashSet<Vector2Int> rockCells;

        public void Build(LevelData level)
        {
            Width = level.width;
            Height = level.height;
            tiles = new TileType[Width, Height];
            towers = new Tower[Width, Height];
            // Centre the grid on the world origin.
            origin = new Vector3(-(Width - 1) / 2f, -(Height - 1) / 2f, 0f);

            rockCells = new HashSet<Vector2Int>(level.rocks);
            foreach (var c in level.rocks) if (InBounds(c)) tiles[c.x, c.y] = TileType.Rock;
            foreach (var c in level.water) if (InBounds(c)) tiles[c.x, c.y] = TileType.Water;
            MarkPath(level.waypoints);

            pathPoints.Clear();
            foreach (var c in level.waypoints) pathPoints.Add(CellToWorld(c));

            DrawEnds(level.waypoints);
            DrawTiles();
            DrawPathArrows(level.waypoints);
        }

        void MarkPath(List<Vector2Int> waypoints)
        {
            for (int i = 0; i + 1 < waypoints.Count; i++)
            {
                Vector2Int a = waypoints[i], b = waypoints[i + 1];
                Vector2Int step = new Vector2Int(System.Math.Sign(b.x - a.x), System.Math.Sign(b.y - a.y));
                if (step.x != 0 && step.y != 0)
                    Debug.LogWarning($"Path segment {a} -> {b} is diagonal; keep path segments straight.");
                for (Vector2Int c = a; ; c += step)
                {
                    if (InBounds(c)) tiles[c.x, c.y] = TileType.Path;
                    if (c == b || step == Vector2Int.zero) break;
                }
            }
        }

        void DrawTiles()
        {
            var ground = new GameObject("Tiles").transform;
            ground.SetParent(transform, false);
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    var pos = CellToWorld(new Vector2Int(x, y));
                    var t = tiles[x, y];
                    Color c = t == TileType.Path ? PathColor
                        : t == TileType.Water ? WaterColor
                        : ((x + y) % 2 == 0 ? GrassA : GrassB);
                    SpriteFactory.Create($"Tile {x},{y}", ground, SpriteFactory.Square, c,
                        t == TileType.Path ? SortOrder.Path : SortOrder.Ground, pos, 1f);
                    if (t == TileType.Rock && rockCells.Contains(new Vector2Int(x, y)))
                    {
                        SpriteFactory.Create("RockShadow", ground, SpriteFactory.Circle, new Color(0, 0, 0, 0.25f), SortOrder.Decor, pos + new Vector3(0.05f, -0.07f), new Vector2(0.8f, 0.7f));
                        SpriteFactory.Create("Rock", ground, SpriteFactory.Circle, RockColor, SortOrder.Decor, pos, new Vector2(0.74f, 0.66f));
                        SpriteFactory.Create("RockSmall", ground, SpriteFactory.Circle, RockColor * 0.85f + new Color(0, 0, 0, 0.15f), SortOrder.Decor, pos + new Vector3(0.24f, -0.2f), 0.34f);
                        SpriteFactory.Create("RockLight", ground, SpriteFactory.Circle, new Color(1, 1, 1, 0.22f), SortOrder.Decor, pos + new Vector3(-0.12f, 0.12f), new Vector2(0.3f, 0.22f));
                    }
                    if (t == TileType.Water)
                    {
                        var ripple = new Color(1, 1, 1, 0.18f);
                        SpriteFactory.Create("Ripple", ground, SpriteFactory.Square, ripple, SortOrder.Decor, pos + new Vector3(-0.15f, 0.18f), new Vector2(0.32f, 0.04f));
                        SpriteFactory.Create("Ripple", ground, SpriteFactory.Square, ripple, SortOrder.Decor, pos + new Vector3(0.18f, -0.12f), new Vector2(0.26f, 0.04f));
                    }
                }
            }
        }

        void DrawEnds(List<Vector2Int> waypoints)
        {
            if (waypoints.Count < 2) return;

            // Monster cave where the path starts (usually just off the left edge of the map).
            Vector3 first = CellToWorld(waypoints[0]);
            Vector3 firstDir = (CellToWorld(waypoints[1]) - first).normalized;
            SpawnPosition = first - firstDir * 0.2f;
            SpawnLandmark.Create(transform, SpawnPosition);

            // The city sits at the end of the path, pushed a little past the last tile so its gate meets the path.
            Vector3 last = CellToWorld(waypoints[waypoints.Count - 1]);
            Vector3 lastDir = (last - CellToWorld(waypoints[waypoints.Count - 2])).normalized;
            CityPosition = last + lastDir * 0.55f;
            City = CityLandmark.Create(transform, CityPosition);

            // The castle is bigger than one tile: keep the tiles it covers free of towers.
            var end = waypoints[waypoints.Count - 1];
            var side = new Vector2Int(-Mathf.RoundToInt(lastDir.y), Mathf.RoundToInt(lastDir.x));
            foreach (var c in new[] { end + side, end - side })
                if (InBounds(c) && tiles[c.x, c.y] == TileType.Buildable) tiles[c.x, c.y] = TileType.Rock;
        }

        /// <summary>Faint arrows along the path showing which way monsters walk.</summary>
        void DrawPathArrows(List<Vector2Int> waypoints)
        {
            var arrows = new GameObject("Path Arrows").transform;
            arrows.SetParent(transform, false);
            var color = new Color(0.45f, 0.32f, 0.15f, 0.35f);
            for (int i = 0; i + 1 < waypoints.Count; i++)
            {
                Vector3 a = CellToWorld(waypoints[i]), b = CellToWorld(waypoints[i + 1]);
                Vector3 dir = (b - a).normalized;
                float len = Vector3.Distance(a, b);
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                for (float d = 0.5f; d < len; d += 1f)
                {
                    var p = a + dir * d;
                    if (!WorldToCell(p, out _)) continue;
                    var arrow = SpriteFactory.Create("Arrow", arrows, SpriteFactory.Triangle, color, SortOrder.Path + 1, p, new Vector2(0.28f, 0.3f));
                    arrow.transform.rotation = Quaternion.Euler(0, 0, angle);
                }
            }
        }

        public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < Width && c.y < Height;
        public Vector3 CellToWorld(Vector2Int c) => origin + new Vector3(c.x, c.y, 0f);

        public bool WorldToCell(Vector3 world, out Vector2Int cell)
        {
            cell = new Vector2Int(Mathf.RoundToInt(world.x - origin.x), Mathf.RoundToInt(world.y - origin.y));
            return InBounds(cell);
        }

        public TileType GetTile(Vector2Int c) => tiles[c.x, c.y];
        public Tower GetTower(Vector2Int c) => InBounds(c) ? towers[c.x, c.y] : null;
        public void SetTower(Vector2Int c, Tower t) => towers[c.x, c.y] = t;
        public bool CanBuild(Vector2Int c) => InBounds(c) && tiles[c.x, c.y] == TileType.Buildable && towers[c.x, c.y] == null;
    }
}
