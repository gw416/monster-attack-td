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
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;
            Assert.IsNotNull(GameManager.Instance, "GameManager missing from Main scene");
            Assert.IsNotNull(GameManager.Instance.Level, "Main scene's GameManager has no level assigned");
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
                        Assert.IsNotNull(gm.Build.TryPlace(tower, spots[spotIndex]), $"Could not place {tower.displayName} at {spots[spotIndex]}");
                        spotIndex++;
                    }
                    gm.StartWave();
                }

                if (!screenshotTaken && gm.WaveNumber == 3 && Monster.Active.Count >= 6)
                {
                    TakeScreenshot("playtest-wave3.png");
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
            hud.Canvas.renderMode = RenderMode.ScreenSpaceCamera;
            hud.Canvas.worldCamera = cam;
            hud.Canvas.planeDistance = 1f;
            int oldOrder = hud.Canvas.sortingOrder;
            hud.Canvas.sortingOrder = 1000; // draw above the sprites, as the overlay does in game
            Canvas.ForceUpdateCanvases();

            cam.targetTexture = rt;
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
