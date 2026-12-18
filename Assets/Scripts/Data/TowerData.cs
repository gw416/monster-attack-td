using UnityEngine;

namespace MonsterAttackTD
{
    // New values go at the end so existing assets keep their meaning.
    public enum TowerLook { Archer, Cannon, Frost, Ballista, Sniper, Trebuchet, Wizard }

    /// <summary>Which monster in range a tower shoots at.</summary>
    public enum TargetMode { First, Last, Strongest }

    /// <summary>The Wizard's school of magic. None fires plain arcane bolts.</summary>
    public enum MagicElement { None, Fire, Lightning, Water }

    /// <summary>Stats for one tower type. Tune these in the Inspector.</summary>
    [CreateAssetMenu(menuName = "Monster Attack TD/Tower", fileName = "NewTower")]
    public class TowerData : ScriptableObject
    {
        public string displayName = "Tower";
        [TextArea] public string role;
        [Tooltip("The tower can be built from the build phase before this wave (1 = from the start).")]
        [Min(1)] public int unlockWave = 1;
        [Tooltip("Longer text for the Towers & Monsters guide.")]
        [TextArea(2, 4)] public string description = "";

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
        [Tooltip("Highest level a tower can reach (6 = five upgrades).")]
        [Min(1)] public int maxLevel = 6;
        [Tooltip("The first upgrade costs this fraction of the base cost (0.6 = 60%).")]
        [Min(0)] public float upgradeCostFraction = 0.6f;
        [Tooltip("Each later upgrade costs this much more, as a fraction of the base cost (0.2 = +20% per upgrade).")]
        [Min(0)] public float upgradeCostGrowth = 0.2f;
        [Tooltip("Damage added per level, as a fraction of base damage (0.4 = +40% per level).")]
        [Min(0)] public float damageGainPerLevel = 0.4f;
        [Tooltip("Range (radius, in tiles) added by each upgrade. 0.5 makes the circle 1 tile wider.")]
        [Min(0)] public float rangeGainPerLevel = 0.5f;

        /// <summary>Gold to go from 'level' to 'level + 1'.</summary>
        public int UpgradeCostAt(int level) => Mathf.RoundToInt(cost * (upgradeCostFraction + upgradeCostGrowth * (level - 1)));
        public float DamageAt(int level) => damage * (1f + damageGainPerLevel * (level - 1));
        public float RangeAt(int level) => range + rangeGainPerLevel * (level - 1);

        [Header("Projectile")]
        [Min(0.1f)] public float projectileSpeed = 10f;
        [Min(0.01f)] public float projectileSize = 0.15f;
        public Color projectileColor = Color.white;
        [Tooltip("The shot flies in a straight line to the end of the range and hits every monster it passes (Trebuchet).")]
        public bool pierce;
        [Tooltip("How wide a piercing shot is, in tiles.")]
        [Min(0.05f)] public float pierceWidth = 0.45f;

        [Header("Magic (Wizard)")]
        [Tooltip("The player can unlock and upgrade schools of magic for this tower.")]
        public bool hasElements;
        [Tooltip("Levels per school of magic (level 1 = unlocked).")]
        [Min(1)] public int elementMaxLevel = 3;
        [Tooltip("Gold to unlock a school (its level 1).")]
        [Min(0)] public int elementUnlockCost = 150;
        [Tooltip("Each further level of a school costs this much more than the one before.")]
        [Min(0)] public int elementCostStep = 50;

        [Tooltip("Fire: damage multiplier at level 1, one monster at a time.")]
        [Min(0)] public float fireDamageMultiplier = 2.2f;
        [Min(0)] public float fireDamagePerLevel = 0.6f;
        [Tooltip("Fire: every Nth shot sets the ground alight where it lands.")]
        [Min(1)] public int firePatchEvery = 3;
        [Min(0)] public float firePatchSeconds = 2f;
        [Min(0)] public float firePatchRadius = 0.8f;
        [Tooltip("Monsters crossing the fire burn for this many seconds after leaving it.")]
        [Min(0)] public float fireBurnSeconds = 2f;
        [Tooltip("Burn damage per second, as a fraction of the Wizard's shot damage.")]
        [Min(0)] public float fireBurnFraction = 0.25f;

        [Tooltip("Lightning: damage multiplier at level 1, for every monster in the chain.")]
        [Min(0)] public float lightningDamageMultiplier = 0.95f;
        [Min(0)] public float lightningDamagePerLevel = 0.2375f;
        [Tooltip("Lightning jumps to any monster within this many tiles of the last one hit (level 1).")]
        [Min(0)] public float lightningChainRange = 1.6f;
        [Min(0)] public float lightningChainRangePerLevel = 0.4f;

        [Tooltip("Water: damage multiplier on the target at level 1.")]
        [Min(0)] public float waterDamageMultiplier = 1.1f;
        [Min(0)] public float waterDamagePerLevel = 0.2f;
        [Min(0)] public float waterPuddleRadius = 0.9f;
        [Min(0)] public float waterPuddleRadiusPerLevel = 0.15f;
        [Min(0)] public float waterPuddleSeconds = 2f;
        [Tooltip("A puddle is left by every Nth Water shot (1 = every shot).")]
        [Min(1)] public int waterPuddleEvery = 3;
        [Tooltip("Speed lost while in the puddle at level 1 (0.45 = 45% slower).")]
        [Range(0, 0.95f)] public float waterSlow = 0.45f;
        [Range(0, 0.5f)] public float waterSlowPerLevel = 0.1f;
        [Tooltip("Seconds the slow lasts after leaving the puddle.")]
        [Min(0)] public float waterSlowLinger = 0.5f;

        /// <summary>Gold to raise a school from 'level' to 'level + 1' (level 0 = unlock).</summary>
        public int ElementCostAt(int level) => elementUnlockCost + elementCostStep * level;

        public float ElementDamageMultiplier(MagicElement e, int level)
        {
            int extra = Mathf.Max(0, level - 1);
            switch (e)
            {
                case MagicElement.Fire: return fireDamageMultiplier + fireDamagePerLevel * extra;
                case MagicElement.Lightning: return lightningDamageMultiplier + lightningDamagePerLevel * extra;
                case MagicElement.Water: return waterDamageMultiplier + waterDamagePerLevel * extra;
                default: return 1f;
            }
        }

        public float LightningChainRangeAt(int level) => lightningChainRange + lightningChainRangePerLevel * Mathf.Max(0, level - 1);
        public float WaterRadiusAt(int level) => waterPuddleRadius + waterPuddleRadiusPerLevel * Mathf.Max(0, level - 1);
        public float WaterSlowAt(int level) => Mathf.Min(0.9f, waterSlow + waterSlowPerLevel * Mathf.Max(0, level - 1));

        [Header("Look")]
        [Tooltip("Which built-in drawing to use when no sprite is set.")]
        public TowerLook look = TowerLook.Archer;
        [Tooltip("Optional art for the tower. When set, it replaces the built-in drawing (the whole sprite turns to aim).")]
        public Sprite sprite;
        public Color baseColor = Color.gray;
        public Color topColor = Color.white;
    }
}
