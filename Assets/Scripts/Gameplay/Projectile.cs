using System;
using System.Collections.Generic;
using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>
    /// A tower's shot. Normal shots fly to their target and deal damage; if the target dies on the way,
    /// they carry on to where it was (so cannon shots still splash). Piercing shots (Trebuchet) fly in a
    /// straight line to the end of their range and hit every monster they pass.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        TowerData data;
        Monster target;
        Vector3 aimPoint;
        float damage;
        MagicElement element;

        // Piercing shots
        bool pierce;
        Vector3 direction;
        float distanceLeft;
        readonly HashSet<Monster> alreadyHit = new HashSet<Monster>();
        Transform spinner;

        /// <summary>Called where the shot lands (used by the Wizard's water puddles).</summary>
        public Action<Vector3> OnImpact;

        public void Init(TowerData towerData, float shotDamage, Vector3 start, Monster targetMonster, MagicElement magic = MagicElement.None)
        {
            data = towerData;
            damage = shotDamage;
            element = magic;
            target = targetMonster;
            aimPoint = target.transform.position;
            transform.position = start;
            BuildLook();
            Point(aimPoint - start);
        }

        public void InitPierce(TowerData towerData, float shotDamage, Vector3 start, Vector3 toward, float maxDistance)
        {
            data = towerData;
            damage = shotDamage;
            pierce = true;
            transform.position = start;
            direction = (toward - start).normalized;
            if (direction.sqrMagnitude < 0.01f) direction = Vector3.right;
            distanceLeft = maxDistance;
            BuildLook();
        }

        void BuildLook()
        {
            if (data.hasElements)
            {
                Color c = ElementColors.Of(element);
                SpriteFactory.Create("Glow", transform, SpriteFactory.Circle, new Color(c.r, c.g, c.b, 0.35f), SortOrder.Projectile, Vector3.zero, data.projectileSize * 2.2f);
                SpriteFactory.Create("Core", transform, SpriteFactory.Circle, Color.Lerp(c, Color.white, 0.5f), SortOrder.Projectile + 1, Vector3.zero, data.projectileSize);
                if (element == MagicElement.Fire)
                    SpriteFactory.Create("Tail", transform, SpriteFactory.Triangle, new Color(1f, 0.4f, 0.1f, 0.8f), SortOrder.Projectile,
                        new Vector3(-data.projectileSize * 0.9f, 0), new Vector2(data.projectileSize * 1.6f, data.projectileSize)).transform.localRotation = Quaternion.Euler(0, 0, 180f);
                return;
            }

            switch (data.look)
            {
                case TowerLook.Archer:
                case TowerLook.Sniper:
                {
                    // An arrow: shaft plus a small head, pointing along its flight. Sniper arrows are longer.
                    float len = data.look == TowerLook.Sniper ? 0.5f : 0.3f;
                    SpriteFactory.Create("Shaft", transform, SpriteFactory.Square, data.projectileColor, SortOrder.Projectile,
                        new Vector3(-len * 0.3f, 0), new Vector2(len, 0.035f));
                    SpriteFactory.Create("Head", transform, SpriteFactory.Triangle, new Color(0.75f, 0.78f, 0.82f), SortOrder.Projectile,
                        new Vector3(len * 0.3f, 0), 0.09f);
                    if (data.look == TowerLook.Sniper)
                        SpriteFactory.Create("Trail", transform, SpriteFactory.Square, new Color(1f, 1f, 1f, 0.25f), SortOrder.Projectile - 1,
                            new Vector3(-len * 0.9f, 0), new Vector2(len, 0.02f));
                    break;
                }
                case TowerLook.Trebuchet:
                    spinner = new GameObject("Boulder").transform;
                    spinner.SetParent(transform, false);
                    SpriteFactory.Create("Shadow", transform, SpriteFactory.Circle, new Color(0, 0, 0, 0.3f), SortOrder.Projectile - 1, new Vector3(0.05f, -0.07f), data.projectileSize);
                    SpriteFactory.Create("Rock", spinner, SpriteFactory.Circle, data.projectileColor, SortOrder.Projectile, Vector3.zero, data.projectileSize);
                    SpriteFactory.Create("Chip", spinner, SpriteFactory.Circle, Color.Lerp(data.projectileColor, Color.black, 0.3f), SortOrder.Projectile + 1,
                        new Vector3(data.projectileSize * 0.2f, data.projectileSize * 0.15f), data.projectileSize * 0.35f);
                    SpriteFactory.Create("Chip", spinner, SpriteFactory.Circle, Color.Lerp(data.projectileColor, Color.white, 0.25f), SortOrder.Projectile + 1,
                        new Vector3(-data.projectileSize * 0.18f, -data.projectileSize * 0.12f), data.projectileSize * 0.28f);
                    break;
                default:
                    SpriteFactory.Create("Shape", transform, SpriteFactory.Circle, data.projectileColor, SortOrder.Projectile,
                        Vector3.zero, data.projectileSize);
                    break;
            }
        }

        void Update()
        {
            if (pierce)
            {
                UpdatePierce();
                return;
            }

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

        void UpdatePierce()
        {
            float step = Mathf.Min(data.projectileSpeed * Time.deltaTime, distanceLeft);
            transform.position += direction * step;
            distanceLeft -= step;
            if (spinner != null) spinner.Rotate(0, 0, -720f * Time.deltaTime);

            float r = data.pierceWidth * 0.5f;
            foreach (var m in Monster.Active.ToArray())
            {
                if (!m.IsAlive || alreadyHit.Contains(m)) continue;
                float hitR = r + m.Data.size * 0.4f;
                if ((m.transform.position - transform.position).sqrMagnitude > hitR * hitR) continue;
                alreadyHit.Add(m);
                m.TakeDamage(damage);
                Sfx.Play(Sound.Hit);
            }

            if (distanceLeft <= 0f)
            {
                Effects.Burst(transform.position, new Color(0.6f, 0.5f, 0.4f, 0.6f), 0.8f);
                Destroy(gameObject);
            }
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

            if (data.hasElements)
                Effects.Burst(aimPoint, ElementColors.Of(element), element == MagicElement.Fire ? 0.9f : 0.6f);

            OnImpact?.Invoke(aimPoint);
            Destroy(gameObject);
        }
    }

    public static class ElementColors
    {
        public static Color Of(MagicElement e)
        {
            switch (e)
            {
                case MagicElement.Fire: return new Color(1f, 0.45f, 0.1f);
                case MagicElement.Lightning: return new Color(1f, 0.95f, 0.35f);
                case MagicElement.Water: return new Color(0.25f, 0.6f, 1f);
                default: return new Color(0.7f, 0.4f, 1f); // arcane
            }
        }
    }
}
