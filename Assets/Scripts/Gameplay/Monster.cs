using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MonsterAttackTD
{
    /// <summary>Walks the path waypoint to waypoint, takes damage, and pays gold or costs lives.</summary>
    public class Monster : MonoBehaviour
    {
        /// <summary>Every monster on the map, for towers to search.</summary>
        public static readonly List<Monster> Active = new List<Monster>();

        /// <summary>How far from the path's centre line monsters may walk, in tiles.</summary>
        const float MaxLaneOffset = 0.28f;
        /// <summary>Seconds a monster stays drawn on top after being hit, so its health bar is visible.</summary>
        const float HitHighlightTime = 0.6f;

        static int spawnCounter;

        public MonsterData Data { get; private set; }
        public float Health { get; private set; }
        public float MaxHealth { get; private set; }
        /// <summary>How far along the path this monster has walked, in tiles. Used by tower targeting.</summary>
        public float Distance { get; private set; }
        public bool IsAlive => !finished;
        /// <summary>Tiles left to the city along this monster's own route (fliers take a shortcut).</summary>
        public float Remaining => Mathf.Max(0f, routeLength - Distance);

        float routeLength;
        float healTimer;

        IReadOnlyList<Vector3> path;
        int nextPoint = 1;
        bool finished;
        Vector3 centre;        // position on the path's centre line
        float lane;            // sideways offset from the centre line, in tiles
        Vector3 sideOffset;    // current smoothed sideways offset
        Transform healthFill;
        SortingGroup sortingGroup;
        MonsterVisual visual;
        float hitFlash;
        float lastHitTime = -100f;
        float slowAmount;
        float slowUntil = -1f;
        SpriteRenderer slowRing;

        float burnDps, burnUntil = -1f;
        SpriteRenderer burnGlow;

        /// <summary>True while burning (Wizard fire).</summary>
        public bool IsBurning => Time.time < burnUntil;

        /// <summary>Sets the monster burning for 'dps' damage a second until 'seconds' from now. The hottest burn wins.</summary>
        public void ApplyBurn(float dps, float seconds)
        {
            if (!IsBurning || dps >= burnDps) burnDps = dps;
            burnUntil = Mathf.Max(burnUntil, Time.time + seconds);
        }

        /// <summary>True while a slow (e.g. Wizard water) is in effect.</summary>
        public bool IsSlowed => Time.time < slowUntil;
        public float CurrentSpeed => Data.speed * (IsSlowed ? 1f - slowAmount : 1f);

        /// <summary>Slows the monster by 'amount' (0.45 = 45% slower) for 'seconds'. The strongest slow wins.</summary>
        public void ApplySlow(float amount, float seconds)
        {
            if (!IsSlowed || amount >= slowAmount) slowAmount = amount;
            slowUntil = Mathf.Max(slowUntil, Time.time + seconds);
        }

        /// <summary>The wave's health multiplier this monster was spawned with.</summary>
        public float HealthMultiplier { get; private set; } = 1f;
        /// <summary>How many 'Split Into' monsters it breaks into when destroyed.</summary>
        public int SplitCount { get; set; }

        public void Init(MonsterData data, IReadOnlyList<Vector3> pathPoints, float healthMultiplier, float startOffset)
        {
            Data = data;
            path = pathPoints;
            HealthMultiplier = healthMultiplier;
            routeLength = 0f;
            for (int i = 1; i < pathPoints.Count; i++) routeLength += Vector3.Distance(pathPoints[i - 1], pathPoints[i]);
            MaxHealth = Health = data.health * healthMultiplier;
            Distance = startOffset;

            // Spread monsters across the path so fast ones don't hide exactly on top of slow ones.
            // A repeating pattern keeps neighbours apart; a little randomness keeps it natural.
            float[] lanes = { 0f, 0.7f, -0.7f, 0.35f, -0.35f, 1f, -1f };
            lane = (lanes[spawnCounter++ % lanes.Length] + Random.Range(-0.15f, 0.15f)) * MaxLaneOffset;

            Vector3 dir = path.Count > 1 ? (path[1] - path[0]).normalized : Vector3.right;
            centre = path[0] + dir * startOffset;
            // Starting part-way along the path (monsters that split off a bigger one): walk to that point.
            for (int i = 1; startOffset > 0f && i < path.Count; i++)
            {
                float seg = Vector3.Distance(path[i - 1], path[i]);
                dir = (path[i] - path[i - 1]).normalized;
                if (startOffset <= seg) { centre = path[i - 1] + dir * startOffset; nextPoint = i; break; }
                startOffset -= seg;
                centre = path[i];
                nextPoint = i + 1;
            }
            sideOffset = Perpendicular(dir) * lane;
            transform.position = centre + sideOffset;

            // Draw each monster as one unit, so a monster's health bar is never hidden behind another monster's body.
            sortingGroup = gameObject.AddComponent<SortingGroup>();
            sortingGroup.sortingOrder = SortOrder.Monster;

            visual = MonsterVisual.Create(transform, data);
            slowRing = SpriteFactory.Create("Slowed", transform, SpriteFactory.Circle, new Color(0.35f, 0.7f, 1f, 0.5f), 9,
                new Vector3(0, -0.3f * data.size), new Vector2(data.size * 1.2f, data.size * 0.45f));
            slowRing.enabled = false;
            burnGlow = SpriteFactory.Create("Burning", transform, SpriteFactory.SoftCircle, new Color(1f, 0.45f, 0.1f, 0.55f), 9,
                new Vector3(0, -0.1f * data.size), data.size * 1.3f);
            burnGlow.enabled = false;

            float barWidth = BarWidth;
            var barPos = new Vector3(0, data.size * 0.5f + 0.14f);
            SpriteFactory.Create("HealthBack", transform, SpriteFactory.Square, new Color(0, 0, 0, 0.7f), 10,
                barPos, new Vector2(barWidth + 0.04f, 0.11f));
            var fill = SpriteFactory.Create("HealthFill", transform, SpriteFactory.Square, new Color(0.3f, 0.9f, 0.3f), 11,
                barPos, new Vector2(barWidth, 0.07f));
            healthFill = fill.transform;
        }

        float BarWidth => Data.isBoss ? Mathf.Max(1f, Data.size * 1.2f) : Mathf.Max(0.5f, Data.size);

        void OnEnable() => Active.Add(this);
        void OnDisable() => Active.Remove(this);

        static Vector3 Perpendicular(Vector3 dir) => new Vector3(-dir.y, dir.x, 0f);

        void Update()
        {
            if (finished) return;

            float step = CurrentSpeed * Time.deltaTime;
            Vector3 dir = Vector3.right;
            while (step > 0f && nextPoint < path.Count)
            {
                Vector3 target = path[nextPoint];
                Vector3 to = target - centre;
                float d = to.magnitude;
                if (d < 1e-5f) { nextPoint++; continue; }
                dir = to / d;
                if (d <= step)
                {
                    centre = target;
                    step -= d;
                    Distance += d;
                    nextPoint++;
                }
                else
                {
                    centre += dir * step;
                    Distance += step;
                    step = 0f;
                }
            }

            // Ease the sideways offset round corners instead of jumping.
            Vector3 wanted = Perpendicular(dir) * lane;
            sideOffset = Vector3.MoveTowards(sideOffset, wanted, Data.speed * 1.5f * Time.deltaTime);
            transform.position = centre + sideOffset;
            visual.Face(dir);
            visual.SetSpeedScale(IsSlowed ? 1f - slowAmount : 1f);
            slowRing.enabled = IsSlowed;
            burnGlow.enabled = IsBurning;
            if (IsBurning)
            {
                burnGlow.transform.localScale = Vector3.one * Data.size * (1.2f + 0.15f * Mathf.Sin(Time.time * 18f));
                Burn(burnDps * Time.deltaTime);
                if (finished) return;
            }

            // Monsters further along draw on top; a monster that was just hit draws above everything.
            bool recentlyHit = Time.time - lastHitTime < HitHighlightTime;
            sortingGroup.sortingOrder = SortOrder.Monster + (recentlyHit ? 2000 : 0) + Mathf.Clamp(Mathf.RoundToInt(Distance * 20f), 0, 1999);

            if (hitFlash > 0f)
            {
                hitFlash -= Time.deltaTime;
                visual.Flash(hitFlash > 0f);
            }

            if (Data.healPerSecond > 0f) HealPulse();
            if (nextPoint >= path.Count) ReachCity();
        }

        public void TakeDamage(float amount)
        {
            if (finished) return;
            if (Data.armor > 0f) amount = Mathf.Max(amount * 0.25f, amount - Data.armor);
            TakeDamageRaw(amount);
        }

        void TakeDamageRaw(float amount)
        {
            if (finished) return;
            Health -= amount;
            hitFlash = 0.06f;
            lastHitTime = Time.time;
            if (Health <= 0f)
            {
                finished = true;
                if (SplitCount > 0 && Data.splitInto != null) GameManager.Instance.SplitMonster(this);
                GameManager.Instance.OnMonsterKilled(this);
                Effects.Burst(transform.position, Data.color, Data.size * 1.4f);
                Sfx.Play(Sound.MonsterDie);
                Destroy(gameObject);
                return;
            }
            UpdateBar();
        }

        /// <summary>Fire damage over time: armour doesn't stop it, and it doesn't flash the monster.</summary>
        void Burn(float amount)
        {
            if (finished || amount <= 0f) return;
            float before = Health;
            Health -= amount;
            lastHitTime = Time.time;
            if (Health <= 0f)
            {
                Health = before;
                TakeDamageRaw(before + 1f);
                return;
            }
            UpdateBar();
        }

        /// <summary>Restores health (Healers), never above the maximum.</summary>
        public void Heal(float amount)
        {
            if (finished || Health >= MaxHealth) return;
            Health = Mathf.Min(MaxHealth, Health + amount);
            UpdateBar();
        }

        void UpdateBar()
        {
            float t = Mathf.Clamp01(Health / MaxHealth);
            float fullWidth = BarWidth;
            healthFill.localScale = new Vector3(fullWidth * t, healthFill.localScale.y, 1f);
            healthFill.localPosition = new Vector3(-fullWidth * (1f - t) / 2f, healthFill.localPosition.y, 0f);
            healthFill.GetComponent<SpriteRenderer>().color = Color.Lerp(new Color(0.95f, 0.25f, 0.2f), new Color(0.3f, 0.9f, 0.3f), t);
        }

        /// <summary>Healers mend everything around them once a second, with a green ring.</summary>
        void HealPulse()
        {
            healTimer += Time.deltaTime;
            if (healTimer < 1f) return;
            healTimer -= 1f;
            bool healedAny = false;
            foreach (var m in Active)
            {
                if (m == null || !m.IsAlive) continue;
                if ((m.transform.position - transform.position).sqrMagnitude > Data.healRadius * Data.healRadius) continue;
                if (m.Health < m.MaxHealth) healedAny = true;
                m.Heal(MaxHealth * Data.healPerSecond);
            }
            HealRing.Create(transform.position, Data.healRadius, healedAny);
        }

        void ReachCity()
        {
            finished = true;
            GameManager.Instance.OnMonsterReachedCity(this);
            Destroy(gameObject);
        }
    }
}
