using System.Collections.Generic;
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

        /// <summary>Path and difficulty picked on the title screen; they carry over to Restart (-1 = the level's default).</summary>
        public static int LayoutChoice = -1, DifficultyChoice = -1;
        public MapLayout Layout { get; private set; }
        public DifficultySetting Difficulty { get; private set; }
        public int StartingLives { get; private set; }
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

        /// <summary>Show the title screen when the scene loads. Play Again / Retry turn it off for the next load.</summary>
        public static bool ShowTitleOnLoad = true;
        /// <summary>True while the title screen is up; the game waits until Play is pressed.</summary>
        public bool AtTitle { get; private set; }
        public event Action TitleClosed;

        void Awake()
        {
            Instance = this;
            SpriteFactory.Material = spriteMaterial;
            Time.timeScale = 1f;
            Sfx.Ensure();
            AtTitle = ShowTitleOnLoad;

            Layout = level.LayoutAt(LayoutChoice);
            Difficulty = level.DifficultyAt(DifficultyChoice);
            Gold = Difficulty.gold;
            Lives = StartingLives = Difficulty.lives;

            Map = new GameObject("Map").AddComponent<MapGrid>();
            Map.Build(level, Layout);
            Build = gameObject.AddComponent<BuildController>();
            var cam = Camera.main;
            if (cam != null && cam.GetComponent<CameraFit>() == null) cam.gameObject.AddComponent<CameraFit>();
            new GameObject("HUD").AddComponent<Hud>();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Leaves the title screen and starts the game (build phase).</summary>
        public void CloseTitle()
        {
            if (!AtTitle) return;
            AtTitle = false;
            ShowTitleOnLoad = false;
            TitleClosed?.Invoke();
        }

        // ---------- Gold ----------

        public bool CanAfford(int cost) => Gold >= cost;

        /// <summary>Repair the city: pay gold for lives, up to the lives you started with.</summary>
        public bool CanRepairCity => !IsOver && !AtTitle && Lives < StartingLives && CanAfford(level.repairCost);

        public void RepairCity()
        {
            if (!CanRepairCity)
            {
                Sfx.Play(Sound.Denied);
                return;
            }
            Gold -= level.repairCost;
            int before = Lives;
            Lives = Mathf.Min(StartingLives, Lives + level.repairLives);
            if (Map.City != null) Map.City.Repair();
            Sfx.Play(Sound.Build);
            Announce?.Invoke($"City repaired!  +{Lives - before} lives");
        }

        /// <summary>
        /// Towers unlock for the build phase before their wave: a wave-5 tower can be built once wave 4 is cleared.
        /// </summary>
        public bool IsUnlocked(TowerData tower) =>
            tower.unlockWave <= 1 || WaveNumber >= tower.unlockWave || (WaveNumber == tower.unlockWave - 1 && State != GameState.Fighting);

        string NewTowersMessage()
        {
            var names = new List<string>();
            foreach (var t in level.towers)
                if (t.unlockWave == WaveNumber + 1 && t.unlockWave > 1) names.Add(t.displayName);
            if (names.Count == 0) return "";
            Sfx.Play(Sound.Upgrade);
            return $"\nNew {(names.Count == 1 ? "tower" : "towers")} unlocked: {string.Join(" and ", names)}!";
        }

        public bool TrySpend(int cost)
        {
            if (Gold < cost) return false;
            Gold -= cost;
            return true;
        }

        public void AddGold(int amount) => Gold += amount;

        // ---------- Waves ----------

        public bool CanStartWave => State == GameState.Building && !AtTitle && (WaveNumber < TotalWaves || BossIncoming);

        /// <summary>True between clearing the last wave and the final boss setting off.</summary>
        public bool BossIncoming { get; private set; }
        /// <summary>Seconds until the final boss sets off on its own.</summary>
        public float BossCountdown { get; private set; }
        /// <summary>True once the final boss wave has started.</summary>
        public bool IsBossWave { get; private set; }
        /// <summary>Fired when the final boss warning appears.</summary>
        public event Action<string> BossWarning;

        public void StartWave()
        {
            if (!CanStartWave) return;
            if (BossIncoming)
            {
                StartBossWave();
                return;
            }
            WaveNumber++;
            State = GameState.Fighting;
            Sfx.Play(Sound.WaveStart);
            var wave = level.waves[WaveNumber - 1];
            if (!string.IsNullOrEmpty(wave.announcement)) Announce?.Invoke(wave.announcement);
            StartCoroutine(SpawnWave(wave, HealthMultiplier(WaveNumber)));
        }

        /// <summary>For tests and debugging: makes the next Start Wave begin wave 'number'.</summary>
        public void SkipToWave(int number)
        {
            if (State != GameState.Building) return;
            WaveNumber = Mathf.Clamp(number - 1, 0, TotalWaves - 1);
        }

        void StartBossWave()
        {
            BossIncoming = false;
            IsBossWave = true;
            State = GameState.Fighting;
            Sfx.Play(Sound.WaveStart);
            StartCoroutine(SpawnWave(level.bossWave, BossHealthMultiplier));
        }

        /// <summary>The final boss uses the last wave's health scaling, times the difficulty's boss setting.</summary>
        public float BossHealthMultiplier => HealthMultiplier(TotalWaves) * Difficulty.bossHealthMultiplier;

        /// <summary>Monster health growth on the chosen difficulty.</summary>
        public float HealthGrowth => Difficulty.healthGrowthPerWave >= 0f ? Difficulty.healthGrowthPerWave : level.healthGrowthPerWave;
        public float HealthMultiplier(int waveNumber) => level.HealthMultiplier(waveNumber, HealthGrowth);

        /// <summary>For tests: send the final boss now.</summary>
        public void StartBossWaveForTest() => StartBossWave();

        float summonTimer;

        void Update()
        {
            if (IsBossWave && !Paused && !IsOver) BossSummons();
            if (!BossIncoming || Paused || IsOver) return;
            BossCountdown -= Time.deltaTime;
            if (BossCountdown <= 0f) StartBossWave();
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
                    SpawnMonster(group.monster, healthMultiplier, i).SplitCount = group.splitCount;
                    if (group.spacing > 0 && i < group.count - 1) yield return new WaitForSeconds(group.spacing);
                }
                // Gap before the next group starts.
                yield return new WaitForSeconds(Mathf.Max(group.spacing, 0.8f));
            }
            spawning = false;
            CheckWaveCleared();
        }

        Monster SpawnMonster(MonsterData data, float healthMultiplier, int indexInGroup)
        {
            // Packs (spacing 0) spawn together, so spread them slightly so they don't overlap exactly.
            return SpawnAt(data, healthMultiplier, -0.25f * (indexInGroup % 4));
        }

        public Monster SpawnAt(MonsterData data, float healthMultiplier, float distanceAlongPath)
        {
            var go = new GameObject(data.displayName);
            var monster = go.AddComponent<Monster>();
            monster.Init(data, data.flies ? FlightPath : Map.PathPoints, healthMultiplier, distanceAlongPath);
            monstersAlive++;
            return monster;
        }

        /// <summary>Fliers go straight from the cave to the city.</summary>
        IReadOnlyList<Vector3> FlightPath
        {
            get
            {
                var p = Map.PathPoints;
                return new List<Vector3> { p[0], p[p.Count - 1] };
            }
        }

        /// <summary>A destroyed monster breaks into smaller ones where it fell (the Golem on waves 10 and 15).</summary>
        public void SplitMonster(Monster parent)
        {
            int n = parent.SplitCount;
            // A big split (3, on waves 15 and 20) makes pieces that split again, into 2 each.
            int childSplits = n >= 3 && parent.Data.splitInto.splitInto != null ? 2 : 0;
            for (int i = 0; i < n; i++)
            {
                float offset = (i - (n - 1) * 0.5f) * 0.45f;
                SpawnAt(parent.Data.splitInto, parent.HealthMultiplier, Mathf.Max(0f, parent.Distance + offset)).SplitCount = childSplits;
            }
            string count = n == 2 ? "two" : n == 3 ? "three" : n.ToString();
            Announce?.Invoke($"The {parent.Data.displayName} breaks into {count}!");
            Sfx.Play(Sound.Explosion);
        }

        /// <summary>On Hard, the Monster King calls Swarmlings to his side every few seconds.</summary>
        void BossSummons()
        {
            if (!Difficulty.bossSummons || level.bossSummon == null) return;
            Monster king = null;
            foreach (var m in Monster.Active)
                if (m != null && m.IsAlive && m.Data.isBoss) { king = m; break; }
            if (king == null) return;
            summonTimer += Time.deltaTime;
            if (summonTimer < level.bossSummonEvery) return;
            summonTimer = 0f;
            for (int i = 0; i < level.bossSummonCount; i++)
                SpawnAt(level.bossSummon, HealthMultiplier(TotalWaves), Mathf.Max(0f, king.Distance - 0.4f - i * 0.25f));
            Effects.Burst(king.transform.position, new Color(0.6f, 1f, 0.5f), 1.6f);
            Announce?.Invoke("The Monster King calls his Swarmlings!");
            Sfx.Play(Sound.WaveStart);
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
            Sfx.Play(Sound.CityHit);
            if (Lives <= 0) Lose();
            else CheckWaveCleared();
        }

        void CheckWaveCleared()
        {
            if (State != GameState.Fighting || spawning || monstersAlive > 0) return;
            if (IsBossWave)
            {
                Win();
                return;
            }
            int bonus = level.WaveBonus(WaveNumber);
            Gold += bonus;
            if (WaveNumber >= TotalWaves)
            {
                if (level.bossWave != null && level.bossWave.groups.Count > 0)
                {
                    State = GameState.Building;
                    BossIncoming = true;
                    BossCountdown = level.bossCountdown;
                    Sfx.Play(Sound.BossWarning);
                    BossWarning?.Invoke(level.bossWarning);
                    Announce?.Invoke($"Wave {WaveNumber} cleared!  +{bonus} gold");
                    return;
                }
                Win();
                return;
            }
            State = GameState.Building;
            Sfx.Play(Sound.WaveClear);
            Announce?.Invoke($"Wave {WaveNumber} cleared!  +{bonus} gold" + NewTowersMessage());
        }

        void Win()
        {
            State = GameState.Won;
            ApplyTimeScale();
            Sfx.Play(Sound.Win);
        }

        void Lose()
        {
            State = GameState.Lost;
            StopAllCoroutines();
            spawning = false;
            ApplyTimeScale();
            Sfx.Play(Sound.Lose);
        }

        public bool IsOver => State == GameState.Won || State == GameState.Lost;

        // ---------- Pause and speed ----------

        public void TogglePause() => SetPaused(!Paused);

        public void SetPaused(bool paused)
        {
            if (IsOver || AtTitle) return;
            Paused = paused;
            ApplyTimeScale();
        }

        public void ToggleFastForward()
        {
            if (IsOver || AtTitle) return;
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
            ShowTitleOnLoad = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>Back to the title screen (reloads the scene).</summary>
        /// <summary>Starts a new game on a chosen path and difficulty (reloads the scene without the title).</summary>
        public void StartNewGame(int layout, int difficulty)
        {
            LayoutChoice = layout;
            DifficultyChoice = difficulty;
            Restart();
        }

        public void ReturnToTitle()
        {
            Time.timeScale = 1f;
            ShowTitleOnLoad = true;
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
