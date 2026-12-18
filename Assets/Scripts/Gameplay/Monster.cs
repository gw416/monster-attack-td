using System.Collections.Generic;
using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>Walks the path waypoint to waypoint, takes damage, and pays gold or costs lives.</summary>
    public class Monster : MonoBehaviour
    {
        /// <summary>Every monster on the map, for towers to search.</summary>
        public static readonly List<Monster> Active = new List<Monster>();

        public MonsterData Data { get; private set; }
        public float Health { get; private set; }
        public float MaxHealth { get; private set; }
        /// <summary>How far along the path this monster has walked, in tiles. Towers target the highest.</summary>
        public float Distance { get; private set; }
        public bool IsAlive => !finished;

        IReadOnlyList<Vector3> path;
        int nextPoint = 1;
        bool finished;
        Transform healthFill;
        SpriteRenderer body;
        float hitFlash;

        public void Init(MonsterData data, IReadOnlyList<Vector3> pathPoints, float healthMultiplier, float startOffset)
        {
            Data = data;
            path = pathPoints;
            MaxHealth = Health = data.health * healthMultiplier;
            Distance = startOffset;

            // Start a little behind the first waypoint (packs spawn staggered).
            Vector3 dir = path.Count > 1 ? (path[1] - path[0]).normalized : Vector3.right;
            transform.position = path[0] + dir * startOffset;

            body = SpriteFactory.Create("Body", transform, SpriteFactory.Circle, data.color, SortOrder.Monster, Vector3.zero, data.size);
            SpriteFactory.Create("Eye", transform, SpriteFactory.Circle, Color.white, SortOrder.Monster + 1,
                new Vector3(data.size * 0.18f, data.size * 0.12f), data.size * 0.3f);

            float barWidth = Mathf.Max(0.5f, data.size);
            var barPos = new Vector3(0, data.size * 0.5f + 0.12f);
            SpriteFactory.Create("HealthBack", transform, SpriteFactory.Square, new Color(0, 0, 0, 0.6f), SortOrder.HealthBar,
                barPos, new Vector2(barWidth, 0.08f));
            var fill = SpriteFactory.Create("HealthFill", transform, SpriteFactory.Square, new Color(0.3f, 0.9f, 0.3f), SortOrder.HealthBar + 1,
                barPos, new Vector2(barWidth, 0.08f));
            healthFill = fill.transform;
        }

        void OnEnable() => Active.Add(this);
        void OnDisable() => Active.Remove(this);

        void Update()
        {
            if (finished) return;

            float step = Data.speed * Time.deltaTime;
            Vector3 pos = transform.position;
            while (step > 0f && nextPoint < path.Count)
            {
                Vector3 target = path[nextPoint];
                Vector3 to = target - pos;
                float d = to.magnitude;
                if (d <= step)
                {
                    pos = target;
                    step -= d;
                    Distance += d;
                    nextPoint++;
                }
                else
                {
                    pos += to / d * step;
                    Distance += step;
                    step = 0f;
                }
            }
            transform.position = pos;

            if (hitFlash > 0f)
            {
                hitFlash -= Time.deltaTime;
                body.color = hitFlash > 0f ? Color.white : Data.color;
            }

            if (nextPoint >= path.Count) ReachCity();
        }

        public void TakeDamage(float amount)
        {
            if (finished) return;
            Health -= amount;
            hitFlash = 0.06f;
            if (Health <= 0f)
            {
                finished = true;
                GameManager.Instance.OnMonsterKilled(this);
                Effects.Burst(transform.position, Data.color, Data.size * 1.4f);
                Destroy(gameObject);
                return;
            }
            float t = Mathf.Clamp01(Health / MaxHealth);
            var s = healthFill.localScale;
            float fullWidth = Mathf.Max(0.5f, Data.size);
            healthFill.localScale = new Vector3(fullWidth * t, s.y, 1f);
            healthFill.localPosition = new Vector3(-fullWidth * (1f - t) / 2f, healthFill.localPosition.y, 0f);
        }

        void ReachCity()
        {
            finished = true;
            GameManager.Instance.OnMonsterReachedCity(this);
            Destroy(gameObject);
        }
    }
}
