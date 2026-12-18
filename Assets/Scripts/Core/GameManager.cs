using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MonsterAttackTD
{
    public enum GameState { Building, Fighting, Won, Lost }

    /// <summary>
    /// Runs one game: gold, lives, waves, pause and speed, win and lose.
    /// Builds the map, the build controls and the HUD when the scene starts.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] LevelData level;
        [Tooltip("Material for the placeholder sprites (URP Sprite-Unlit-Default).")]
        [SerializeField] Material spriteMaterial;

        public LevelData Level => level;
        public MapGrid Map { get; private set; }
        public BuildController Build { get; private set; }

        public GameState State { get; private set; } = GameState.Building;
        public int Gold { get; private set; }
        public int Lives { get; private set; }
        /// <summary>The wave in progress, or the last one finished. 0 before the first wave.</summary>
        public int WaveNumber { get; private set; }
        public int TotalWaves => level.waves.Count;
        public bool Paused { get; private set; }
        public bool FastForward { get; private set; }
        public int MonstersAlive => monstersAlive;

        /// <summary>Extra time multiplier, for automated tests only.</summary>
        public float TestSpeedMultiplier { get; set; } = 1f;

        /// <summary>Fired for messages such as "Wave 2 cleared!".</summary>
        public event Action<string> Announce;

        int monstersAlive;
        bool spawning;

        void Awake()
        {
            Instance = this;
            SpriteFactory.Material = spriteMaterial;
            Time.timeScale = 1f;

            Gold = level.startingGold;
            Lives = level.startingLives;

            Map = new GameObject("Map").AddComponent<MapGrid>();
            Map.Build(level);
            Build = gameObject.AddComponent<BuildController>();
            new GameObject("HUD").AddComponent<Hud>();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ---------- Gold ----------

        public bool CanAfford(int cost) => Gold >= cost;

        public bool TrySpend(int cost)
        {
            if (Gold < cost) return false;
            Gold -= cost;
            return true;
        }

        public void AddGold(int amount) => Gold += amount;

        // ---------- Waves ----------

        public bool CanStartWave => State == GameState.Building && WaveNumber < TotalWaves;

        public void StartWave()
        {
            if (!CanStartWave) return;
            WaveNumber++;
            State = GameState.Fighting;
            StartCoroutine(SpawnWave(level.waves[WaveNumber - 1], level.HealthMultiplier(WaveNumber)));
        }

        IEnumerator SpawnWave(WaveData wave, float healthMultiplier)
        {
            spawning = true;
            foreach (var group in wave.groups)
            {
                if (group.monster == null) continue;
                if (group.delayBefore > 0) yield return new WaitForSeconds(group.delayBefore);
                for (int i = 0; i < group.count; i++)
                {
                    SpawnMonster(group.monster, healthMultiplier, i);
                    if (group.spacing > 0 && i < group.count - 1) yield return new WaitForSeconds(group.spacing);
                }
                // Gap before the next group starts.
                yield return new WaitForSeconds(Mathf.Max(group.spacing, 0.8f));
            }
            spawning = false;
            CheckWaveCleared();
        }

        void SpawnMonster(MonsterData data, float healthMultiplier, int indexInGroup)
        {
            var go = new GameObject(data.displayName);
            var monster = go.AddComponent<Monster>();
            // Packs (spacing 0) spawn together, so spread them slightly so they don't overlap exactly.
            float startOffset = -0.25f * (indexInGroup % 4);
            monster.Init(data, Map.PathPoints, healthMultiplier, startOffset);
            monstersAlive++;
        }

        public void OnMonsterKilled(Monster m)
        {
            monstersAlive--;
            Gold += m.Data.goldOnKill;
            CheckWaveCleared();
        }

        public void OnMonsterReachedCity(Monster m)
        {
            monstersAlive--;
            if (State == GameState.Won || State == GameState.Lost) return;
            Lives = Mathf.Max(0, Lives - m.Data.livesLost);
            if (Map.City != null) Map.City.Hit();
            if (Lives <= 0) Lose();
            else CheckWaveCleared();
        }

        void CheckWaveCleared()
        {
            if (State != GameState.Fighting || spawning || monstersAlive > 0) return;
            int bonus = level.WaveBonus(WaveNumber);
            Gold += bonus;
            if (WaveNumber >= TotalWaves)
            {
                Win();
                return;
            }
            State = GameState.Building;
            Announce?.Invoke($"Wave {WaveNumber} cleared!  +{bonus} gold");
        }

        void Win()
        {
            State = GameState.Won;
            ApplyTimeScale();
        }

        void Lose()
        {
            State = GameState.Lost;
            StopAllCoroutines();
            spawning = false;
            ApplyTimeScale();
        }

        public bool IsOver => State == GameState.Won || State == GameState.Lost;

        // ---------- Pause and speed ----------

        public void TogglePause() => SetPaused(!Paused);

        public void SetPaused(bool paused)
        {
            if (IsOver) return;
            Paused = paused;
            ApplyTimeScale();
        }

        public void ToggleFastForward()
        {
            if (IsOver) return;
            FastForward = !FastForward;
            ApplyTimeScale();
        }

        public void ApplyTimeScale()
        {
            Time.timeScale = IsOver || Paused ? 0f : (FastForward ? 2f : 1f) * TestSpeedMultiplier;
        }

        // ---------- Restart and quit ----------

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
