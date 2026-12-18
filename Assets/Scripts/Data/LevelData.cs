using System.Collections.Generic;
using UnityEngine;

namespace MonsterAttackTD
{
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

        [Header("Difficulty")]
        [Tooltip("Monster health grows by this fraction each wave (0.12 = +12% per wave).")]
        [Min(0)] public float healthGrowthPerWave = 0.12f;

        [Header("Content")]
        [Tooltip("Towers shown in the build bar, in order (keys 1, 2, 3...).")]
        public List<TowerData> towers = new List<TowerData>();
        public List<WaveData> waves = new List<WaveData>();

        [Header("Final boss")]
        [Tooltip("Comes after the last wave is cleared. Leave empty for no final boss.")]
        public WaveData bossWave;
        public string bossWarning = "THE MONSTER KING HAS ARRIVED!";
        [Tooltip("Seconds between the warning and the boss setting off (Start Wave sends it at once).")]
        [Min(0)] public float bossCountdown = 12f;

        [HideInInspector, Tooltip("Which round of built-in content this level has (used by the setup tool).")]
        public int contentVersion;

        public int WaveBonus(int waveNumber) => waveBonusBase + waveBonusPerWave * waveNumber;
        public float HealthMultiplier(int waveNumber) => Mathf.Pow(1f + healthGrowthPerWave, Mathf.Max(0, waveNumber - 1));
    }
}
