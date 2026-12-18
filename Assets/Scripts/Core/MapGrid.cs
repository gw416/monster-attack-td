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
        static readonly Color CityColor = new Color32(0x3B, 0x5B, 0xA9, 0xFF);
        static readonly Color CityRoof = new Color32(0xE8, 0xE4, 0xD8, 0xFF);
        static readonly Color SpawnColor = new Color32(0x5A, 0x2A, 0x6A, 0xFF);

        public int Width { get; private set; }
        public int Height { get; private set; }
        public IReadOnlyList<Vector3> PathPoints => pathPoints;

        TileType[,] tiles;
        Tower[,] towers;
        Vector3 origin;
        readonly List<Vector3> pathPoints = new List<Vector3>();

        public void Build(LevelData level)
        {
            Width = level.width;
            Height = level.height;
            tiles = new TileType[Width, Height];
            towers = new Tower[Width, Height];
            // Centre the grid on the world origin.
            origin = new Vector3(-(Width - 1) / 2f, -(Height - 1) / 2f, 0f);

            foreach (var c in level.rocks) if (InBounds(c)) tiles[c.x, c.y] = TileType.Rock;
            foreach (var c in level.water) if (InBounds(c)) tiles[c.x, c.y] = TileType.Water;
            MarkPath(level.waypoints);

            pathPoints.Clear();
            foreach (var c in level.waypoints) pathPoints.Add(CellToWorld(c));

            DrawTiles();
            DrawEnds(level.waypoints);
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
                    if (t == TileType.Rock)
                        SpriteFactory.Create("Rock", ground, SpriteFactory.Circle, RockColor, SortOrder.Decor, pos, 0.75f);
                }
            }
        }

        void DrawEnds(List<Vector2Int> waypoints)
        {
            if (waypoints.Count < 2) return;
            // Spawn marker on the first waypoint inside the map.
            foreach (var c in waypoints)
            {
                if (!InBounds(c)) continue;
                SpriteFactory.Create("Spawn", transform, SpriteFactory.Circle, SpawnColor, SortOrder.Decor, CellToWorld(c), 0.6f);
                break;
            }
            // City at the last waypoint.
            var city = new GameObject("City").transform;
            city.SetParent(transform, false);
            city.position = CellToWorld(waypoints[waypoints.Count - 1]);
            SpriteFactory.Create("Walls", city, SpriteFactory.Square, CityColor, SortOrder.Tower, Vector3.zero, 1f);
            SpriteFactory.Create("Keep", city, SpriteFactory.Square, CityRoof, SortOrder.Tower + 1, new Vector3(0, 0.1f), 0.45f);
            SpriteFactory.Create("Gate", city, SpriteFactory.Square, new Color(0.2f, 0.15f, 0.1f), SortOrder.Tower + 2, new Vector3(-0.38f, -0.2f), new Vector2(0.2f, 0.4f));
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
