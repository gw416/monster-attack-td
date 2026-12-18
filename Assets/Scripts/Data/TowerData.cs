using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>Stats for one tower type. Tune these in the Inspector.</summary>
    [CreateAssetMenu(menuName = "Monster Attack TD/Tower", fileName = "NewTower")]
    public class TowerData : ScriptableObject
    {
        public string displayName = "Tower";
        [TextArea] public string role;

        [Header("Stats")]
        [Min(0)] public int cost = 50;
        [Min(0)] public float damage = 10f;
        [Tooltip("Range in tiles.")]
        [Min(0)] public float range = 3f;
        [Tooltip("Shots per second.")]
        [Min(0.01f)] public float fireRate = 1f;
        [Tooltip("Splash radius in tiles. 0 means single target.")]
        [Min(0)] public float splashRadius = 0f;

        [Header("Projectile")]
        [Min(0.1f)] public float projectileSpeed = 10f;
        [Min(0.01f)] public float projectileSize = 0.15f;
        public Color projectileColor = Color.white;

        [Header("Look (placeholder shapes)")]
        public Color baseColor = Color.gray;
        public Color topColor = Color.white;
    }
}
