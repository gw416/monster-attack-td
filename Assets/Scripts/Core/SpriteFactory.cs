using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>
    /// Makes placeholder square and circle sprites in code, so the prototype needs no art.
    /// Swap these for real sprites once the loop is fun.
    /// </summary>
    public static class SpriteFactory
    {
        const int Size = 64;
        static Sprite square;
        static Sprite circle;
        static Sprite triangle;

        /// <summary>Material for every generated sprite. Set by the GameManager from the scene.</summary>
        public static Material Material;

        public static Sprite Square => square != null ? square : square = Make(false);
        public static Sprite Circle => circle != null ? circle : circle = Make(true);
        /// <summary>A triangle pointing right (+x), so rotating it aims it.</summary>
        public static Sprite Triangle => triangle != null ? triangle : triangle = MakeTriangle();

        static Sprite MakeTriangle()
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "GeneratedTriangle"
            };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    // Point at the right edge middle; base along the left edge. Soft 1px edge.
                    float px = x + 0.5f, py = y + 0.5f - Size / 2f;
                    float halfHeightHere = (Size - px) / 2f;
                    float a = Mathf.Clamp01(halfHeightHere - Mathf.Abs(py) + 0.5f) * Mathf.Clamp01(px);
                    pixels[y * Size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
            sprite.name = tex.name;
            return sprite;
        }

        static Sprite Make(bool round)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = round ? "GeneratedCircle" : "GeneratedSquare"
            };
            var pixels = new Color32[Size * Size];
            float r = Size / 2f;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float a = 1f;
                    if (round)
                    {
                        float dx = x + 0.5f - r, dy = y + 0.5f - r;
                        a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy));
                    }
                    pixels[y * Size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
            sprite.name = tex.name;
            return sprite;
        }

        /// <summary>Creates a child object with a sprite. Scale is in tiles (1 = one tile).</summary>
        public static SpriteRenderer Create(string name, Transform parent, Sprite sprite, Color color,
            int sortingOrder, Vector3 localPosition, Vector2 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            if (sprite == null) sprite = Square;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            if (Material != null) sr.sharedMaterial = Material;
            return sr;
        }

        public static SpriteRenderer Create(string name, Transform parent, Sprite sprite, Color color,
            int sortingOrder, Vector3 localPosition, float scale)
            => Create(name, parent, sprite, color, sortingOrder, localPosition, new Vector2(scale, scale));
    }

    /// <summary>Draw order for the placeholder sprites.</summary>
    public static class SortOrder
    {
        public const int Ground = 0;
        public const int Path = 1;
        public const int Decor = 2;
        public const int Hover = 4;
        public const int Range = 5;
        public const int Tower = 10;
        public const int Monster = 20;
        public const int HealthBar = 25;
        public const int Projectile = 30;
        public const int Effect = 35;
    }
}
