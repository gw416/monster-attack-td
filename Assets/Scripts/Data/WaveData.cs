using System;
using System.Collections.Generic;
using UnityEngine;

namespace MonsterAttackTD
{
    [Serializable]
    public class SpawnGroup
    {
        public MonsterData monster;
        [Min(1)] public int count = 1;
        [Tooltip("Seconds between monsters in this group. 0 spawns the whole group at once (a pack).")]
        [Min(0)] public float spacing = 0.8f;
        [Tooltip("Seconds to wait before this group starts.")]
        [Min(0)] public float delayBefore = 0f;
    }

    /// <summary>One wave: groups of monsters spawned in order.</summary>
    [CreateAssetMenu(menuName = "Monster Attack TD/Wave", fileName = "NewWave")]
    public class WaveData : ScriptableObject
    {
        [Tooltip("Optional message shown when the wave starts, e.g. a boss warning.")]
        public string announcement;
        public List<SpawnGroup> groups = new List<SpawnGroup>();

        public int TotalMonsters
        {
            get
            {
                int total = 0;
                foreach (var g in groups) total += g.count;
                return total;
            }
        }
    }
}
