using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>The monster cave where the path starts: a dark opening with a pulsing glow.</summary>
    public class SpawnLandmark : MonoBehaviour
    {
        SpriteRenderer glow;
        Color glowColor = new Color(0.75f, 0.2f, 0.9f, 0.55f);
        float t;

        public static SpawnLandmark Create(Transform parent, Vector3 position)
        {
            var go = new GameObject("Spawn Cave");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var s = go.AddComponent<SpawnLandmark>();
            s.Build();
            return s;
        }

        void Build()
        {
            var root = transform;
            const int o = SortOrder.Decor;
            Color rock = new Color(0.38f, 0.35f, 0.34f);
            Color rockDark = new Color(0.24f, 0.22f, 0.22f);

            // Rocky mound with a dark mouth facing the path (+x).
            SpriteFactory.Create("Mound", root, SpriteFactory.Circle, rockDark, o, new Vector3(-0.1f, 0), new Vector2(1.5f, 1.6f));
            SpriteFactory.Create("Mound", root, SpriteFactory.Circle, rock, o, new Vector3(-0.15f, 0.05f), new Vector2(1.3f, 1.4f));
            SpriteFactory.Create("Boulder", root, SpriteFactory.Circle, rockDark, o + 1, new Vector3(-0.35f, 0.55f), 0.45f);
            SpriteFactory.Create("Boulder", root, SpriteFactory.Circle, rock, o + 1, new Vector3(-0.5f, -0.5f), 0.4f);
            glow = SpriteFactory.Create("Glow", root, SpriteFactory.Circle, glowColor, o + 1, new Vector3(0.15f, 0), new Vector2(1.0f, 1.05f));
            SpriteFactory.Create("Mouth", root, SpriteFactory.Circle, new Color(0.08f, 0.02f, 0.1f), o + 2, new Vector3(0.18f, 0), new Vector2(0.75f, 0.85f));
            // Glowing eyes in the dark.
            SpriteFactory.Create("Eye", root, SpriteFactory.Circle, new Color(1f, 0.85f, 0.2f), o + 3, new Vector3(0.08f, 0.08f), 0.09f);
            SpriteFactory.Create("Eye", root, SpriteFactory.Circle, new Color(1f, 0.85f, 0.2f), o + 3, new Vector3(0.26f, 0.08f), 0.09f);
            ArtPolish.Apply(root, o, 0.03f);
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3f);
            glow.color = new Color(glowColor.r, glowColor.g, glowColor.b, glowColor.a * (0.5f + 0.5f * pulse));
            glow.transform.localScale = new Vector3(1f, 1.05f, 1f) * (0.95f + 0.1f * pulse);
        }
    }

    /// <summary>The city at the end of the path: a small castle that shakes and flashes red when monsters get in.</summary>
    public class CityLandmark : MonoBehaviour
    {
        Transform body;
        SpriteRenderer damage;
        float hurt;

        public static CityLandmark Create(Transform parent, Vector3 position)
        {
            var go = new GameObject("City");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var c = go.AddComponent<CityLandmark>();
            c.Build();
            return c;
        }

        void Build()
        {
            body = new GameObject("Castle").transform;
            body.SetParent(transform, false);
            const int o = SortOrder.Tower;
            Color wall = new Color(0.78f, 0.76f, 0.7f);
            Color wallDark = new Color(0.5f, 0.48f, 0.44f);
            Color roof = new Color(0.23f, 0.36f, 0.66f);
            Color roofDark = new Color(0.15f, 0.24f, 0.46f);

            SpriteFactory.Create("Shadow", body, SpriteFactory.SoftCircle, new Color(0, 0, 0, 0.45f), o, new Vector3(0.1f, -0.12f), 1.9f);
            SpriteFactory.Create("Walls", body, SpriteFactory.Square, wallDark, o + 1, Vector3.zero, 1.36f);
            SpriteFactory.Create("Courtyard", body, SpriteFactory.Square, wall, o + 1, Vector3.zero, 1.16f);

            // Corner towers with blue roofs.
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(i % 2 == 0 ? -0.62f : 0.62f, i < 2 ? -0.62f : 0.62f);
                SpriteFactory.Create("Tower", body, SpriteFactory.Circle, wallDark, o + 2, p, 0.5f);
                SpriteFactory.Create("Roof", body, SpriteFactory.Circle, roof, o + 3, p, 0.38f);
                SpriteFactory.Create("RoofTip", body, SpriteFactory.Circle, roofDark, o + 4, p, 0.12f);
            }

            // Keep in the middle with a flag.
            SpriteFactory.Create("Keep", body, SpriteFactory.Square, wallDark, o + 2, new Vector3(0.1f, 0), 0.62f);
            SpriteFactory.Create("KeepRoof", body, SpriteFactory.Square, roof, o + 3, new Vector3(0.1f, 0), 0.5f);
            SpriteFactory.Create("KeepRidge", body, SpriteFactory.Square, roofDark, o + 4, new Vector3(0.1f, 0), new Vector2(0.5f, 0.06f));
            SpriteFactory.Create("Pole", body, SpriteFactory.Square, new Color(0.3f, 0.2f, 0.1f), o + 5, new Vector3(0.1f, 0.35f), new Vector2(0.04f, 0.4f));
            SpriteFactory.Create("Flag", body, SpriteFactory.Triangle, new Color(0.9f, 0.2f, 0.2f), o + 5, new Vector3(0.22f, 0.48f), new Vector2(0.24f, 0.16f));

            // Gate facing the path (-x).
            SpriteFactory.Create("Gate", body, SpriteFactory.Square, new Color(0.25f, 0.16f, 0.08f), o + 3, new Vector3(-0.64f, 0), new Vector2(0.16f, 0.42f));
            SpriteFactory.Create("GateArch", body, SpriteFactory.Circle, new Color(0.25f, 0.16f, 0.08f), o + 3, new Vector3(-0.64f, 0.18f), new Vector2(0.16f, 0.2f));

            damage = SpriteFactory.Create("Damage", body, SpriteFactory.RoundedSquare, new Color(1f, 0.1f, 0.1f, 0f), o + 6, Vector3.zero, 1.4f);
            ArtPolish.Apply(body, o, 0.03f);
        }

        /// <summary>Shake and flash red: a monster got into the city.</summary>
        public void Hit() { hurt = 1f; healed = 0f; }

        float healed;

        /// <summary>A green glow and sparkle when the player repairs the city.</summary>
        public void Repair()
        {
            healed = 1f;
            hurt = 0f;
            Effects.Burst(transform.position, new Color(0.4f, 1f, 0.45f), 2.2f);
        }

        void Update()
        {
            if (healed > 0f)
            {
                healed = Mathf.Max(0f, healed - Time.unscaledDeltaTime * 1.2f);
                damage.color = new Color(0.3f, 1f, 0.4f, 0.45f * healed);
                return;
            }
            if (hurt <= 0f) return;
            hurt = Mathf.Max(0f, hurt - Time.unscaledDeltaTime * 2.5f);
            body.localPosition = hurt > 0f ? (Vector3)(Random.insideUnitCircle * 0.06f * hurt) : Vector3.zero;
            damage.color = new Color(1f, 0.1f, 0.1f, 0.5f * hurt);
        }
    }
}
