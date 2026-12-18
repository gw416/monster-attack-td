using UnityEngine;

namespace MonsterAttackTD
{
    public enum TowerLook { Archer, Cannon, Frost, Ballista }

    /// <summary>Which monster in range a tower shoots at.</summary>
    public enum TargetMode { First, Last, Strongest }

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
        [Tooltip("Targeting a newly built tower starts with. Players can change it per tower during play.")]
        public TargetMode defaultTargeting = TargetMode.First;

        [Header("Upgrades")]
        [Tooltip("Highest level a tower can reach (1 = no upgrades).")]
        [Min(1)] public int maxLevel = 3;
        [Tooltip("Each upgrade costs this fraction of the base cost (0.75 = 75%).")]
        [Min(0)] public float upgradeCostFraction = 0.75f;
        [Tooltip("Damage added per level, as a fraction of base damage (0.5 = +50% per level).")]
        [Min(0)] public float damageGainPerLevel = 0.5f;
        [Tooltip("Range added per level, as a fraction of base range (0 = range stays the same).")]
        [Min(0)] public float rangeGainPerLevel = 0f;

        public int UpgradeCost => Mathf.RoundToInt(cost * upgradeCostFraction);
        public float DamageAt(int level) => damage * (1f + damageGainPerLevel * (level - 1));
        public float RangeAt(int level) => range * (1f + rangeGainPerLevel * (level - 1));

        [Header("Projectile")]
        [Min(0.1f)] public float projectileSpeed = 10f;
        [Min(0.01f)] public float projectileSize = 0.15f;
        public Color projectileColor = Color.white;

        [Header("Look")]
        [Tooltip("Which built-in drawing to use when no sprite is set.")]
        public TowerLook look = TowerLook.Archer;
        [Tooltip("Optional art for the tower. When set, it replaces the built-in drawing (the whole sprite turns to aim).")]
        public Sprite sprite;
        public Color baseColor = Color.gray;
        public Color topColor = Color.white;
    }
}
