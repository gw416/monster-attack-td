using System.Collections.Generic;
using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>
    /// Draws a monster from simple shapes (or from MonsterData.sprite when one is set),
    /// with a walking animation and a hit flash. All sorting orders here are inside the
    /// monster's SortingGroup, so they only need to be in order relative to each other (0-9).
    /// </summary>
    public class MonsterVisual : MonoBehaviour
    {
        MonsterData data;
        Transform root;
        readonly List<SpriteRenderer> flashParts = new List<SpriteRenderer>();
        readonly List<Color> flashColors = new List<Color>();
        Transform footA, footB;
        Vector3 footAPos, footBPos;
        float facing = 1f;
        float walkTime;
        bool legsSwing;
        float speedScale = 1f;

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
            // Soft shadow under every monster.
            SpriteFactory.Create("Shadow", root, SpriteFactory.Circle, new Color(0, 0, 0, 0.25f), 0,
                new Vector3(0, -0.42f * s), new Vector2(0.95f * s, 0.3f * s));

            if (data.sprite != null)
            {
                var b = data.sprite.bounds.size;
                float scale = s / Mathf.Max(b.x, b.y, 0.01f);
                var sr = SpriteFactory.Create("Sprite", root, data.sprite, Color.white, 3, Vector3.zero, scale);
                AddFlash(sr);
                return;
            }

            switch (data.look)
            {
                case MonsterLook.Runner:
                case MonsterLook.Swarmling:
                    BuildRunner(s);
                    break;
                case MonsterLook.Golem:
                    BuildGolem(s);
                    break;
                case MonsterLook.King:
                    BuildKing(s);
                    break;
                default:
                    BuildGrunt(s);
                    break;
            }
        }

        void BuildGrunt(float s)
        {
            Color body = data.color;
            Color dark = Color.Lerp(body, Color.black, 0.55f);
            Color belly = Color.Lerp(body, Color.white, 0.35f);
            Color bone = new Color(0.95f, 0.9f, 0.78f);

            footA = SpriteFactory.Create("Foot", root, SpriteFactory.Circle, dark, 1, new Vector3(-0.2f * s, -0.38f * s), new Vector2(0.32f * s, 0.24f * s)).transform;
            footB = SpriteFactory.Create("Foot", root, SpriteFactory.Circle, dark, 1, new Vector3(0.2f * s, -0.38f * s), new Vector2(0.32f * s, 0.24f * s)).transform;
            footAPos = footA.localPosition;
            footBPos = footB.localPosition;

            var hornL = SpriteFactory.Create("Horn", root, SpriteFactory.Triangle, bone, 2, new Vector3(-0.24f * s, 0.38f * s), 0.32f * s);
            hornL.transform.localRotation = Quaternion.Euler(0, 0, 115f);
            var hornR = SpriteFactory.Create("Horn", root, SpriteFactory.Triangle, bone, 2, new Vector3(0.24f * s, 0.38f * s), 0.32f * s);
            hornR.transform.localRotation = Quaternion.Euler(0, 0, 65f);

            AddFlash(SpriteFactory.Create("Body", root, SpriteFactory.Circle, body, 3, Vector3.zero, s));
            SpriteFactory.Create("Belly", root, SpriteFactory.Circle, belly, 4, new Vector3(0.05f * s, -0.15f * s), new Vector2(0.55f * s, 0.45f * s));

            // Angry brow, eyes and a toothy mouth, looking the way it walks (+x).
            Eye(new Vector3(0.06f * s, 0.12f * s), 0.24f * s);
            Eye(new Vector3(0.3f * s, 0.12f * s), 0.24f * s);
            var brow = SpriteFactory.Create("Brow", root, SpriteFactory.Square, dark, 7, new Vector3(0.18f * s, 0.27f * s), new Vector2(0.42f * s, 0.07f * s));
            brow.transform.localRotation = Quaternion.Euler(0, 0, -10f);
            SpriteFactory.Create("Mouth", root, SpriteFactory.Square, dark, 5, new Vector3(0.22f * s, -0.12f * s), new Vector2(0.3f * s, 0.08f * s));
            var tooth = SpriteFactory.Create("Tooth", root, SpriteFactory.Triangle, bone, 6, new Vector3(0.14f * s, -0.1f * s), 0.1f * s);
            tooth.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            tooth = SpriteFactory.Create("Tooth", root, SpriteFactory.Triangle, bone, 6, new Vector3(0.3f * s, -0.1f * s), 0.1f * s);
            tooth.transform.localRotation = Quaternion.Euler(0, 0, 90f);
        }

        void BuildRunner(float s)
        {
            Color body = data.color;
            Color dark = Color.Lerp(body, Color.black, 0.55f);
            Color stripe = Color.Lerp(body, Color.black, 0.25f);

            legsSwing = true;
            footA = SpriteFactory.Create("Leg", root, SpriteFactory.Square, dark, 1, new Vector3(-0.12f * s, -0.42f * s), new Vector2(0.09f * s, 0.42f * s)).transform;
            footB = SpriteFactory.Create("Leg", root, SpriteFactory.Square, dark, 1, new Vector3(0.14f * s, -0.42f * s), new Vector2(0.09f * s, 0.42f * s)).transform;
            footAPos = footA.localPosition;
            footBPos = footB.localPosition;

            var tail = SpriteFactory.Create("Tail", root, SpriteFactory.Triangle, dark, 2, new Vector3(-0.62f * s, 0.08f * s), new Vector2(0.45f * s, 0.3f * s));
            tail.transform.localRotation = Quaternion.Euler(0, 0, 180f);
            for (int i = 0; i < 3; i++)
            {
                var spike = SpriteFactory.Create("Spike", root, SpriteFactory.Triangle, stripe, 2,
                    new Vector3((-0.32f + i * 0.24f) * s, 0.36f * s), 0.24f * s);
                spike.transform.localRotation = Quaternion.Euler(0, 0, 110f);
            }

            AddFlash(SpriteFactory.Create("Body", root, SpriteFactory.Circle, body, 3, Vector3.zero, new Vector2(1.25f * s, 0.85f * s)));
            SpriteFactory.Create("Stripe", root, SpriteFactory.Square, stripe, 4, new Vector3(-0.2f * s, 0.05f * s), new Vector2(0.1f * s, 0.6f * s));
            SpriteFactory.Create("Stripe", root, SpriteFactory.Square, stripe, 4, new Vector3(-0.02f * s, 0.05f * s), new Vector2(0.1f * s, 0.65f * s));

            // One big eye and a snout pointing forward.
            Eye(new Vector3(0.28f * s, 0.1f * s), 0.36f * s);
            SpriteFactory.Create("Snout", root, SpriteFactory.Triangle, dark, 5, new Vector3(0.64f * s, -0.08f * s), new Vector2(0.22f * s, 0.18f * s));
        }

        void BuildGolem(float s)
        {
            Color stone = data.color;
            Color dark = Color.Lerp(stone, Color.black, 0.45f);
            Color light = Color.Lerp(stone, Color.white, 0.2f);
            Color moss = new Color(0.35f, 0.55f, 0.25f);
            Color glow = new Color(0.4f, 0.95f, 1f);

            // Stubby legs, then a blocky body of stacked stones with big fists.
            footA = SpriteFactory.Create("Leg", root, SpriteFactory.Square, dark, 1, new Vector3(-0.2f * s, -0.4f * s), new Vector2(0.24f * s, 0.2f * s)).transform;
            footB = SpriteFactory.Create("Leg", root, SpriteFactory.Square, dark, 1, new Vector3(0.2f * s, -0.4f * s), new Vector2(0.24f * s, 0.2f * s)).transform;
            footAPos = footA.localPosition;
            footBPos = footB.localPosition;

            SpriteFactory.Create("FistBack", root, SpriteFactory.Square, dark, 2, new Vector3(-0.5f * s, -0.05f * s), 0.3f * s).transform.localRotation = Quaternion.Euler(0, 0, 12f);
            AddFlash(SpriteFactory.Create("Body", root, SpriteFactory.Square, stone, 3, new Vector3(0, -0.02f * s), new Vector2(0.78f * s, 0.7f * s)));
            SpriteFactory.Create("Chest", root, SpriteFactory.Square, light, 4, new Vector3(-0.05f * s, -0.08f * s), new Vector2(0.4f * s, 0.32f * s)).transform.localRotation = Quaternion.Euler(0, 0, 6f);
            SpriteFactory.Create("Crack", root, SpriteFactory.Square, dark, 5, new Vector3(-0.15f * s, -0.12f * s), new Vector2(0.05f * s, 0.28f * s)).transform.localRotation = Quaternion.Euler(0, 0, -25f);
            SpriteFactory.Create("Moss", root, SpriteFactory.Circle, moss, 5, new Vector3(-0.22f * s, 0.3f * s), new Vector2(0.3f * s, 0.12f * s));
            AddFlash(SpriteFactory.Create("Head", root, SpriteFactory.Square, stone, 4, new Vector3(0.12f * s, 0.38f * s), new Vector2(0.42f * s, 0.3f * s)));
            SpriteFactory.Create("Brow", root, SpriteFactory.Square, dark, 5, new Vector3(0.16f * s, 0.45f * s), new Vector2(0.4f * s, 0.06f * s));
            SpriteFactory.Create("EyeGlow", root, SpriteFactory.Circle, new Color(glow.r, glow.g, glow.b, 0.4f), 6, new Vector3(0.22f * s, 0.37f * s), new Vector2(0.32f * s, 0.16f * s));
            SpriteFactory.Create("Eye", root, SpriteFactory.Circle, glow, 7, new Vector3(0.14f * s, 0.37f * s), 0.08f * s);
            SpriteFactory.Create("Eye", root, SpriteFactory.Circle, glow, 7, new Vector3(0.3f * s, 0.37f * s), 0.08f * s);
            AddFlash(SpriteFactory.Create("Fist", root, SpriteFactory.Square, stone, 6, new Vector3(0.48f * s, -0.12f * s), 0.32f * s));
            SpriteFactory.Create("Knuckle", root, SpriteFactory.Square, dark, 7, new Vector3(0.6f * s, -0.12f * s), new Vector2(0.06f * s, 0.3f * s));
        }

        void BuildKing(float s)
        {
            Color body = data.color;
            Color dark = Color.Lerp(body, Color.black, 0.5f);
            Color belly = Color.Lerp(body, Color.white, 0.25f);
            Color gold = new Color(1f, 0.82f, 0.25f);
            Color cape = new Color(0.55f, 0.08f, 0.12f);

            footA = SpriteFactory.Create("Foot", root, SpriteFactory.Circle, dark, 1, new Vector3(-0.22f * s, -0.4f * s), new Vector2(0.3f * s, 0.2f * s)).transform;
            footB = SpriteFactory.Create("Foot", root, SpriteFactory.Circle, dark, 1, new Vector3(0.22f * s, -0.4f * s), new Vector2(0.3f * s, 0.2f * s)).transform;
            footAPos = footA.localPosition;
            footBPos = footB.localPosition;

            // Cape behind, big horned body, crown on top, glowing red eyes and fangs.
            SpriteFactory.Create("Cape", root, SpriteFactory.Circle, cape, 1, new Vector3(-0.12f * s, -0.05f * s), new Vector2(0.95f * s, 0.9f * s));
            var hornL = SpriteFactory.Create("Horn", root, SpriteFactory.Triangle, new Color(0.2f, 0.15f, 0.15f), 2, new Vector3(-0.3f * s, 0.38f * s), new Vector2(0.4f * s, 0.2f * s));
            hornL.transform.localRotation = Quaternion.Euler(0, 0, 140f);
            var hornR = SpriteFactory.Create("Horn", root, SpriteFactory.Triangle, new Color(0.2f, 0.15f, 0.15f), 2, new Vector3(0.3f * s, 0.38f * s), new Vector2(0.4f * s, 0.2f * s));
            hornR.transform.localRotation = Quaternion.Euler(0, 0, 40f);
            AddFlash(SpriteFactory.Create("Body", root, SpriteFactory.Circle, body, 3, Vector3.zero, new Vector2(0.9f * s, 0.85f * s)));
            SpriteFactory.Create("Belly", root, SpriteFactory.Circle, belly, 4, new Vector3(0.04f * s, -0.15f * s), new Vector2(0.5f * s, 0.4f * s));
            SpriteFactory.Create("CrownBand", root, SpriteFactory.Square, gold, 6, new Vector3(0, 0.4f * s), new Vector2(0.42f * s, 0.1f * s));
            for (int i = -1; i <= 1; i++)
            {
                var spike = SpriteFactory.Create("CrownSpike", root, SpriteFactory.Triangle, gold, 6, new Vector3(i * 0.15f * s, 0.5f * s), new Vector2(0.16f * s, 0.12f * s));
                spike.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            }
            SpriteFactory.Create("Jewel", root, SpriteFactory.Circle, new Color(0.3f, 0.9f, 0.5f), 7, new Vector3(0, 0.4f * s), 0.07f * s);
            SpriteFactory.Create("EyeGlow", root, SpriteFactory.Circle, new Color(1f, 0.2f, 0.1f, 0.4f), 5, new Vector3(0.2f * s, 0.14f * s), new Vector2(0.4f * s, 0.18f * s));
            SpriteFactory.Create("Eye", root, SpriteFactory.Circle, new Color(1f, 0.3f, 0.15f), 6, new Vector3(0.1f * s, 0.14f * s), 0.1f * s);
            SpriteFactory.Create("Eye", root, SpriteFactory.Circle, new Color(1f, 0.3f, 0.15f), 6, new Vector3(0.3f * s, 0.14f * s), 0.1f * s);
            SpriteFactory.Create("Mouth", root, SpriteFactory.Square, dark, 5, new Vector3(0.2f * s, -0.08f * s), new Vector2(0.32f * s, 0.07f * s));
            for (int i = 0; i < 2; i++)
            {
                var fang = SpriteFactory.Create("Fang", root, SpriteFactory.Triangle, Color.white, 6, new Vector3((0.1f + i * 0.2f) * s, -0.13f * s), 0.09f * s);
                fang.transform.localRotation = Quaternion.Euler(0, 0, -90f);
            }
        }

        void Eye(Vector3 pos, float size)
        {
            SpriteFactory.Create("Eye", root, SpriteFactory.Circle, Color.white, 5, pos, size);
            SpriteFactory.Create("Pupil", root, SpriteFactory.Circle, new Color(0.08f, 0.05f, 0.05f), 6, pos + new Vector3(size * 0.18f, 0f), size * 0.5f);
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
            float bob = Mathf.Abs(Mathf.Sin(walkTime)) * 0.05f * s;
            root.localPosition = new Vector3(0, bob, 0);
            root.localScale = new Vector3(facing, 1f, 1f);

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
                footA.localPosition = footAPos + new Vector3(0, Mathf.Max(0, step) - bob, 0);
                footB.localPosition = footBPos + new Vector3(0, Mathf.Max(0, -step) - bob, 0);
            }
        }
    }
}
