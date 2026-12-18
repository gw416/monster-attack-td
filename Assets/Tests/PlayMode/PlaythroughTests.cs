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
        const float Speed = 12f;
        const float TimeoutSeconds = 240f;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            GameManager.ShowTitleOnLoad = false;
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
        public IEnumerator Upgrades_CostAndDamageFollowTheDesignDoc()
        {
            var gm = GameManager.Instance;
            var archer = gm.Level.towers[0];
            gm.AddGold(1000);
            int gold = gm.Gold;
            var tower = gm.Build.TryPlace(archer, BestBuildSpots(gm)[0]);
            gm.Build.SelectTower(tower);
            Assert.AreEqual(1, tower.Level);
            Assert.AreEqual(archer.damage, tower.Damage, 0.001f);

            int upgradeCost = Mathf.RoundToInt(archer.cost * 0.75f);
            gm.Build.UpgradeSelected();
            Assert.AreEqual(2, tower.Level);
            Assert.AreEqual(archer.damage * 1.5f, tower.Damage, 0.001f);
            gm.Build.UpgradeSelected();
            Assert.AreEqual(3, tower.Level);
            Assert.AreEqual(archer.damage * 2f, tower.Damage, 0.001f);
            gm.Build.UpgradeSelected();
            Assert.AreEqual(3, tower.Level, "Level 3 is the maximum");
            Assert.AreEqual(gold - archer.cost - 2 * upgradeCost, gm.Gold);

            int spent = archer.cost + 2 * upgradeCost;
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
        public IEnumerator GoodDefense_WinsAllWaves()
        {
            var gm = GameManager.Instance;
            gm.TestSpeedMultiplier = Speed;
            gm.ApplyTimeScale();

            var spots = BestBuildSpots(gm);
            int spotIndex = 0;
            bool screenshotTaken = false;
            float start = Time.realtimeSinceStartup;

            while (!gm.IsOver && Time.realtimeSinceStartup - start < TimeoutSeconds)
            {
                // Spend all gold between waves: alternate Archers and Cannons on the best spots.
                if (gm.State == GameState.Building)
                {
                    while (spotIndex < spots.Count)
                    {
                        var tower = gm.Level.towers[spotIndex % 3 == 2 ? 1 : 0];
                        if (!gm.CanAfford(tower.cost)) break;
                        var placed = gm.Build.TryPlace(tower, spots[spotIndex]);
                        Assert.IsNotNull(placed, $"Could not place {tower.displayName} at {spots[spotIndex]}");
                        // Upgrade the first towers once there's spare gold, to exercise upgrades in a real game.
                        if (spotIndex == 4 && gm.CanAfford(placed.Data.UpgradeCost))
                        {
                            gm.Build.SelectTower(placed);
                            gm.Build.UpgradeSelected();
                        }
                        spotIndex++;
                    }
                    gm.StartWave();
                }

                if (!screenshotTaken && gm.WaveNumber == 3 && Monster.Active.Count >= 6)
                {
                    // Show the selected-tower panel in the shot.
                    var shown = Object.FindObjectsByType<Tower>(FindObjectsSortMode.None).OrderByDescending(t => t.Level).First();
                    gm.Build.SelectTower(shown);
                    gm.Build.CycleSelectedTargeting(2);
                    yield return null;
                    TakeScreenshot("playtest-wave3.png");
                    gm.Build.ClearSelection();
                    screenshotTaken = true;
                }
                yield return null;
            }

            Debug.Log($"[Playthrough] Ended in state {gm.State} at wave {gm.WaveNumber}/{gm.TotalWaves}, lives {gm.Lives}, gold {gm.Gold}, towers {spotIndex}.");
            Assert.AreEqual(GameState.Won, gm.State, $"Expected a win; lives {gm.Lives}, wave {gm.WaveNumber}");
            yield return null;
            TakeScreenshot("playtest-win.png");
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
        static List<Vector2Int> BestBuildSpots(GameManager gm)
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
        static void TakeScreenshot(string fileName)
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
