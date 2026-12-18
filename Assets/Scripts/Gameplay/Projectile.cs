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
        float damage;

        public void Init(TowerData towerData, float shotDamage, Vector3 start, Monster targetMonster)
        {
            data = towerData;
            damage = shotDamage;
            target = targetMonster;
            aimPoint = target.transform.position;
            transform.position = start;
            if (data.look == TowerLook.Archer)
            {
                // An arrow: shaft plus a small head, pointing along its flight.
                SpriteFactory.Create("Shaft", transform, SpriteFactory.Square, data.projectileColor, SortOrder.Projectile,
                    new Vector3(-0.08f, 0), new Vector2(0.3f, 0.035f));
                SpriteFactory.Create("Head", transform, SpriteFactory.Triangle, new Color(0.75f, 0.78f, 0.82f), SortOrder.Projectile,
                    new Vector3(0.09f, 0), 0.09f);
            }
            else
            {
                SpriteFactory.Create("Shape", transform, SpriteFactory.Circle, data.projectileColor, SortOrder.Projectile,
                    Vector3.zero, data.projectileSize);
            }
            Point(aimPoint - start);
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
            Point(to);
        }

        void Point(Vector3 dir)
        {
            if (dir.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }

        void Hit()
        {
            if (data.splashRadius > 0f)
            {
                float rSq = data.splashRadius * data.splashRadius;
                foreach (var m in Monster.Active.ToArray())
                {
                    if (m.IsAlive && (m.transform.position - aimPoint).sqrMagnitude <= rSq)
                        m.TakeDamage(damage);
                }
                Effects.Burst(aimPoint, new Color(1f, 0.6f, 0.2f, 0.8f), data.splashRadius * 2f);
                Sfx.Play(Sound.Explosion);
            }
            else if (target != null && target.IsAlive)
            {
                target.TakeDamage(damage);
                Sfx.Play(Sound.Hit);
            }
            Destroy(gameObject);
        }
    }
}
