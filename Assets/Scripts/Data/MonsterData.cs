using UnityEngine;

namespace MonsterAttackTD
{
    public enum MonsterLook { Grunt, Runner, Swarmling, Brute, Golem, King }

    /// <summary>Stats for one monster type. Health is scaled up each wave by the level.</summary>
    [CreateAssetMenu(menuName = "Monster Attack TD/Monster", fileName = "NewMonster")]
    public class MonsterData : ScriptableObject
    {
        public string displayName = "Monster";
        [Tooltip("Shown in the Towers & Monsters guide.")]
        [TextArea(2, 4)] public string description = "";

        [Header("Stats")]
        [Min(1)] public float health = 40f;
        [Tooltip("Tiles per second.")]
        [Min(0.1f)] public float speed = 1f;
        [Min(0)] public int goldOnKill = 5;
        [Tooltip("Lives the city loses if this monster reaches it.")]
        [Min(0)] public int livesLost = 1;
        [Tooltip("Bosses get a big health bar at the top of the screen.")]
        public bool isBoss;
        [Tooltip("What it breaks into when a wave sets a split count for it (e.g. Golem -> Little Golem).")]
        public MonsterData splitInto;

        [Header("Look")]
        [Tooltip("Which built-in drawing to use when no sprite is set.")]
        public MonsterLook look = MonsterLook.Grunt;
        [Tooltip("Optional art. When set, it replaces the built-in drawing (scaled to Size, shown in its own colours).")]
        public Sprite sprite;
        public Color color = Color.red;
        [Min(0.1f)] public float size = 0.5f;
    }
}
