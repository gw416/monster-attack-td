using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MonsterAttackTD.Tests
{
    /// <summary>
    /// Plays the Main scene start to finish at high speed, as a smoke test for the whole loop.
    /// </summary>
    public class PlaythroughTests
    {
        const float Speed = 16f;
        const float TimeoutSeconds = 600f;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            GameManager.ShowTitleOnLoad = false;
            GameManager.LayoutChoice = -1;
            GameManager.DifficultyChoice = -1;
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;
            Assert.IsNotNull(GameManager.Instance, "GameManager missing from Main scene");
            Assert.IsNotNull(GameManager.Instance.Level, "Main scene's GameManager has no level assigned");
        }

        [UnityTest]
        public IEnumerator TitleScreen_WaitsForPlay()
        {
            GameManager.ShowTitleOnLoad = true;
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;
            var gm = GameManager.Instance;
            Assert.IsTrue(gm.AtTitle, "Title screen should show on first load");
            gm.StartWave();
            Assert.AreEqual(0, gm.WaveNumber, "Waves must not start from the title screen");

            // Let the parade march a little, then take a picture of the title.
            yield return new WaitForSeconds(4f);
            Assert.Greater(Object.FindObjectsByType<ParadeWalker>(FindObjectsSortMode.None).Length, 0, "Title parade should be walking");
            TakeScreenshot("playtest-title.png");

            // The Towers & Monsters guide opens from the title.
            var hud = Object.FindFirstObjectByType<Hud>();
            hud.OpenGuide();
            yield return null;
            yield return null;
            Assert.IsTrue(hud.GuideOpen);
            int cards = GameObject.Find("Towers and Monsters").GetComponentsInChildren<UnityEngine.UI.RawImage>().Length;
            Assert.AreEqual(gm.Level.towers.Count + 10, cards, "One portrait for each tower and each of the 10 monsters");
            TakeScreenshot("playtest-guide.png");
            hud.CloseGuide();
            Assert.IsFalse(hud.GuideOpen);

            gm.CloseTitle();
            yield return null;
            Assert.IsFalse(gm.AtTitle);
            Assert.AreEqual(0, Object.FindObjectsByType<ParadeWalker>(FindObjectsSortMode.None).Length, "Parade should be gone after Play");
            gm.StartWave();
            Assert.AreEqual(1, gm.WaveNumber);
            // Restarting skips the title.
            gm.Restart();
            yield return null;
            yield return null;
            Assert.IsFalse(GameManager.Instance.AtTitle, "Play Again / Retry should skip the title");
        }

        [UnityTest]
        public IEnumerator Upgrades_FiveLevelsWithRisingCosts()
        {
            var gm = GameManager.Instance;
            var archer = gm.Level.towers[0];
            gm.AddGold(5000);
            int gold = gm.Gold;
            var tower = gm.Build.TryPlace(archer, BestBuildSpots(gm)[0]);
            gm.Build.SelectTower(tower);
            Assert.AreEqual(1, tower.Level);
            Assert.AreEqual(archer.damage, tower.Damage, 0.001f);

            int spent = archer.cost;
            for (int upgrade = 1; upgrade <= 5; upgrade++)
            {
                int expectedCost = Mathf.RoundToInt(archer.cost * (0.6f + 0.2f * (upgrade - 1)));
                Assert.AreEqual(expectedCost, tower.UpgradeCost, $"Cost of upgrade {upgrade}");
                gm.Build.UpgradeSelected();
                spent += expectedCost;
                Assert.AreEqual(upgrade + 1, tower.Level);
                Assert.AreEqual(archer.damage * (1f + 0.4f * upgrade), tower.Damage, 0.001f, $"Damage after upgrade {upgrade}");
                Assert.AreEqual(archer.range + 0.5f * upgrade, tower.Range, 0.001f, $"Each upgrade makes the range circle 1 tile wider (upgrade {upgrade})");
            }
            gm.Build.UpgradeSelected();
            Assert.AreEqual(6, tower.Level, "Five upgrades is the maximum");
            Assert.AreEqual(2.5f, archer.range, 0.001f, "Archers start with a smaller range");
            Assert.AreEqual(gold - spent, gm.Gold);

            gm.Build.SellSelected();
            yield return null;
            Assert.AreEqual(gold - spent + Mathf.RoundToInt(spent * 0.7f), gm.Gold, "Selling refunds 70% of everything spent");
        }

        [UnityTest]
        public IEnumerator Upgrade_NeedsEnoughGold()
        {
            var gm = GameManager.Instance;
            var archer = gm.Level.towers[0];
            var tower = gm.Build.TryPlace(archer, BestBuildSpots(gm)[0]);
            while (gm.CanAfford(1)) gm.TrySpend(1);
            gm.Build.SelectTower(tower);
            gm.Build.UpgradeSelected();
            Assert.AreEqual(1, tower.Level);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Sounds_PlayDuringAWave()
        {
            var gm = GameManager.Instance;
            gm.TestSpeedMultiplier = 6f;
            gm.ApplyTimeScale();
            gm.Build.TryPlace(gm.Level.towers[0], BestBuildSpots(gm)[0]);
            int before = Sfx.PlayCount;
            gm.StartWave();
            float start = Time.realtimeSinceStartup;
            while (gm.State == GameState.Fighting && Time.realtimeSinceStartup - start < 60f) yield return null;
            Assert.Greater(Sfx.PlayCount - before, 5, "Expected wave, shot, hit and death sounds");
            Assert.IsNotNull(Object.FindAnyObjectByType<AudioListener>(), "Sound needs an AudioListener");
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator GoodDefense_BeatsAllWavesAndTheBoss()
        {
            var gm = GameManager.Instance;
            gm.TestSpeedMultiplier = Speed;
            gm.ApplyTimeScale();
            var bot = new Bot(gm);
            bool shot3 = false, shotBoss = false, shotWarning = false;
            float start = Time.realtimeSinceStartup;
            int lastWave = 0;
            float nextSpend = 0f;

            while (!gm.IsOver && Time.realtimeSinceStartup - start < TimeoutSeconds)
            {
                if (gm.State == GameState.Building)
                {
                    bot.Spend();
                    if (gm.BossIncoming && !shotWarning)
                    {
                        yield return null;
                        TakeScreenshot("playtest-boss-warning.png");
                        shotWarning = true;
                    }
                    gm.StartWave();
                }
                else if (gm.State == GameState.Fighting && Time.time >= nextSpend)
                {
                    // Like a player, spend gold mid-wave too.
                    bot.Spend();
                    nextSpend = Time.time + 2f;
                }
                if (gm.WaveNumber != lastWave)
                {
                    lastWave = gm.WaveNumber;
                    Debug.Log($"[Playthrough] Wave {gm.WaveNumber} started: lives {gm.Lives}, gold {gm.Gold}, towers {bot.Towers.Count}, levels {string.Join(",", bot.Towers.Select(t => t.Level))}");
                }

                if (!shot3 && gm.WaveNumber == 10 && Monster.Active.Any(m => m.Data.isBoss))
                {
                    var wizard = bot.Towers.FirstOrDefault(t => t.Data.hasElements) ?? bot.Towers[0];
                    gm.Build.SelectTower(wizard);
                    yield return null;
                    TakeScreenshot("playtest-wave10.png");
                    gm.Build.ClearSelection();
                    shot3 = true;
                }
                if (!shotBoss && gm.IsBossWave && Monster.Active.Count > 0)
                {
                    yield return new WaitForSeconds(6f);
                    TakeScreenshot("playtest-boss.png");
                    shotBoss = true;
                }
                yield return null;
            }

            Debug.Log($"[Playthrough] Ended in state {gm.State} at wave {gm.WaveNumber}/{gm.TotalWaves} (boss wave {gm.IsBossWave}), lives {gm.Lives}, gold {gm.Gold}, towers {bot.Towers.Count}.");
            Assert.AreEqual(GameState.Won, gm.State, $"Expected a win; lives {gm.Lives}, wave {gm.WaveNumber}, boss wave {gm.IsBossWave}");
            yield return null;
            TakeScreenshot("playtest-win.png");
        }

        /// <summary>A simple player: builds a set order of towers on the best spots, then spends spare gold on upgrades.</summary>
        class Bot
        {
            readonly GameManager gm;
            readonly List<Vector2Int> spots;
            int spot;
            public readonly List<Tower> Towers = new List<Tower>();
            // Indexes into the level's tower list: 0 Archer, 1 Cannon, 2 Sniper, 3 Trebuchet, 4 Wizard.
            static readonly int[] BuildOrder = { 0, 0, 1, 0, 1, 3, 2, 4, 1, 3, 2, 4, 0, 3, 1, 2, 4, 3, 1, 0, 3, 2 };
            static readonly MagicElement[] WizardSchools = { MagicElement.Lightning, MagicElement.Fire, MagicElement.Water };
            int wizards;

            public Bot(GameManager gm)
            {
                this.gm = gm;
                spots = BestBuildSpots(gm);
            }

            readonly List<int> pending = new List<int>(BuildOrder);

            public void Spend()
            {
                // Repair the city when it's getting low and there's gold to spare.
                while (gm.Lives <= 6 && gm.CanRepairCity) gm.RepairCity();
                for (int guard = 0; guard < 100; guard++)
                {
                    // Next tower in the plan that's unlocked yet (locked ones wait their turn).
                    int next = pending.FindIndex(i => gm.IsUnlocked(gm.Level.towers[i]));
                    if (next >= 0 && spot < spots.Count)
                    {
                        var data = gm.Level.towers[pending[next]];
                        if (gm.CanAfford(data.cost))
                        {
                            var t = gm.Build.TryPlace(data, spots[spot]);
                            Assert.IsNotNull(t, $"Could not place {data.displayName} at {spots[spot]}");
                            Towers.Add(t);
                            pending.RemoveAt(next);
                            spot++;
                            continue;
                        }
                        // Save up for the next tower until there are enough towers for this point in the game.
                        if (Towers.Count < 5 + gm.WaveNumber / 2) return;
                    }
                    if (!UpgradeCheapest()) return;
                }
            }

            bool UpgradeCheapest()
            {
                // Wizards first unlock their school; then the cheapest upgrade anywhere.
                foreach (var w in Towers.Where(t => t.Data.hasElements))
                {
                    var school = WizardSchools[Towers.Where(t => t.Data.hasElements).ToList().IndexOf(w) % WizardSchools.Length];
                    if (w.ElementLevel(school) < w.Data.elementMaxLevel && w.ElementLevel(school) <= w.Level / 2)
                    {
                        if (!gm.CanAfford(w.ElementUpgradeCost(school))) continue;
                        gm.Build.SelectTower(w);
                        gm.Build.UpgradeSelectedElement(school);
                        return true;
                    }
                }
                var best = Towers.Where(t => t.CanUpgrade).OrderBy(t => t.UpgradeCost).FirstOrDefault();
                if (best == null || !gm.CanAfford(best.UpgradeCost)) return false;
                gm.Build.SelectTower(best);
                gm.Build.UpgradeSelected();
                gm.Build.ClearSelection();
                return true;
            }
        }

        [UnityTest]
        public IEnumerator NoDefense_CityFalls()
        {
            var gm = GameManager.Instance;
            gm.TestSpeedMultiplier = Speed;
            gm.ApplyTimeScale();
            float start = Time.realtimeSinceStartup;

            while (!gm.IsOver && Time.realtimeSinceStartup - start < TimeoutSeconds)
            {
                if (gm.State == GameState.Building) gm.StartWave();
                yield return null;
            }

            Debug.Log($"[Playthrough] No-defense run ended in state {gm.State} at wave {gm.WaveNumber}.");
            Assert.AreEqual(GameState.Lost, gm.State);
            Assert.AreEqual(0, gm.Lives);
        }

        [UnityTest]
        public IEnumerator SellingRefundsSeventyPercent()
        {
            var gm = GameManager.Instance;
            var archer = gm.Level.towers[0];
            var spot = BestBuildSpots(gm)[0];
            int before = gm.Gold;

            var tower = gm.Build.TryPlace(archer, spot);
            Assert.IsNotNull(tower);
            Assert.AreEqual(before - archer.cost, gm.Gold);
            Assert.IsFalse(gm.Map.CanBuild(spot), "Tile should be taken");

            gm.Build.SelectTower(tower);
            gm.Build.SellSelected();
            yield return null;
            Assert.AreEqual(before - archer.cost + Mathf.RoundToInt(archer.cost * 0.7f), gm.Gold);
            Assert.IsTrue(gm.Map.CanBuild(spot), "Tile should be free again");
        }

        [UnityTest]
        public IEnumerator TargetingModes_PickTheRightMonster()
        {
            var gm = GameManager.Instance;
            gm.TestSpeedMultiplier = 4f;
            gm.ApplyTimeScale();
            // A tower right by the spawn, with no damage, so monsters pile up in range.
            var data = Object.Instantiate(gm.Level.towers[0]);
            data.damage = 0f;
            data.range = 2.5f;
            var tower = gm.Build.TryPlace(data, BestBuildSpots(gm).OrderBy(c => c.x).First(c => c.y >= 4));
            Assert.IsNotNull(tower);
            gm.StartWave();

            float start = Time.realtimeSinceStartup;
            List<Monster> inRange = null;
            while (Time.realtimeSinceStartup - start < 60f)
            {
                inRange = Monster.Active.Where(m => m.IsAlive &&
                    (m.transform.position - tower.transform.position).sqrMagnitude <= data.range * data.range).ToList();
                if (inRange.Count >= 3) break;
                yield return null;
            }
            Assert.GreaterOrEqual(inRange.Count, 3, "Expected several monsters in range");
            // Damage one monster a bit so Strongest has a clear answer.
            var hurt = inRange.OrderByDescending(m => m.Distance).First();
            hurt.TakeDamage(5f);

            gm.SetPaused(true);
            tower.Targeting = TargetMode.First;
            Assert.AreSame(inRange.OrderByDescending(m => m.Distance).First(), tower.FindTarget(), "First");
            tower.Targeting = TargetMode.Last;
            Assert.AreSame(inRange.OrderBy(m => m.Distance).First(), tower.FindTarget(), "Last");
            tower.Targeting = TargetMode.Strongest;
            var strongest = tower.FindTarget();
            Assert.AreNotSame(hurt, strongest, "Strongest should skip the damaged monster");
            Assert.AreEqual(inRange.Max(m => m.Health), strongest.Health, 0.001f, "Strongest");

            tower.Targeting = TargetMode.First;
            tower.CycleTargeting();
            Assert.AreEqual(TargetMode.Last, tower.Targeting);
            tower.CycleTargeting();
            Assert.AreEqual(TargetMode.Strongest, tower.Targeting);
            tower.CycleTargeting();
            Assert.AreEqual(TargetMode.First, tower.Targeting);
            gm.SetPaused(false);
        }

        [UnityTest]
        public IEnumerator StackedMonsters_AreSpreadAcrossThePath()
        {
            var gm = GameManager.Instance;
            gm.TestSpeedMultiplier = 4f;
            gm.ApplyTimeScale();
            gm.StartWave();
            float start = Time.realtimeSinceStartup;
            while (Monster.Active.Count < 6 && Time.realtimeSinceStartup - start < 30f) yield return null;
            yield return new WaitForSeconds(1f);
            // Not every monster may sit on the exact centre line of the path.
            var pts = Monster.Active.Select(m => m.transform.position).ToList();
            int offCentre = 0;
            foreach (var p in pts)
            {
                float best = float.MaxValue;
                var path = gm.Map.PathPoints;
                for (int i = 0; i + 1 < path.Count; i++)
                    best = Mathf.Min(best, DistanceToSegment(p, path[i], path[i + 1]));
                if (best > 0.05f) offCentre++;
            }
            Assert.Greater(offCentre, pts.Count / 2, "Most monsters should walk off the centre line, so they don't stack");
        }

        static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return Vector3.Distance(p, a + ab * t);
        }

        /// <summary>Buildable cells sorted by how many path tiles an Archer there would cover.</summary>
        internal static List<Vector2Int> BestBuildSpots(GameManager gm)
        {
            var map = gm.Map;
            var pathCells = new List<Vector2Int>();
            var cells = new List<Vector2Int>();
            for (int x = 0; x < map.Width; x++)
            for (int y = 0; y < map.Height; y++)
            {
                var c = new Vector2Int(x, y);
                if (map.GetTile(c) == TileType.Path) pathCells.Add(c);
                else if (map.CanBuild(c)) cells.Add(c);
            }
            float r = gm.Level.towers[0].range;
            return cells
                .OrderByDescending(c => pathCells.Count(p => (p - c).sqrMagnitude <= r * r))
                .ThenBy(c => c.x)
                .ToList();
        }

        /// <summary>Renders the game camera and the HUD to a PNG in the project's Logs folder (not committed).</summary>
        internal static void TakeScreenshot(string fileName)
        {
            const int w = 1920, h = 1080;
            var cam = Camera.main;
            var hud = Object.FindAnyObjectByType<Hud>();
            var rt = new RenderTexture(w, h, 24);

            // Overlay canvases don't render into a camera target, so switch the HUD to camera space for the shot.
            cam.targetTexture = rt;
            hud.Canvas.renderMode = RenderMode.ScreenSpaceCamera;
            hud.Canvas.worldCamera = cam;
            hud.Canvas.planeDistance = 1f;
            int oldOrder = hud.Canvas.sortingOrder;
            hud.Canvas.sortingOrder = 1000; // draw above the sprites, as the overlay does in game
            Canvas.ForceUpdateCanvases();
            hud.RefreshWorldLabels();
            Canvas.ForceUpdateCanvases();

            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            hud.Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hud.Canvas.sortingOrder = oldOrder;

            string dir = Path.Combine(Application.dataPath, "..", "Logs");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, fileName), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Debug.Log($"[Playthrough] Saved screenshot {fileName}");
        }
    }
}
