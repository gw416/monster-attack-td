using System.Collections.Generic;
using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>A jagged lightning streak between two points that fades out quickly. Visual only.</summary>
    public class LightningBolt : MonoBehaviour
    {
        const float Life = 0.22f;
        readonly List<SpriteRenderer> parts = new List<SpriteRenderer>();
        float t;

        public static void Create(Vector3 from, Vector3 to, float width)
        {
            var bolt = new GameObject("Lightning").AddComponent<LightningBolt>();
            bolt.Build(from, to, width);
        }

        void Build(Vector3 from, Vector3 to, float width)
        {
            // A few zig-zag segments with a soft glow under a bright core.
            const int segments = 5;
            Vector3 dir = to - from;
            Vector3 side = new Vector3(-dir.y, dir.x).normalized;
            var pts = new List<Vector3> { from };
            for (int i = 1; i < segments; i++)
                pts.Add(Vector3.Lerp(from, to, i / (float)segments) + side * Random.Range(-0.18f, 0.18f));
            pts.Add(to);

            for (int i = 0; i + 1 < pts.Count; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1];
                Vector3 mid = (a + b) / 2f;
                float len = Vector3.Distance(a, b);
                float angle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
                var glow = SpriteFactory.Create("Glow", transform, SpriteFactory.Square, new Color(1f, 0.9f, 0.3f, 0.35f), SortOrder.Effect, mid, new Vector2(len + 0.05f, 0.16f * width));
                var core = SpriteFactory.Create("Core", transform, SpriteFactory.Square, new Color(1f, 1f, 0.85f, 1f), SortOrder.Effect + 1, mid, new Vector2(len + 0.02f, 0.05f * width));
                glow.transform.rotation = core.transform.rotation = Quaternion.Euler(0, 0, angle);
                parts.Add(glow);
                parts.Add(core);
            }
            Effects.Burst(to, new Color(1f, 0.95f, 0.4f, 0.8f), 0.5f);
        }

        void Update()
        {
            t += Time.deltaTime / Life;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            foreach (var p in parts)
            {
                var c = p.color;
                p.color = new Color(c.r, c.g, c.b, Mathf.Min(c.a, 1f - t));
            }
        }
    }

    /// <summary>
    /// A pool of water left by the Wizard's water magic. Monsters inside it are slowed, and stay slowed
    /// for a moment after they leave. It dries up after a few seconds.
    /// </summary>
    public class WaterPuddle : MonoBehaviour
    {
        float radius, life, slow, linger, age;
        SpriteRenderer pool, shine;

        public static WaterPuddle Create(Vector3 position, float radius, float seconds, float slow, float linger)
        {
            var go = new GameObject("Water Puddle");
            go.transform.position = position;
            var p = go.AddComponent<WaterPuddle>();
            p.radius = radius;
            p.life = seconds;
            p.slow = slow;
            p.linger = linger;
            p.pool = SpriteFactory.Create("Pool", go.transform, SpriteFactory.Circle, new Color(0.25f, 0.55f, 1f, 0.45f), SortOrder.Path + 1, Vector3.zero, radius * 2f);
            p.shine = SpriteFactory.Create("Shine", go.transform, SpriteFactory.Circle, new Color(0.8f, 0.92f, 1f, 0.35f), SortOrder.Path + 1,
                new Vector3(-radius * 0.25f, radius * 0.2f), new Vector2(radius * 0.7f, radius * 0.35f));
            Sfx.Play(Sound.Splash);
            return p;
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= life)
            {
                Destroy(gameObject);
                return;
            }

            float rSq = radius * radius;
            foreach (var m in Monster.Active)
                if (m.IsAlive && (m.transform.position - transform.position).sqrMagnitude <= rSq)
                    m.ApplySlow(slow, linger);

            // Ripple a little, and fade out over the last second.
            float fade = Mathf.Clamp01(life - age);
            float wobble = 1f + 0.04f * Mathf.Sin(age * 6f);
            pool.transform.localScale = Vector3.one * radius * 2f * wobble;
            pool.color = new Color(0.25f, 0.55f, 1f, 0.45f * fade);
            shine.color = new Color(0.8f, 0.92f, 1f, 0.35f * fade);
        }
    }

    /// <summary>A green ring that grows out from a Healer as it heals.</summary>
    public class HealRing : MonoBehaviour
    {
        SpriteRenderer ring;
        float radius, age;
        const float Life = 0.6f;

        public static void Create(Vector3 pos, float radius, bool strong)
        {
            var go = new GameObject("Heal Ring");
            go.transform.position = pos;
            var h = go.AddComponent<HealRing>();
            h.radius = radius;
            h.ring = SpriteFactory.Create("Ring", go.transform, SpriteFactory.Ring, new Color(0.4f, 1f, 0.5f, strong ? 0.7f : 0.35f), SortOrder.Effect, Vector3.zero, 0.2f);
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / Life);
            ring.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, radius * 2f, t);
            var c = ring.color;
            c.a = (1f - t) * 0.7f;
            ring.color = c;
            if (age >= Life) Destroy(gameObject);
        }
    }

    /// <summary>A patch of fire left by a Fire Wizard. Monsters that cross it keep burning for a while after.</summary>
    public class FirePatch : MonoBehaviour
    {
        float radius, life, dps, burnSeconds, age;
        SpriteRenderer scorch, flames, core;

        public static FirePatch Create(Vector3 position, float radius, float seconds, float dps, float burnSeconds)
        {
            var go = new GameObject("Fire Patch");
            go.transform.position = position;
            var p = go.AddComponent<FirePatch>();
            p.radius = radius;
            p.life = seconds;
            p.dps = dps;
            p.burnSeconds = burnSeconds;
            p.scorch = SpriteFactory.Create("Scorch", go.transform, SpriteFactory.SoftCircle, new Color(0.15f, 0.05f, 0f, 0.5f), SortOrder.Path + 1, Vector3.zero, radius * 2.2f);
            p.flames = SpriteFactory.Create("Flames", go.transform, SpriteFactory.SoftCircle, new Color(1f, 0.4f, 0.05f, 0.6f), SortOrder.Path + 1, Vector3.zero, radius * 2f);
            p.core = SpriteFactory.Create("Core", go.transform, SpriteFactory.SoftCircle, new Color(1f, 0.85f, 0.3f, 0.6f), SortOrder.Path + 1, Vector3.zero, radius * 1.1f);
            Sfx.Play(Sound.FireCast);
            return p;
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= life)
            {
                Destroy(gameObject);
                return;
            }
            float rSq = radius * radius;
            foreach (var m in Monster.Active)
                if (m.IsAlive && (m.transform.position - transform.position).sqrMagnitude <= rSq)
                    m.ApplyBurn(dps, burnSeconds);

            // Flicker, and fade over the last half second.
            float fade = Mathf.Clamp01((life - age) * 2f);
            float flicker = 1f + 0.08f * Mathf.Sin(age * 23f) + 0.05f * Mathf.Sin(age * 37f);
            flames.transform.localScale = Vector3.one * radius * 2f * flicker;
            core.transform.localScale = Vector3.one * radius * 1.1f * (2f - flicker);
            flames.color = new Color(1f, 0.4f, 0.05f, 0.6f * fade);
            core.color = new Color(1f, 0.85f, 0.3f, 0.6f * fade);
            scorch.color = new Color(0.15f, 0.05f, 0f, 0.5f * fade);
        }
    }
}
