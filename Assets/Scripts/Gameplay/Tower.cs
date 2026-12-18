using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>Finds the monster furthest along the path within range and fires at it.</summary>
    public class Tower : MonoBehaviour
    {
        public TowerData Data { get; private set; }
        public Vector2Int Cell { get; private set; }
        /// <summary>Gold spent on this tower so far (used for the sell refund).</summary>
        public int GoldSpent { get; private set; }

        Transform barrel;
        float cooldown;

        public void Init(TowerData data, Vector2Int cell, int goldSpent)
        {
            Data = data;
            Cell = cell;
            GoldSpent = goldSpent;
            name = data.displayName;

            SpriteFactory.Create("Base", transform, SpriteFactory.Square, data.baseColor, SortOrder.Tower, Vector3.zero, 0.8f);
            barrel = new GameObject("Barrel").transform;
            barrel.SetParent(transform, false);
            SpriteFactory.Create("BarrelShape", barrel, SpriteFactory.Square, data.baseColor * 0.6f + new Color(0, 0, 0, 0.4f),
                SortOrder.Tower + 1, new Vector3(0.25f, 0f), new Vector2(0.45f, 0.16f));
            SpriteFactory.Create("Top", transform, SpriteFactory.Circle, data.topColor, SortOrder.Tower + 2, Vector3.zero, 0.5f);
        }

        void Update()
        {
            cooldown -= Time.deltaTime;
            var target = FindTarget();
            if (target == null) return;

            Vector3 dir = target.transform.position - transform.position;
            barrel.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

            if (cooldown > 0f) return;
            Fire(target);
            cooldown = 1f / Data.fireRate;
        }

        Monster FindTarget()
        {
            Monster best = null;
            float bestDistance = float.MinValue;
            float rangeSq = Data.range * Data.range;
            Vector3 pos = transform.position;
            foreach (var m in Monster.Active)
            {
                if (!m.IsAlive) continue;
                if ((m.transform.position - pos).sqrMagnitude > rangeSq) continue;
                if (m.Distance > bestDistance)
                {
                    bestDistance = m.Distance;
                    best = m;
                }
            }
            return best;
        }

        void Fire(Monster target)
        {
            var go = new GameObject($"{Data.displayName} shot");
            go.AddComponent<Projectile>().Init(Data, transform.position, target);
        }
    }
}
