using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>
    /// Flies to its target and deals damage. If the target dies on the way, it carries on
    /// to where the target was (so cannon shots still splash).
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        TowerData data;
        Monster target;
        Vector3 aimPoint;

        public void Init(TowerData towerData, Vector3 start, Monster targetMonster)
        {
            data = towerData;
            target = targetMonster;
            aimPoint = target.transform.position;
            transform.position = start;
            SpriteFactory.Create("Shape", transform, SpriteFactory.Circle, data.projectileColor, SortOrder.Projectile,
                Vector3.zero, data.projectileSize);
        }

        void Update()
        {
            if (target != null && target.IsAlive) aimPoint = target.transform.position;

            float step = data.projectileSpeed * Time.deltaTime;
            Vector3 to = aimPoint - transform.position;
            if (to.magnitude <= step)
            {
                transform.position = aimPoint;
                Hit();
                return;
            }
            transform.position += to.normalized * step;
        }

        void Hit()
        {
            if (data.splashRadius > 0f)
            {
                float rSq = data.splashRadius * data.splashRadius;
                foreach (var m in Monster.Active.ToArray())
                {
                    if (m.IsAlive && (m.transform.position - aimPoint).sqrMagnitude <= rSq)
                        m.TakeDamage(data.damage);
                }
                Effects.Burst(aimPoint, new Color(1f, 0.6f, 0.2f, 0.8f), data.splashRadius * 2f);
            }
            else if (target != null && target.IsAlive)
            {
                target.TakeDamage(data.damage);
            }
            Destroy(gameObject);
        }
    }
}
