using System.Collections.Generic;
using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>
    /// Paints the whole map floor into one texture: textured grass with a faint build grid,
    /// a soft-edged dirt road with ruts and pebbles, shaded ponds with sandy shores, and flowers.
    /// </summary>
    public partial class MapGrid
    {
        const int GroundPixelsPerTile = 48;

        void DrawGround(List<Vector2Int> waypoints)
        {
            int ppu = GroundPixelsPerTile;
            int w = Width * ppu, h = Height * ppu;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 2,
                name = "Ground"
            };

            // Path segments in cell space (cell centres are whole numbers).
            var segA = new List<Vector2>();
            var segB = new List<Vector2>();
            for (int i = 0; i + 1 < waypoints.Count; i++)
            {
                segA.Add(waypoints[i]);
                segB.Add(waypoints[i + 1]);
            }

            Color grassDark = new Color32(0x3E, 0x7A, 0x30, 0xFF);
            Color grassLight = new Color32(0x6A, 0xA8, 0x48, 0xFF);
            Color dirt = PathColor;
            Color dirtDark = Color.Lerp(PathColor, new Color(0.35f, 0.22f, 0.1f), 0.45f);
            Color edge = Color.Lerp(grassDark, Color.black, 0.25f);
            Color sand = new Color32(0xD8, 0xC8, 0x8E, 0xFF);
            Color shallow = new Color32(0x4C, 0x92, 0xC8, 0xFF);
            Color deep = new Color32(0x2A, 0x58, 0x92, 0xFF);

            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float cx = (x + 0.5f) / ppu - 0.5f, cy = (y + 0.5f) / ppu - 0.5f;
                    int gx = Mathf.Clamp(Mathf.RoundToInt(cx), 0, Width - 1), gy = Mathf.Clamp(Mathf.RoundToInt(cy), 0, Height - 1);

                    // Grass: two layers of noise, plus a faint checker so the build grid reads.
                    float n = Noise(cx * 1.7f, cy * 1.7f) * 0.55f + Noise(cx * 7f, cy * 7f) * 0.3f + Noise(cx * 23f, cy * 23f) * 0.15f;
                    Color c = Color.Lerp(grassDark, grassLight, Mathf.Clamp01(n * 1.1f - 0.05f));
                    if ((gx + gy) % 2 == 0) c *= 0.96f;
                    // Soft tile edges, very faint.
                    float fx = Mathf.Abs(cx - gx), fy = Mathf.Abs(cy - gy);
                    if (Mathf.Max(fx, fy) > 0.485f && tiles[gx, gy] != TileType.Water) c *= 0.94f;
                    c.a = 1f;

                    // Water ponds (per tile) with a sandy shore.
                    if (tiles[gx, gy] == TileType.Water)
                    {
                        float shore = WaterInset(gx, gy, cx, cy);
                        float ripple = Mathf.Sin((cx * 2.3f + cy * 1.1f) * 9f + Noise(cx * 3f, cy * 3f) * 6f);
                        Color water = Color.Lerp(shallow, deep, Smooth(0.08f, 0.45f, shore));
                        if (ripple > 0.96f) water = Color.Lerp(water, Color.white, 0.14f);
                        Color bank = Color.Lerp(sand, c, 0.15f);
                        c = shore < 0.05f ? Color.Lerp(c, bank, Smooth(-0.02f, 0.03f, shore))
                            : Color.Lerp(bank, water, Smooth(0.05f, 0.12f, shore));
                    }

                    // The road: soft edge with a darker lip, ruts and pebbles.
                    float d = PathDistance(segA, segB, new Vector2(cx, cy), out float along);
                    if (d < 0.62f)
                    {
                        float wobble = (Noise(cx * 4f, cy * 4f) - 0.5f) * 0.07f;
                        float half = 0.43f + wobble;
                        if (d > half) c = Color.Lerp(c, edge, 0.45f * Smooth(0.62f, half, d));
                        else
                        {
                            float dn = Noise(cx * 9f, cy * 9f) * 0.6f + Noise(cx * 30f, cy * 30f) * 0.4f;
                            Color road = Color.Lerp(dirtDark, dirt, 0.55f + 0.45f * dn);
                            // Two wheel ruts along the road.
                            float rut = Mathf.Min(Mathf.Abs(d - 0.2f), 1f);
                            if (rut < 0.045f) road = Color.Lerp(road, dirtDark, 0.35f * (1f - rut / 0.045f));
                            // Pebbles.
                            if (Noise(cx * 40f, cy * 40f) > 0.86f) road = Color.Lerp(road, new Color(0.82f, 0.78f, 0.7f), 0.6f);
                            // Darker towards the edges.
                            road = Color.Lerp(road, dirtDark, Smooth(half - 0.12f, half, d) * 0.5f);
                            c = Color.Lerp(road, c, Smooth(half - 0.02f, half + 0.015f, d));
                        }
                    }
                    px[y * w + x] = c;
                }
            }

            // Flowers and grass tufts on a few open tiles (always the same ones for a layout).
            var rnd = new System.Random(Width * 73856093 ^ Height * 19349663 ^ waypoints.Count * 83492791);
            Color[] petals = { new Color(1f, 0.95f, 0.55f), new Color(1f, 1f, 1f), new Color(0.95f, 0.55f, 0.75f), new Color(0.65f, 0.7f, 1f) };
            for (int gx = 0; gx < Width; gx++)
            {
                for (int gy = 0; gy < Height; gy++)
                {
                    if (tiles[gx, gy] != TileType.Buildable) continue;
                    int count = rnd.Next(0, 4);
                    for (int k = 0; k < count; k++)
                    {
                        float fx = gx + (float)rnd.NextDouble() * 0.8f - 0.4f, fy = gy + (float)rnd.NextDouble() * 0.8f - 0.4f;
                        if (rnd.NextDouble() < 0.45) Stamp(px, w, h, fx, fy, 0.05f, petals[rnd.Next(petals.Length)], new Color(1f, 0.8f, 0.2f));
                        else Tuft(px, w, h, fx, fy, Color.Lerp(grassDark, Color.black, 0.2f));
                    }
                }
            }

            tex.SetPixels(px);
            tex.Apply(true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
            sprite.name = "Ground";
            var center = (CellToWorld(Vector2Int.zero) + CellToWorld(new Vector2Int(Width - 1, Height - 1))) / 2f;
            SpriteFactory.Create("Ground", transform, sprite, Color.white, SortOrder.Ground, center, 1f);
        }

        /// <summary>How far inside the pond a point is (0 at a shore that touches land).</summary>
        float WaterInset(int gx, int gy, float cx, float cy)
        {
            float inset = 1f;
            float lx = cx - gx, ly = cy - gy;
            bool Land(int x, int y) => !InBounds(new Vector2Int(x, y)) ? false : tiles[x, y] != TileType.Water;
            if (Land(gx - 1, gy)) inset = Mathf.Min(inset, lx + 0.5f);
            if (Land(gx + 1, gy)) inset = Mathf.Min(inset, 0.5f - lx);
            if (Land(gx, gy - 1)) inset = Mathf.Min(inset, ly + 0.5f);
            if (Land(gx, gy + 1)) inset = Mathf.Min(inset, 0.5f - ly);
            // Round the outside corners.
            if (Land(gx - 1, gy) && Land(gx, gy + 1)) inset = Mathf.Min(inset, 0.5f - Vector2.Distance(new Vector2(lx, ly), new Vector2(0f, 0f)) * 0.72f);
            if (Land(gx + 1, gy) && Land(gx, gy + 1)) inset = Mathf.Min(inset, 0.5f - Vector2.Distance(new Vector2(lx, ly), new Vector2(0f, 0f)) * 0.72f);
            if (Land(gx - 1, gy) && Land(gx, gy - 1)) inset = Mathf.Min(inset, 0.5f - Vector2.Distance(new Vector2(lx, ly), new Vector2(0f, 0f)) * 0.72f);
            if (Land(gx + 1, gy) && Land(gx, gy - 1)) inset = Mathf.Min(inset, 0.5f - Vector2.Distance(new Vector2(lx, ly), new Vector2(0f, 0f)) * 0.72f);
            return inset;
        }

        static float PathDistance(List<Vector2> a, List<Vector2> b, Vector2 p, out float along)
        {
            float best = float.MaxValue;
            along = 0f;
            for (int i = 0; i < a.Count; i++)
            {
                Vector2 ab = b[i] - a[i];
                float t = Mathf.Clamp01(Vector2.Dot(p - a[i], ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
                float d = Vector2.Distance(p, a[i] + ab * t);
                if (d < best) { best = d; along = t; }
            }
            return best;
        }

        static void Stamp(Color[] px, int w, int h, float cx, float cy, float r, Color petal, Color middle)
        {
            for (int k = 0; k < 5; k++)
            {
                float a = k * Mathf.PI * 2f / 5f;
                Dot(px, w, h, cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r, r * 0.75f, petal);
            }
            Dot(px, w, h, cx, cy, r * 0.6f, middle);
        }

        static void Tuft(Color[] px, int w, int h, float cx, float cy, Color color)
        {
            for (int k = -1; k <= 1; k++)
                for (float t = 0f; t < 1f; t += 0.1f)
                    Dot(px, w, h, cx + k * 0.05f * t + k * 0.01f, cy + t * 0.1f, 0.012f, color);
        }

        static void Dot(Color[] px, int w, int h, float cx, float cy, float r, Color color)
        {
            int ppu = GroundPixelsPerTile;
            float pxX = (cx + 0.5f) * ppu, pxY = (cy + 0.5f) * ppu, pr = r * ppu;
            for (int y = Mathf.FloorToInt(pxY - pr - 1); y <= Mathf.CeilToInt(pxY + pr + 1); y++)
                for (int x = Mathf.FloorToInt(pxX - pr - 1); x <= Mathf.CeilToInt(pxX + pr + 1); x++)
                {
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(pxX, pxY));
                    float a = Mathf.Clamp01(pr - d + 0.5f) * color.a;
                    if (a > 0f) px[y * w + x] = Color.Lerp(px[y * w + x], new Color(color.r, color.g, color.b, 1f), a);
                }
        }

        /// <summary>GLSL-style smoothstep: 0 below e0, 1 above e1 (works with e0 > e1 too).</summary>
        static float Smooth(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Smooth value noise in 0..1.</summary>
        static float Noise(float x, float y)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi;
            float u = xf * xf * (3f - 2f * xf), v = yf * yf * (3f - 2f * yf);
            float a = Hash(xi, yi), b = Hash(xi + 1, yi), c = Hash(xi, yi + 1), d = Hash(xi + 1, yi + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }
    }
}
