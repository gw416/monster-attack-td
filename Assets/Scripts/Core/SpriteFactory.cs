using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>
    /// Makes placeholder square and circle sprites in code, so the prototype needs no art.
    /// Swap these for real sprites once the loop is fun.
    /// </summary>
    public static class SpriteFactory
    {
        const int Size = 128;
        static Sprite square;
        static Sprite circle;
        static Sprite triangle;

        /// <summary>Material for every generated sprite. Set by the GameManager from the scene.</summary>
        public static Material Material;

        public static Sprite Square => square != null ? square : square = Make(false);
        public static Sprite Circle => circle != null ? circle : circle = Make(true);
        /// <summary>A triangle pointing right (+x), so rotating it aims it.</summary>
        public static Sprite Triangle => triangle != null ? triangle : triangle = MakeTriangle();

        static Sprite ring, roundedSquare, shadedCircle, shadedRounded, softCircle, blade;

        /// <summary>A thin ring (outline of a circle).</summary>
        public static Sprite Ring => ring != null ? ring : ring = MakeField("GeneratedRing", 128, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            return new Color(1, 1, 1, Edge(1f - d, 128) * Edge(d - 0.86f, 128));
        });

        /// <summary>A square with rounded corners (stone blocks, tower bases, UI-like plates).</summary>
        public static Sprite RoundedSquare => roundedSquare != null ? roundedSquare : roundedSquare = MakeField("GeneratedRoundedSquare", 128, (x, y) =>
            new Color(1, 1, 1, Edge(-RoundedBox(x, y, 0.28f), 128)));

        /// <summary>A circle lit from the top-left: light centre, darker rim. Tinted by the sprite colour.</summary>
        public static Sprite ShadedCircle => shadedCircle != null ? shadedCircle : shadedCircle = MakeField("GeneratedShadedCircle", 128, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            float a = Edge(1f - d, 128);
            float light = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(-0.35f, 0.4f)) * 0.75f);
            float shade = Mathf.Lerp(0.72f, 1.1f, light) - Smooth(0.75f, 1f, d) * 0.12f;
            return new Color(shade, shade, shade, a);
        });

        /// <summary>A rounded square lit from the top-left, with a soft bevel.</summary>
        public static Sprite ShadedRounded => shadedRounded != null ? shadedRounded : shadedRounded = MakeField("GeneratedShadedRounded", 128, (x, y) =>
        {
            float box = RoundedBox(x, y, 0.28f);
            float a = Edge(-box, 128);
            float bevel = Mathf.Clamp01(-box / 0.18f);
            float light = 0.5f + 0.25f * (y - x);
            float shade = Mathf.Lerp(0.78f, 1.05f, Mathf.Clamp01(light)) * Mathf.Lerp(0.85f, 1f, bevel);
            return new Color(shade, shade, shade, a);
        });

        /// <summary>A blurry circle for shadows and glows.</summary>
        public static Sprite SoftCircle => softCircle != null ? softCircle : softCircle = MakeField("GeneratedSoftCircle", 64, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            float a = Mathf.Clamp01(1f - d);
            return new Color(1, 1, 1, a * a * (3f - 2f * a));
        });

        /// <summary>A leaf / wing / blade shape pointing right (+x).</summary>
        public static Sprite Blade => blade != null ? blade : blade = MakeField("GeneratedBlade", 128, (x, y) =>
        {
            // Two circle arcs meeting at points on the left and right.
            float r = 1.25f, off = r - 0.45f;
            float d1 = Mathf.Sqrt(x * x + (y - off) * (y - off));
            float d2 = Mathf.Sqrt(x * x + (y + off) * (y + off));
            return new Color(1, 1, 1, Edge(r - d1, 128) * Edge(r - d2, 128));
        });

        /// <summary>Signed distance (in sprite units, -1..1 square) to a rounded box with corner radius r.</summary>
        static float RoundedBox(float x, float y, float r)
        {
            float qx = Mathf.Abs(x) - (1f - r), qy = Mathf.Abs(y) - (1f - r);
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        /// <summary>GLSL-style smoothstep: 0 below e0, 1 above e1 (works with e0 > e1 too).</summary>
        static float Smooth(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Anti-aliased edge: 0 outside, 1 inside, about one pixel of blend.</summary>
        static float Edge(float signedInside, int size) => Mathf.Clamp01(signedInside * size * 0.5f + 0.5f);

        /// <summary>Builds a sprite from a function of (x, y) in -1..1.</summary>
        static Sprite MakeField(string name, int size, System.Func<float, float, Color> f)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = name
            };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = f((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
            tex.SetPixels(pixels);
            tex.Apply(true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.name = name;
            return sprite;
        }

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
