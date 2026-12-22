using System.Collections.Generic;
using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>One path layout the player can pick from the title screen.</summary>
    [System.Serializable]
    public class MapLayout
    {
        public string name = "Medium path";
        [Tooltip("Shown under the name, e.g. \"Normal\" or \"Easy\".")]
        public string hint = "";
        [Tooltip("Grid cells the monsters walk through, in order. The first may sit off the map (spawn); the last is the city gate.")]
        public List<Vector2Int> waypoints = new List<Vector2Int>();
        public List<Vector2Int> rocks = new List<Vector2Int>();
        public List<Vector2Int> water = new List<Vector2Int>();
    }

    /// <summary>A difficulty the player can pick: starting lives and gold.</summary>
    [System.Serializable]
    public class DifficultySetting
    {
        public string name = "Normal";
        [Min(1)] public int lives = 15;
        [Min(0)] public int gold = 150;
        [Tooltip("The final boss calls monsters (Level's Boss Summon) to his side every few seconds.")]
        public bool bossSummons;
        [Tooltip("How much tougher monsters get each wave on this difficulty. Below 0 uses the level's own value.")]
        public float healthGrowthPerWave = -1f;
        [Tooltip("Extra health for the final boss on this difficulty (1.75 = 75% more), on top of the last wave's scaling.")]
        [Min(0.1f)] public float bossHealthMultiplier = 1f;
    }

    /// <summary>A map, its path, its economy and its waves.</summary>
    [CreateAssetMenu(menuName = "Monster Attack TD/Level", fileName = "NewLevel")]
    public class LevelData : ScriptableObject
    {
        [Header("Map")]
        [Min(1)] public int width = 16;
        [Min(1)] public int height = 9;
        [Tooltip("Grid cells the monsters walk through, in order. The first may sit off the map (spawn); the last is the city gate.")]
        public List<Vector2Int> waypoints = new List<Vector2Int>();
        [Tooltip("Rock tiles: nothing can be built here.")]
        public List<Vector2Int> rocks = new List<Vector2Int>();
        [Tooltip("Water tiles: nothing can be built here.")]
        public List<Vector2Int> water = new List<Vector2Int>();

        [Header("Economy")]
        [Min(0)] public int startingGold = 150;
        [Min(1)] public int startingLives = 20;
        [Tooltip("Gold for clearing a wave = base + perWave x wave number.")]
        [Min(0)] public int waveBonusBase = 20;
        [Min(0)] public int waveBonusPerWave = 5;
        [Range(0, 1)] public float sellRefund = 0.7f;
        [Tooltip("Gold to repair the city, and the lives it gives back (never above the starting lives).")]
        [Min(0)] public int repairCost = 500;
        [Tooltip("On difficulties with Boss Summons, what the final boss calls, how many, and how often (seconds).")]
        public MonsterData bossSummon;
        [Min(1)] public int bossSummonCount = 4;
        [Min(1)] public float bossSummonEvery = 8f;
        [Min(1)] public int repairLives = 5;

        [Header("Difficulty")]
        [Tooltip("Monster health grows by this fraction each wave (0.12 = +12% per wave).")]
        [Min(0)] public float healthGrowthPerWave = 0.12f;

        [Header("Content")]
        [Tooltip("Towers shown in the build bar, in order (keys 1, 2, 3...).")]
        public List<TowerData> towers = new List<TowerData>();
        public List<WaveData> waves = new List<WaveData>();

        [Header("Choices on the title screen")]
        [Tooltip("Path layouts to choose from. Empty = just the map above.")]
        public List<MapLayout> layouts = new List<MapLayout>();
        [Min(0)] public int defaultLayout = 1;
        [Tooltip("Difficulties to choose from. Empty = the economy above.")]
        public List<DifficultySetting> difficulties = new List<DifficultySetting>();
        [Min(0)] public int defaultDifficulty = 1;

        /// <summary>The layout at an index (clamped), or the map fields above when there are no layouts.</summary>
        public MapLayout LayoutAt(int index)
        {
            if (layouts.Count == 0) return new MapLayout { name = "Map", waypoints = waypoints, rocks = rocks, water = water };
            return layouts[Mathf.Clamp(index < 0 ? defaultLayout : index, 0, layouts.Count - 1)];
        }

        public DifficultySetting DifficultyAt(int index)
        {
            if (difficulties.Count == 0) return new DifficultySetting { name = "Normal", lives = startingLives, gold = startingGold };
            return difficulties[Mathf.Clamp(index < 0 ? defaultDifficulty : index, 0, difficulties.Count - 1)];
        }

        [Header("Final boss")]
        [Tooltip("Comes after the last wave is cleared. Leave empty for no final boss.")]
        public WaveData bossWave;
        public string bossWarning = "THE MONSTER KING HAS ARRIVED!";
        [Tooltip("Seconds between the warning and the boss setting off (Start Wave sends it at once).")]
        [Min(0)] public float bossCountdown = 12f;

        [HideInInspector, Tooltip("Which round of built-in content this level has (used by the setup tool).")]
        public int contentVersion;

        public int WaveBonus(int waveNumber) => waveBonusBase + waveBonusPerWave * waveNumber;
        public float HealthMultiplier(int waveNumber) => HealthMultiplier(waveNumber, healthGrowthPerWave);
        public float HealthMultiplier(int waveNumber, float growth) => Mathf.Pow(1f + growth, Mathf.Max(0, waveNumber - 1));
    }
}
