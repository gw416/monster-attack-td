using System.Collections.Generic;
using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>
    /// Draws a monster from shaded, outlined shapes (or from MonsterData.sprite when one is set),
    /// with a walking (or flying) animation and a hit flash. All sorting orders here are inside the
    /// monster's SortingGroup, so they only need to be in order relative to each other.
    /// </summary>
    public class MonsterVisual : MonoBehaviour
    {
        // Draw order inside the monster: shadow, then every outline, then the parts in their own order.
        const int ShadowOrder = 0, OutlineOrder = 1, PartBase = 2;

        MonsterData data;
        Transform root;
        Transform body;   // everything but the shadow; bobs while walking
        readonly List<SpriteRenderer> flashParts = new List<SpriteRenderer>();
        readonly List<Color> flashColors = new List<Color>();
        Transform footA, footB, wingA, wingB, glow;
        Vector3 footAPos, footBPos;
        SpriteRenderer shadow;
        float facing = 1f;
        float walkTime;
        bool legsSwing, flying;
        float speedScale = 1f;
        float outline;    // outline thickness in tiles
        Color ink;        // outline colour

        /// <summary>Slows the walk animation (used while the monster is slowed).</summary>
        public void SetSpeedScale(float scale) => speedScale = scale;

        public static MonsterVisual Create(Transform parent, MonsterData data)
        {
            var go = new GameObject("Visual");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<MonsterVisual>();
            v.data = data;
            v.root = go.transform;
            v.walkTime = Random.value * 10f;
            v.Build();
            return v;
        }

        void Build()
        {
            float s = data.size;
            flying = data.flies;
            outline = Mathf.Clamp(0.035f * s + 0.012f, 0.018f, 0.05f);
            ink = Color.Lerp(data.color, Color.black, 0.82f);

            shadow = SpriteFactory.Create("Shadow", root, SpriteFactory.SoftCircle, new Color(0, 0, 0, flying ? 0.22f : 0.35f), ShadowOrder,
                new Vector3(0, (flying ? -0.62f : -0.44f) * s), new Vector2((flying ? 0.7f : 1.05f) * s, 0.34f * s));
            body = new GameObject("Body").transform;
            body.SetParent(root, false);

            if (data.sprite != null)
            {
                var b = data.sprite.bounds.size;
                float scale = s / Mathf.Max(b.x, b.y, 0.01f);
                AddFlash(SpriteFactory.Create("Sprite", body, data.sprite, Color.white, PartBase + 3, Vector3.zero, scale));
                return;
            }

            switch (data.look)
            {
                case MonsterLook.Runner: BuildRunner(s); break;
                case MonsterLook.Swarmling: BuildSwarmling(s); break;
                case MonsterLook.Brute: BuildBrute(s); break;
                case MonsterLook.Golem: BuildGolem(s); break;
                case MonsterLook.King: BuildKing(s); break;
                case MonsterLook.Bat: BuildBat(s); break;
                case MonsterLook.Healer: BuildHealer(s); break;
                default: BuildGrunt(s); break;
            }
        }

        // ---------- Drawing helpers ----------

        /// <summary>
        /// One shape of the monster with a dark outline behind it. The outline is a child, so it
        /// follows the part when it moves (feet, wings).
        /// </summary>
        SpriteRenderer Part(string name, Sprite sprite, Color color, int order, Vector3 pos, Vector2 size, float angle = 0f, bool outlined = true, Transform parent = null)
        {
            var sr = SpriteFactory.Create(name, parent != null ? parent : body, sprite, color, PartBase + order, pos, size);
            sr.transform.localRotation = Quaternion.Euler(0, 0, angle);
            if (outlined)
            {
                var o = SpriteFactory.Create("Outline", sr.transform, OutlineSprite(sprite), ink, OutlineOrder, Vector3.zero,
                    new Vector2(1f + 2f * outline / Mathf.Max(0.01f, size.x), 1f + 2f * outline / Mathf.Max(0.01f, size.y)));
                o.transform.localPosition = sprite == SpriteFactory.Triangle ? new Vector3(-outline * 0.5f / Mathf.Max(0.01f, size.x), 0f) : Vector3.zero;
            }
            return sr;
        }

        SpriteRenderer Part(string name, Sprite sprite, Color color, int order, Vector3 pos, float size, float angle = 0f, bool outlined = true, Transform parent = null)
            => Part(name, sprite, color, order, pos, new Vector2(size, size), angle, outlined, parent);

        static Sprite OutlineSprite(Sprite s)
        {
            if (s == SpriteFactory.ShadedCircle) return SpriteFactory.Circle;
            if (s == SpriteFactory.ShadedRounded) return SpriteFactory.RoundedSquare;
            return s;
        }

        /// <summary>A cartoon eye: white, outlined, with a pupil looking forward and a shine.</summary>
        void Eye(Vector3 pos, float size, Color? iris = null)
        {
            Part("Eye", SpriteFactory.Circle, Color.white, 6, pos, size);
            SpriteFactory.Create("Pupil", body, SpriteFactory.Circle, iris ?? new Color(0.08f, 0.05f, 0.05f), PartBase + 7, pos + new Vector3(size * 0.16f, -size * 0.02f), size * 0.52f);
            SpriteFactory.Create("Shine", body, SpriteFactory.Circle, Color.white, PartBase + 8, pos + new Vector3(size * 0.26f, size * 0.14f), size * 0.18f);
        }

        void Glow(Vector3 pos, Vector2 size, Color color, int order = 5)
            => SpriteFactory.Create("Glow", body, SpriteFactory.SoftCircle, new Color(color.r, color.g, color.b, 0.55f), PartBase + order, pos, size);

        void Feet(Sprite sprite, Color color, Vector3 a, Vector3 b, Vector2 size, bool swing)
        {
            legsSwing = swing;
            footA = Part("Foot", sprite, color, 0, a, size).transform;
            footB = Part("Foot", sprite, color, 0, b, size).transform;
            footAPos = a;
            footBPos = b;
        }

        static Color Dark(Color c, float t = 0.45f) => Color.Lerp(c, Color.black, t);
        static Color Light(Color c, float t = 0.3f) => Color.Lerp(c, Color.white, t);

        // ---------- Monsters ----------

        void BuildGrunt(float s)
        {
            Color skin = data.color, dark = Dark(skin), belly = Light(skin, 0.4f);
            Color bone = new Color(0.97f, 0.92f, 0.8f);
            Feet(SpriteFactory.ShadedCircle, dark, new Vector3(-0.2f * s, -0.38f * s), new Vector3(0.2f * s, -0.38f * s), new Vector2(0.34f * s, 0.24f * s), false);

            Part("Horn", SpriteFactory.Triangle, bone, 1, new Vector3(-0.22f * s, 0.4f * s), new Vector2(0.34f * s, 0.2f * s), 112f);
            Part("Horn", SpriteFactory.Triangle, bone, 1, new Vector3(0.24f * s, 0.4f * s), new Vector2(0.34f * s, 0.2f * s), 68f);
            Part("Arm", SpriteFactory.ShadedCircle, dark, 1, new Vector3(-0.42f * s, -0.06f * s), new Vector2(0.22f * s, 0.3f * s), 20f);
            AddFlash(Part("Body", SpriteFactory.ShadedCircle, skin, 2, Vector3.zero, new Vector2(s, 0.96f * s)));
            SpriteFactory.Create("Belly", body, SpriteFactory.ShadedCircle, belly, PartBase + 3, new Vector3(0.06f * s, -0.17f * s), new Vector2(0.56f * s, 0.44f * s));
            Part("Arm", SpriteFactory.ShadedCircle, skin, 4, new Vector3(0.4f * s, -0.12f * s), new Vector2(0.22f * s, 0.3f * s), -25f);
            for (int i = 0; i < 2; i++)
                Part("Claw", SpriteFactory.Triangle, bone, 5, new Vector3((0.5f + i * 0.04f) * s, (-0.22f - i * 0.06f) * s), new Vector2(0.1f * s, 0.07f * s), -30f, false);

            Eye(new Vector3(0.05f * s, 0.12f * s), 0.24f * s);
            Eye(new Vector3(0.3f * s, 0.12f * s), 0.24f * s);
            Part("Brow", SpriteFactory.RoundedSquare, dark, 9, new Vector3(0.18f * s, 0.27f * s), new Vector2(0.46f * s, 0.08f * s), -10f, false);
            Part("Mouth", SpriteFactory.RoundedSquare, Dark(skin, 0.75f), 5, new Vector3(0.22f * s, -0.12f * s), new Vector2(0.32f * s, 0.1f * s), 0f, false);
            for (int i = 0; i < 2; i++)
                Part("Tooth", SpriteFactory.Triangle, bone, 6, new Vector3((0.14f + i * 0.16f) * s, -0.1f * s), new Vector2(0.1f * s, 0.09f * s), 90f, false);
        }

        void BuildRunner(float s)
        {
            Color skin = data.color, dark = Dark(skin, 0.5f), stripe = Dark(skin, 0.22f), beak = new Color(0.98f, 0.82f, 0.35f);
            Feet(SpriteFactory.RoundedSquare, dark, new Vector3(-0.12f * s, -0.42f * s), new Vector3(0.14f * s, -0.42f * s), new Vector2(0.1f * s, 0.44f * s), true);

            Part("Tail", SpriteFactory.Blade, dark, 1, new Vector3(-0.62f * s, 0.12f * s), new Vector2(0.55f * s, 0.24f * s), 160f);
            for (int i = 0; i < 3; i++)
                Part("Spike", SpriteFactory.Triangle, stripe, 1, new Vector3((-0.32f + i * 0.24f) * s, 0.36f * s), new Vector2(0.24f * s, 0.2f * s), 105f);
            AddFlash(Part("Body", SpriteFactory.ShadedCircle, skin, 2, Vector3.zero, new Vector2(1.25f * s, 0.86f * s)));
            SpriteFactory.Create("Belly", body, SpriteFactory.ShadedCircle, Light(skin, 0.45f), PartBase + 3, new Vector3(0.1f * s, -0.18f * s), new Vector2(0.7f * s, 0.36f * s));
            for (int i = 0; i < 2; i++)
                SpriteFactory.Create("Stripe", body, SpriteFactory.RoundedSquare, stripe, PartBase + 3, new Vector3((-0.24f + i * 0.18f) * s, 0.1f * s), new Vector2(0.1f * s, 0.55f * s));
            Part("Beak", SpriteFactory.Triangle, beak, 4, new Vector3(0.66f * s, -0.04f * s), new Vector2(0.3f * s, 0.24f * s));
            Eye(new Vector3(0.3f * s, 0.12f * s), 0.36f * s);
        }

        void BuildSwarmling(float s)
        {
            Color shell = data.color, dark = Dark(shell, 0.55f);
            Feet(SpriteFactory.RoundedSquare, dark, new Vector3(-0.15f * s, -0.38f * s), new Vector3(0.18f * s, -0.38f * s), new Vector2(0.08f * s, 0.34f * s), true);
            // Little buzzing wings on top, a shiny shell split down the middle, and antennae.
            wingA = Part("Wing", SpriteFactory.Blade, new Color(0.85f, 0.95f, 1f, 0.75f), 0, new Vector3(-0.1f * s, 0.4f * s), new Vector2(0.7f * s, 0.32f * s), 120f).transform;
            wingB = Part("Wing", SpriteFactory.Blade, new Color(0.85f, 0.95f, 1f, 0.75f), 0, new Vector3(0.05f * s, 0.42f * s), new Vector2(0.7f * s, 0.32f * s), 70f).transform;
            AddFlash(Part("Body", SpriteFactory.ShadedCircle, shell, 2, Vector3.zero, new Vector2(1.15f * s, 0.95f * s)));
            SpriteFactory.Create("Split", body, SpriteFactory.RoundedSquare, dark, PartBase + 3, new Vector3(-0.1f * s, 0.05f * s), new Vector2(0.06f * s, 0.8f * s));
            SpriteFactory.Create("Spot", body, SpriteFactory.Circle, Light(shell, 0.5f), PartBase + 3, new Vector3(-0.3f * s, 0.15f * s), 0.18f * s);
            Part("Head", SpriteFactory.ShadedCircle, dark, 4, new Vector3(0.42f * s, -0.02f * s), 0.48f * s);
            Part("Antenna", SpriteFactory.RoundedSquare, dark, 3, new Vector3(0.62f * s, 0.3f * s), new Vector2(0.05f * s, 0.4f * s), -35f, false);
            Eye(new Vector3(0.52f * s, 0.04f * s), 0.24f * s, new Color(0.6f, 0.05f, 0.1f));
        }

        void BuildBrute(float s)
        {
            Color skin = data.color, dark = Dark(skin, 0.5f), metal = new Color(0.62f, 0.66f, 0.72f), metalDark = new Color(0.3f, 0.32f, 0.36f);
            Feet(SpriteFactory.ShadedRounded, metalDark, new Vector3(-0.2f * s, -0.42f * s), new Vector3(0.22f * s, -0.42f * s), new Vector2(0.3f * s, 0.2f * s), false);

            // A big ogre in iron armour: helmet, shoulder plate and belly plate show its armour.
            Part("Arm", SpriteFactory.ShadedCircle, dark, 1, new Vector3(-0.46f * s, -0.05f * s), new Vector2(0.28f * s, 0.4f * s), 15f);
            AddFlash(Part("Body", SpriteFactory.ShadedCircle, skin, 2, new Vector3(0, -0.02f * s), new Vector2(1.05f * s, 0.98f * s)));
            Part("Plate", SpriteFactory.ShadedRounded, metal, 3, new Vector3(0.02f * s, -0.2f * s), new Vector2(0.62f * s, 0.4f * s));
            for (int i = -1; i <= 1; i += 2)
                SpriteFactory.Create("Rivet", body, SpriteFactory.Circle, metalDark, PartBase + 4, new Vector3((0.02f + i * 0.22f) * s, -0.1f * s), 0.06f * s);
            Part("Helmet", SpriteFactory.ShadedCircle, metal, 4, new Vector3(0.05f * s, 0.32f * s), new Vector2(0.72f * s, 0.46f * s));
            Part("Visor", SpriteFactory.RoundedSquare, metalDark, 5, new Vector3(0.2f * s, 0.24f * s), new Vector2(0.4f * s, 0.12f * s), 0f, false);
            Glow(new Vector3(0.26f * s, 0.24f * s), new Vector2(0.38f * s, 0.16f * s), new Color(1f, 0.5f, 0.2f), 6);
            SpriteFactory.Create("Eye", body, SpriteFactory.Circle, new Color(1f, 0.75f, 0.3f), PartBase + 7, new Vector3(0.18f * s, 0.24f * s), 0.07f * s);
            SpriteFactory.Create("Eye", body, SpriteFactory.Circle, new Color(1f, 0.75f, 0.3f), PartBase + 7, new Vector3(0.32f * s, 0.24f * s), 0.07f * s);
            Part("Spike", SpriteFactory.Triangle, metal, 3, new Vector3(0.05f * s, 0.58f * s), new Vector2(0.2f * s, 0.16f * s), 90f);
            Part("Shoulder", SpriteFactory.ShadedRounded, metal, 6, new Vector3(0.36f * s, 0.06f * s), new Vector2(0.34f * s, 0.26f * s), -15f);
            Part("Fist", SpriteFactory.ShadedCircle, skin, 7, new Vector3(0.48f * s, -0.2f * s), 0.26f * s);
            Part("Tusk", SpriteFactory.Triangle, new Color(0.97f, 0.92f, 0.8f), 8, new Vector3(0.36f * s, 0.06f * s), new Vector2(0.12f * s, 0.08f * s), 70f, false);
        }

        void BuildGolem(float s)
        {
            Color stone = data.color, dark = Dark(stone, 0.4f), light = Light(stone, 0.2f);
            Color moss = new Color(0.35f, 0.58f, 0.28f), glowColor = new Color(0.4f, 0.95f, 1f);
            Feet(SpriteFactory.ShadedRounded, dark, new Vector3(-0.2f * s, -0.4f * s), new Vector3(0.2f * s, -0.4f * s), new Vector2(0.26f * s, 0.22f * s), false);

            Part("FistBack", SpriteFactory.ShadedRounded, dark, 1, new Vector3(-0.5f * s, -0.05f * s), 0.32f * s, 12f);
            AddFlash(Part("Body", SpriteFactory.ShadedRounded, stone, 2, new Vector3(0, -0.02f * s), new Vector2(0.82f * s, 0.72f * s)));
            Part("Chest", SpriteFactory.ShadedRounded, light, 3, new Vector3(-0.05f * s, -0.08f * s), new Vector2(0.42f * s, 0.32f * s), 6f, false);
            // Glowing rune cracks.
            Glow(new Vector3(-0.05f * s, -0.08f * s), new Vector2(0.3f * s, 0.3f * s), glowColor, 4);
            SpriteFactory.Create("Rune", body, SpriteFactory.RoundedSquare, glowColor, PartBase + 5, new Vector3(-0.05f * s, -0.08f * s), new Vector2(0.05f * s, 0.24f * s)).transform.localRotation = Quaternion.Euler(0, 0, -25f);
            SpriteFactory.Create("Rune", body, SpriteFactory.RoundedSquare, glowColor, PartBase + 5, new Vector3(-0.05f * s, -0.08f * s), new Vector2(0.18f * s, 0.05f * s)).transform.localRotation = Quaternion.Euler(0, 0, 15f);
            SpriteFactory.Create("Moss", body, SpriteFactory.ShadedCircle, moss, PartBase + 4, new Vector3(-0.22f * s, 0.3f * s), new Vector2(0.34f * s, 0.14f * s));
            AddFlash(Part("Head", SpriteFactory.ShadedRounded, stone, 5, new Vector3(0.12f * s, 0.4f * s), new Vector2(0.44f * s, 0.32f * s)));
            SpriteFactory.Create("Brow", body, SpriteFactory.RoundedSquare, dark, PartBase + 6, new Vector3(0.16f * s, 0.48f * s), new Vector2(0.42f * s, 0.07f * s));
            Glow(new Vector3(0.22f * s, 0.39f * s), new Vector2(0.4f * s, 0.2f * s), glowColor, 6);
            SpriteFactory.Create("Eye", body, SpriteFactory.Circle, glowColor, PartBase + 7, new Vector3(0.14f * s, 0.39f * s), 0.08f * s);
            SpriteFactory.Create("Eye", body, SpriteFactory.Circle, glowColor, PartBase + 7, new Vector3(0.3f * s, 0.39f * s), 0.08f * s);
            AddFlash(Part("Fist", SpriteFactory.ShadedRounded, stone, 8, new Vector3(0.5f * s, -0.12f * s), 0.34f * s));
        }

        void BuildKing(float s)
        {
            Color skin = data.color, dark = Dark(skin, 0.5f), belly = Light(skin, 0.25f);
            Color gold = new Color(1f, 0.82f, 0.25f), cape = new Color(0.6f, 0.08f, 0.14f), fur = new Color(0.95f, 0.93f, 0.88f);
            Feet(SpriteFactory.ShadedCircle, dark, new Vector3(-0.22f * s, -0.4f * s), new Vector3(0.22f * s, -0.4f * s), new Vector2(0.3f * s, 0.2f * s), false);

            Part("Cape", SpriteFactory.ShadedCircle, cape, 0, new Vector3(-0.14f * s, -0.06f * s), new Vector2(0.98f * s, 0.92f * s));
            Part("Horn", SpriteFactory.Triangle, new Color(0.22f, 0.16f, 0.16f), 1, new Vector3(-0.3f * s, 0.38f * s), new Vector2(0.42f * s, 0.2f * s), 140f);
            Part("Horn", SpriteFactory.Triangle, new Color(0.22f, 0.16f, 0.16f), 1, new Vector3(0.3f * s, 0.38f * s), new Vector2(0.42f * s, 0.2f * s), 40f);
            Part("Scepter", SpriteFactory.RoundedSquare, gold, 1, new Vector3(0.44f * s, 0.05f * s), new Vector2(0.06f * s, 0.75f * s), -12f);
            Part("Orb", SpriteFactory.ShadedCircle, new Color(0.9f, 0.2f, 0.3f), 2, new Vector3(0.52f * s, 0.42f * s), 0.16f * s);
            AddFlash(Part("Body", SpriteFactory.ShadedCircle, skin, 3, Vector3.zero, new Vector2(0.9f * s, 0.85f * s)));
            SpriteFactory.Create("Belly", body, SpriteFactory.ShadedCircle, belly, PartBase + 4, new Vector3(0.04f * s, -0.16f * s), new Vector2(0.5f * s, 0.4f * s));
            Part("Collar", SpriteFactory.ShadedRounded, fur, 5, new Vector3(-0.04f * s, -0.02f * s), new Vector2(0.7f * s, 0.12f * s));
            Part("CrownBand", SpriteFactory.ShadedRounded, gold, 6, new Vector3(0, 0.42f * s), new Vector2(0.44f * s, 0.12f * s));
            for (int i = -1; i <= 1; i++)
                Part("CrownSpike", SpriteFactory.Triangle, gold, 6, new Vector3(i * 0.15f * s, 0.52f * s), new Vector2(0.16f * s, 0.13f * s), 90f);
            SpriteFactory.Create("Jewel", body, SpriteFactory.ShadedCircle, new Color(0.3f, 0.95f, 0.55f), PartBase + 7, new Vector3(0, 0.42f * s), 0.08f * s);
            Glow(new Vector3(0.2f * s, 0.14f * s), new Vector2(0.44f * s, 0.2f * s), new Color(1f, 0.25f, 0.1f), 7);
            SpriteFactory.Create("Eye", body, SpriteFactory.Circle, new Color(1f, 0.35f, 0.15f), PartBase + 8, new Vector3(0.1f * s, 0.14f * s), 0.1f * s);
            SpriteFactory.Create("Eye", body, SpriteFactory.Circle, new Color(1f, 0.35f, 0.15f), PartBase + 8, new Vector3(0.3f * s, 0.14f * s), 0.1f * s);
            Part("Mouth", SpriteFactory.RoundedSquare, dark, 7, new Vector3(0.2f * s, -0.08f * s), new Vector2(0.34f * s, 0.08f * s), 0f, false);
            for (int i = 0; i < 2; i++)
                Part("Fang", SpriteFactory.Triangle, Color.white, 8, new Vector3((0.1f + i * 0.2f) * s, -0.13f * s), new Vector2(0.09f * s, 0.09f * s), -90f, false);
        }

        void BuildBat(float s)
        {
            Color fur = data.color, dark = Dark(fur, 0.45f), membrane = Light(fur, 0.15f);
            // Wings pivot at the shoulders, so they are parented to small pivots that rotate.
            wingA = new GameObject("WingPivot").transform; wingA.SetParent(body, false); wingA.localPosition = new Vector3(-0.08f * s, 0.08f * s);
            wingB = new GameObject("WingPivot").transform; wingB.SetParent(body, false); wingB.localPosition = new Vector3(0.08f * s, 0.08f * s);
            Part("Wing", SpriteFactory.Blade, membrane, 0, new Vector3(-0.45f * s, 0.1f * s), new Vector2(0.95f * s, 0.42f * s), 160f, true, wingA);
            Part("Wing", SpriteFactory.Blade, membrane, 0, new Vector3(0.45f * s, 0.1f * s), new Vector2(0.95f * s, 0.42f * s), 20f, true, wingB);
            Part("Ear", SpriteFactory.Triangle, dark, 1, new Vector3(-0.1f * s, 0.36f * s), new Vector2(0.24f * s, 0.16f * s), 100f);
            Part("Ear", SpriteFactory.Triangle, dark, 1, new Vector3(0.16f * s, 0.36f * s), new Vector2(0.24f * s, 0.16f * s), 80f);
            AddFlash(Part("Body", SpriteFactory.ShadedCircle, fur, 2, Vector3.zero, new Vector2(0.62f * s, 0.66f * s)));
            Glow(new Vector3(0.12f * s, 0.06f * s), new Vector2(0.36f * s, 0.18f * s), new Color(1f, 0.2f, 0.2f), 3);
            SpriteFactory.Create("Eye", body, SpriteFactory.Circle, new Color(1f, 0.3f, 0.25f), PartBase + 4, new Vector3(0.04f * s, 0.06f * s), 0.1f * s);
            SpriteFactory.Create("Eye", body, SpriteFactory.Circle, new Color(1f, 0.3f, 0.25f), PartBase + 4, new Vector3(0.2f * s, 0.06f * s), 0.1f * s);
            for (int i = 0; i < 2; i++)
                Part("Fang", SpriteFactory.Triangle, Color.white, 5, new Vector3((0.07f + i * 0.1f) * s, -0.12f * s), new Vector2(0.07f * s, 0.07f * s), -90f, false);
        }

        void BuildHealer(float s)
        {
            Color robe = data.color, dark = Dark(robe, 0.5f), trim = new Color(0.95f, 0.85f, 0.5f), heal = new Color(0.45f, 1f, 0.55f);
            Feet(SpriteFactory.ShadedCircle, dark, new Vector3(-0.15f * s, -0.42f * s), new Vector3(0.15f * s, -0.42f * s), new Vector2(0.24f * s, 0.16f * s), false);

            // A hooded shaman with a glowing staff.
            Part("Staff", SpriteFactory.RoundedSquare, new Color(0.5f, 0.32f, 0.18f), 0, new Vector3(0.42f * s, 0.05f * s), new Vector2(0.07f * s, 0.95f * s), -6f);
            glow = SpriteFactory.Create("StaffGlow", body, SpriteFactory.SoftCircle, new Color(heal.r, heal.g, heal.b, 0.6f), PartBase + 1, new Vector3(0.46f * s, 0.5f * s), 0.42f * s).transform;
            Part("StaffOrb", SpriteFactory.ShadedCircle, heal, 2, new Vector3(0.46f * s, 0.5f * s), 0.18f * s);
            AddFlash(Part("Robe", SpriteFactory.ShadedCircle, robe, 3, new Vector3(0, -0.06f * s), new Vector2(0.78f * s, 0.9f * s)));
            SpriteFactory.Create("Trim", body, SpriteFactory.RoundedSquare, trim, PartBase + 4, new Vector3(0.02f * s, -0.12f * s), new Vector2(0.08f * s, 0.6f * s));
            SpriteFactory.Create("Cross", body, SpriteFactory.RoundedSquare, heal, PartBase + 5, new Vector3(0.02f * s, -0.12f * s), new Vector2(0.24f * s, 0.07f * s));
            SpriteFactory.Create("Cross", body, SpriteFactory.RoundedSquare, heal, PartBase + 5, new Vector3(0.02f * s, -0.12f * s), new Vector2(0.07f * s, 0.24f * s));
            Part("Hood", SpriteFactory.ShadedCircle, Dark(robe, 0.15f), 6, new Vector3(0.04f * s, 0.32f * s), new Vector2(0.5f * s, 0.46f * s));
            SpriteFactory.Create("Face", body, SpriteFactory.Circle, new Color(0.08f, 0.06f, 0.1f), PartBase + 7, new Vector3(0.1f * s, 0.3f * s), new Vector2(0.3f * s, 0.28f * s));
            SpriteFactory.Create("Eye", body, SpriteFactory.Circle, heal, PartBase + 8, new Vector3(0.05f * s, 0.32f * s), 0.06f * s);
            SpriteFactory.Create("Eye", body, SpriteFactory.Circle, heal, PartBase + 8, new Vector3(0.17f * s, 0.32f * s), 0.06f * s);
            Part("HandFront", SpriteFactory.ShadedCircle, Light(robe, 0.2f), 8, new Vector3(0.4f * s, -0.02f * s), 0.14f * s);
        }

        void AddFlash(SpriteRenderer sr)
        {
            flashParts.Add(sr);
            flashColors.Add(sr.color);
        }

        /// <summary>Turns the drawing to face the walking direction (left or right).</summary>
        public void Face(Vector3 dir)
        {
            if (Mathf.Abs(dir.x) > 0.1f) facing = Mathf.Sign(dir.x);
        }

        public void Flash(bool on)
        {
            for (int i = 0; i < flashParts.Count; i++)
                flashParts[i].color = on ? Color.white : flashColors[i];
        }

        void Update()
        {
            float s = data.size;
            walkTime += Time.deltaTime * data.speed * speedScale * 9f;
            root.localScale = new Vector3(facing, 1f, 1f);

            if (flying)
            {
                // Hover up and down, flapping.
                float hover = Mathf.Sin(walkTime * 0.6f) * 0.06f * s;
                body.localPosition = new Vector3(0, 0.12f * s + hover, 0);
                shadow.transform.localScale = new Vector3(0.7f * s * (1f - hover), 0.3f * s, 1f);
            }
            else
            {
                float bob = Mathf.Abs(Mathf.Sin(walkTime)) * 0.05f * s;
                body.localPosition = new Vector3(0, bob, 0);
            }

            if (wingA != null)
            {
                float flap = Mathf.Sin(walkTime * (flying ? 2.2f : 4f)) * (flying ? 35f : 25f);
                wingA.localRotation = Quaternion.Euler(0, 0, flap);
                wingB.localRotation = Quaternion.Euler(0, 0, -flap);
            }
            if (glow != null)
                glow.localScale = Vector3.one * 0.42f * s * (1f + 0.15f * Mathf.Sin(Time.time * 5f));

            if (footA == null) return;
            if (legsSwing)
            {
                float swing = Mathf.Sin(walkTime * 1.5f) * 30f;
                footA.localRotation = Quaternion.Euler(0, 0, swing);
                footB.localRotation = Quaternion.Euler(0, 0, -swing);
            }
            else
            {
                float step = Mathf.Sin(walkTime) * 0.06f * s;
                float bob = body.localPosition.y;
                footA.localPosition = footAPos + new Vector3(0, Mathf.Max(0, step) - bob, 0);
                footB.localPosition = footBPos + new Vector3(0, Mathf.Max(0, -step) - bob, 0);
            }
        }
    }
}
