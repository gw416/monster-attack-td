using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>Stats for one monster type. Health is scaled up each wave by the level.</summary>
    [CreateAssetMenu(menuName = "Monster Attack TD/Monster", fileName = "NewMonster")]
    public class MonsterData : ScriptableObject
    {
        public string displayName = "Monster";

        [Header("Stats")]
        [Min(1)] public float health = 40f;
        [Tooltip("Tiles per second.")]
        [Min(0.1f)] public float speed = 1f;
        [Min(0)] public int goldOnKill = 5;
        [Tooltip("Lives the city loses if this monster reaches it.")]
        [Min(0)] public int livesLost = 1;

        [Header("Look (placeholder shapes)")]
        public Color color = Color.red;
        [Min(0.1f)] public float size = 0.5f;
    }
}
