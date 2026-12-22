using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MonsterAttackTD.Tests
{
    /// <summary>Checks the round 3 towers, the Golem waves and the final boss.</summary>
    public class Round3Tests
    {
        GameManager gm;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            GameManager.ShowTitleOnLoad = false;
            GameManager.LayoutChoice = -1;
            GameManager.DifficultyChoice = -1;
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;
            gm = GameManager.Instance;
            gm.AddGold(10000);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        TowerData TowerNamed(string name) => gm.Level.towers.First(t => t.displayName == name);

        [Test]
        public void Level_HasFiveTowersTwentyWavesAndABoss()
        {
            CollectionAssert.AreEqual(new[] { "Archer", "Cannon", "Sniper", "Trebuchet", "Wizard" }, gm.Level.towers.Select(t => t.displayName).ToArray());
            Assert.AreEqual(20, gm.TotalWaves);
            foreach (int w in new[] { 5, 10, 15, 20 })
                Assert.IsTrue(gm.Level.waves[w - 1].groups.Any(g => g.monster.displayName == "Golem"), $"Wave {w} should have a Golem");
            Assert.IsFalse(gm.Level.waves[3].groups.Any(g => g.monster.displayName == "Golem"), "Wave 4 should not have a Golem");
            Assert.IsNotNull(gm.Level.bossWave);
            Assert.AreEqual("Monster King", gm.Level.bossWave.groups[0].monster.displayName);

            // Golems get tougher each time (monster health grows per wave).
            Assert.Less(gm.Level.HealthMultiplier(5), gm.Level.HealthMultiplier(10));
            Assert.Less(gm.Level.HealthMultiplier(10), gm.Level.HealthMultiplier(15));
            Assert.AreEqual(6, TowerlessMonster("Golem").livesLost);
            Assert.AreEqual(3, TowerlessMonster("Golem").splitInto.livesLost);
        }

        MonsterData TowerlessMonster(string name) => gm.Level.waves.SelectMany(w => w.groups).Select(g => g.monster).First(m => m.displayName == name);

        [UnityTest]
        public IEnumerator NewGame_PathAndDifficultyChoices()
        {
            Assert.AreEqual(3, gm.Level.layouts.Count);
            Assert.AreEqual("Medium path", gm.Layout.name, "Medium is the default");
            Assert.AreEqual("Normal", gm.Difficulty.name);
            Assert.AreEqual(15, gm.Lives);
            float medium = PathLength(gm);

            var hud = Object.FindFirstObjectByType<Hud>();
            GameManager.ShowTitleOnLoad = true;
            SceneManager.LoadScene("Main");
            yield return null; yield return null;
            hud = Object.FindFirstObjectByType<Hud>();
            hud.OpenNewGame();
            yield return null;
            PlaythroughTests.TakeScreenshot("playtest-new-game.png");

            // Short path on Hard: 10 lives, Normal's 150 gold, monsters toughen faster.
            hud.StartChosenGame(0, 0);
            yield return null; yield return null;
            var g = GameManager.Instance;
            Assert.IsFalse(g.AtTitle, "Starting a game skips the title");
            Assert.AreEqual("Short path", g.Layout.name);
            Assert.AreEqual(10, g.Lives);
            Assert.AreEqual(150, g.Gold);
            Assert.Greater(g.HealthGrowth, g.Level.healthGrowthPerWave, "Hard monsters toughen faster");
            Assert.AreEqual(g.Level.HealthMultiplier(1), g.HealthMultiplier(1), 0.001f, "Wave 1 is the same as Normal");
            float shortLen = PathLength(g);
            yield return null;
            PlaythroughTests.TakeScreenshot("playtest-short-path.png");

            // Restart keeps the choices.
            g.Restart();
            yield return null; yield return null;
            Assert.AreEqual("Short path", GameManager.Instance.Layout.name);

            // Long path on Easy: 20 lives, 150 gold.
            GameManager.Instance.StartNewGame(2, 2);
            yield return null; yield return null;
            g = GameManager.Instance;
            Assert.AreEqual(20, g.Lives);
            Assert.AreEqual(150, g.Gold);
            float longLen = PathLength(g);
            yield return null;
            PlaythroughTests.TakeScreenshot("playtest-long-path.png");
            Debug.Log($"[Round3] Path lengths: short {shortLen:0}, medium {medium:0}, long {longLen:0}");
            Assert.Less(shortLen, medium);
            Assert.Less(medium, longLen);
            Assert.Greater(PlaythroughTests.BestBuildSpots(g).Count, 10, "Plenty of build spots on the long path");
            GameManager.LayoutChoice = -1; GameManager.DifficultyChoice = -1;
        }

        static float PathLength(GameManager g)
        {
            float len = 0f;
            for (int i = 1; i < g.Map.PathPoints.Count; i++) len += Vector3.Distance(g.Map.PathPoints[i - 1], g.Map.PathPoints[i]);
            return len;
        }

        [UnityTest]
        public IEnumerator UpgradePreview_ShowsGreenRangeAndArrows()
        {
            var archer = PlaceAt(TowerNamed("Archer"), new Vector2Int(5, 4));
            gm.Build.SelectTower(archer);
            var hud = Object.FindFirstObjectByType<Hud>();
            hud.ForceUpgradePreview = true;
            yield return null;
            yield return null;
            Assert.IsTrue(gm.Build.PreviewUpgrade);
            var ring = GameObject.Find("Upgrade Range").GetComponent<SpriteRenderer>();
            Assert.IsTrue(ring.enabled, "Green next-level range shows");
            Assert.AreEqual(archer.Data.RangeAt(2) * 2f, ring.transform.localScale.x, 0.25f);
            var info = GameObject.Find("Selected Tower").GetComponentsInChildren<UnityEngine.UI.Text>().First(t => t.name == "Info").text;
            StringAssert.Contains("▲", info);
            PlaythroughTests.TakeScreenshot("playtest-upgrade-preview.png");
            hud.ForceUpgradePreview = false;
            yield return null;
            yield return null;
            Assert.IsFalse(ring.enabled);
        }

        [UnityTest]
        public IEnumerator RepairCity_500GoldFor5Lives()
        {
            Assert.IsFalse(gm.CanRepairCity, "Nothing to repair at full health");
            // Lose 7 lives, then repair twice: +5, then +2 (never above the starting 15).
            gm.SkipToWave(1);
            var grunt = gm.Level.waves[0].groups[0].monster;
            for (int i = 0; i < 7; i++) gm.OnMonsterReachedCity(new GameObject().AddComponent<Monster>().Also(m => m.Init(grunt, gm.Map.PathPoints, 1f, 0f)));
            yield return null;
            Assert.AreEqual(8, gm.Lives);
            int gold = gm.Gold;
            gm.RepairCity();
            Assert.AreEqual(13, gm.Lives);
            Assert.AreEqual(gold - 500, gm.Gold);
            gm.RepairCity();
            Assert.AreEqual(15, gm.Lives, "Repairs stop at the starting lives");
            Assert.IsFalse(gm.CanRepairCity);
        }

        [UnityTest]
        public IEnumerator Towers_UnlockAtWaves5And10()
        {
            var sniper = TowerNamed("Sniper"); var trebuchet = TowerNamed("Trebuchet"); var wizard = TowerNamed("Wizard");
            Assert.AreEqual(200, sniper.cost); Assert.AreEqual(200, trebuchet.cost);
            Assert.IsTrue(gm.IsUnlocked(TowerNamed("Archer")) && gm.IsUnlocked(TowerNamed("Cannon")));
            Assert.IsFalse(gm.IsUnlocked(sniper) || gm.IsUnlocked(trebuchet) || gm.IsUnlocked(wizard));
            var spot = PlaythroughTests.BestBuildSpots(gm)[0];
            Assert.IsNull(gm.Build.TryPlace(sniper, spot), "A locked tower can't be built");
            yield return null;
            PlaythroughTests.TakeScreenshot("playtest-locked-towers.png");

            gm.SkipToWave(4);
            gm.StartWave();
            Assert.IsFalse(gm.IsUnlocked(sniper), "Still locked during wave 4");
            gm.TestSpeedMultiplier = 20f; gm.ApplyTimeScale();
            foreach (var m in Monster.Active.ToList()) m.TakeDamage(1e9f);
            float start = Time.realtimeSinceStartup;
            while (gm.State == GameState.Fighting && Time.realtimeSinceStartup - start < 60f)
            {
                foreach (var m in Monster.Active.ToList()) m.TakeDamage(1e9f);
                yield return null;
            }
            Assert.IsTrue(gm.IsUnlocked(sniper) && gm.IsUnlocked(trebuchet), "Sniper and Trebuchet can be built before wave 5");
            Assert.IsFalse(gm.IsUnlocked(wizard));
            Assert.IsNotNull(gm.Build.TryPlace(sniper, spot));
            gm.SkipToWave(10);
            Assert.IsTrue(gm.IsUnlocked(wizard), "Wizard can be built before wave 10");
        }

        [UnityTest]
        public IEnumerator Wizard_WaterPuddleEveryThirdShot()
        {
            gm.SkipToWave(10);
            var wizard = PlaceAt(TowerNamed("Wizard"), new Vector2Int(5, 4));
            gm.Build.SelectTower(wizard);
            gm.Build.UpgradeSelectedElement(MagicElement.Water);
            SpawnStill(wizard.transform.position + new Vector3(1.2f, 0f));
            // 1 shot a second: after ~6.5 s, 6 or 7 shots and exactly 2 puddles made.
            int puddles = 0;
            var seen = new System.Collections.Generic.HashSet<int>();
            float start = Time.time;
            while (Time.time - start < 6.5f)
            {
                foreach (var p in Object.FindObjectsByType<WaterPuddle>(FindObjectsSortMode.None))
                    if (seen.Add(p.GetInstanceID())) puddles++;
                yield return null;
            }
            Assert.AreEqual(2, puddles, "One puddle per 3 Water shots");
            Assert.AreEqual(2f, wizard.Data.waterPuddleSeconds, 0.001f, "Puddles last 2 s");
        }

        [UnityTest]
        public IEnumerator Trebuchet_BoulderHitsEveryMonsterInItsLine()
        {
            var data = Object.Instantiate(TowerNamed("Trebuchet"));
            data.damage = 5f;
            var monsters = Enumerable.Range(0, 4).Select(i => SpawnStill(new Vector3(-2f + i * 0.9f, 0f))).ToList();
            monsters.Add(SpawnStill(new Vector3(0f, 2.5f))); // off the line
            var shot = new GameObject("shot").AddComponent<Projectile>();
            shot.InitPierce(data, 5f, new Vector3(-3.5f, 0f), new Vector3(2f, 0f), 6f);
            yield return new WaitForSeconds(2f);
            for (int i = 0; i < 4; i++)
                Assert.Less(monsters[i].Health, monsters[i].MaxHealth, $"Monster {i} on the line should be hit");
            Assert.AreEqual(monsters[4].MaxHealth, monsters[4].Health, "A monster off the line must not be hit");
        }

        [UnityTest]
        public IEnumerator Wizard_LightningChainsBetweenNearbyMonsters()
        {
            var wizard = PlaceAt(TowerNamed("Wizard"), new Vector2Int(5, 4));
            gm.Build.SelectTower(wizard);
            gm.Build.UpgradeSelectedElement(MagicElement.Lightning);
            Assert.AreEqual(MagicElement.Lightning, wizard.Element);
            Assert.AreEqual(1, wizard.ElementLevel(MagicElement.Lightning));

            Vector3 p = wizard.transform.position + new Vector3(1.5f, 0f);
            var a = SpawnStill(p);
            var b = SpawnStill(p + new Vector3(1.2f, 0f));
            var c = SpawnStill(p + new Vector3(2.4f, 0f));        // chain: a -> b -> c
            var far = SpawnStill(p + new Vector3(0f, -2.5f));     // too far from any of them
            yield return new WaitForSeconds(0.3f);
            Assert.Less(a.Health, a.MaxHealth);
            Assert.Less(b.Health, b.MaxHealth, "Lightning should jump to b");
            Assert.Less(c.Health, c.MaxHealth, "Lightning should jump on from b to c");
            Assert.AreEqual(far.MaxHealth, far.Health, "Lightning must not reach a monster far from the chain");
        }

        [UnityTest]
        public IEnumerator Wizard_PicksOneSchoolForGood()
        {
            var wizard = PlaceAt(TowerNamed("Wizard"), new Vector2Int(5, 4));
            gm.Build.SelectTower(wizard);
            float arcane = wizard.Damage;
            gm.Build.UpgradeSelectedElement(MagicElement.Fire);
            float fire1 = wizard.Damage;
            gm.Build.UpgradeSelectedElement(MagicElement.Fire);
            float fire2 = wizard.Damage;
            Assert.Greater(fire1, arcane * 2f, "Fire hits much harder than arcane bolts");
            Assert.Greater(fire2, fire1, "Levelling Fire raises its damage");

            // Once a school is picked, the other two are closed for this Wizard.
            int gold = gm.Gold;
            gm.Build.UpgradeSelectedElement(MagicElement.Water);
            gm.Build.UpgradeSelectedElement(MagicElement.Lightning);
            gm.Build.UseSelectedElement(MagicElement.Water);
            Assert.AreEqual(MagicElement.Fire, wizard.Element, "The first school picked stays");
            Assert.AreEqual(0, wizard.ElementLevel(MagicElement.Water));
            Assert.AreEqual(0, wizard.ElementLevel(MagicElement.Lightning));
            Assert.AreEqual(gold, gm.Gold, "No gold is taken for a blocked school");
            Assert.IsTrue(wizard.IsElementBlocked(MagicElement.Water) && wizard.IsElementBlocked(MagicElement.Lightning));
            Assert.IsFalse(wizard.IsElementBlocked(MagicElement.Fire));
            Assert.AreEqual(2, wizard.ElementLevel(MagicElement.Fire));

            for (int i = 0; i < 5; i++) gm.Build.UpgradeSelectedElement(MagicElement.Fire);
            Assert.AreEqual(wizard.Data.elementMaxLevel, wizard.ElementLevel(MagicElement.Fire), "Each school stops at its max level");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Wizard_WaterLeavesASlowingPuddleForFourSeconds()
        {
            var puddle = WaterPuddle.Create(Vector3.zero, 1f, 4f, 0.45f, 0.5f);
            var m = SpawnStill(Vector3.zero, still: false);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(m.IsSlowed);
            Assert.AreEqual(m.Data.speed * 0.55f, m.CurrentSpeed, 0.01f);
            yield return new WaitForSeconds(4.2f);
            Assert.IsTrue(puddle == null, "The puddle should dry up after 4 seconds");
            yield return new WaitForSeconds(0.8f);
            Assert.IsFalse(m.IsSlowed, "The slow wears off shortly after the puddle is gone");
            Assert.AreEqual(m.Data.speed, m.CurrentSpeed, 0.01f);
        }

        [UnityTest]
        public IEnumerator FinalBoss_WarnsThenMarchesAlone()
        {
            gm.TestSpeedMultiplier = 8f;
            gm.ApplyTimeScale();
            // Strong defence so wave 15 is cleared quickly.
            var spots = PlaythroughTests.BestBuildSpots(gm);
            for (int i = 0; i < 10; i++)
            {
                var t = gm.Build.TryPlace(TowerNamed(i % 2 == 0 ? "Cannon" : "Archer"), spots[i]);
                gm.Build.SelectTower(t);
                for (int u = 0; u < 5; u++) gm.Build.UpgradeSelected();
            }
            gm.Build.ClearSelection();

            gm.SkipToWave(20);
            gm.StartWave();
            Assert.AreEqual(20, gm.WaveNumber);
            float start = Time.realtimeSinceStartup;
            while (gm.State == GameState.Fighting && Time.realtimeSinceStartup - start < 120f) yield return null;

            Assert.IsTrue(gm.BossIncoming, "Clearing wave 20 should bring the boss warning");
            Assert.AreNotEqual(GameState.Won, gm.State, "The game is not won until the boss is beaten");
            Assert.Greater(gm.BossCountdown, 0f);

            // The countdown sends the boss on its own.
            start = Time.realtimeSinceStartup;
            while (gm.BossIncoming && Time.realtimeSinceStartup - start < 30f) yield return null;
            Assert.IsTrue(gm.IsBossWave);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1, Monster.Active.Count, "The boss comes alone");
            Assert.AreEqual("Monster King", Monster.Active[0].Data.displayName);

            var king = Monster.Active[0];
            float kingWalked = 0f, pathLength = 0f;
            for (int i = 1; i < gm.Map.PathPoints.Count; i++) pathLength += Vector3.Distance(gm.Map.PathPoints[i - 1], gm.Map.PathPoints[i]);
            start = Time.realtimeSinceStartup;
            while (!gm.IsOver && Time.realtimeSinceStartup - start < 180f)
            {
                if (king != null) kingWalked = king.Distance;
                yield return null;
            }
            Assert.IsTrue(gm.IsOver);
            Debug.Log($"[Round3] Boss fight vs 10 maxed towers ended {gm.State}, lives {gm.Lives}, boss walked {kingWalked:0.0} of {pathLength:0.0}");
        }

        [UnityTest]
        public IEnumerator FinalBoss_HealthPerDifficulty()
        {
            for (int i = 0; i < gm.Level.difficulties.Count; i++)
            {
                gm.StartNewGame(1, i);
                yield return null;
                yield return null;
                gm = GameManager.Instance;
                gm.StartBossWaveForTest();
                yield return null;
                var king = Monster.Active.Single(m => m.Data.isBoss);
                Debug.Log($"[Round3] Monster King on {gm.Difficulty.name}: {king.MaxHealth:0} health");
                float before = king.Data.health * gm.HealthMultiplier(gm.TotalWaves);
                float expected = gm.Difficulty.name == "Easy" ? before : before * 1.75f;
                Assert.AreEqual(expected, king.MaxHealth, 1f, gm.Difficulty.name);
            }
            GameManager.DifficultyChoice = -1;
            GameManager.LayoutChoice = -1;
        }

        [UnityTest]
        public IEnumerator Golem_SplitsOnWaves10And15Only()
        {
            int SplitFor(int wave) => gm.Level.waves[wave - 1].groups.Where(g => g.monster.displayName == "Golem").Select(g => g.splitCount).Single();
            Assert.AreEqual(0, SplitFor(5), "Wave 5's Golem stays whole");
            Assert.AreEqual(2, SplitFor(10));
            Assert.AreEqual(3, SplitFor(15));

            // Kill a wave-15 Golem half way along the path: 3 Little Golems appear there with wave-15 health.
            gm.SkipToWave(15);
            var golemData = gm.Level.waves[14].groups.First(g => g.monster.displayName == "Golem").monster;
            Assert.IsNotNull(golemData.splitInto, "Golem needs a Split Into monster");
            gm.StartWave();
            yield return null;
            foreach (var m in Monster.Active.ToList()) Object.Destroy(m.gameObject);
            yield return null;
            int aliveBefore = gm.MonstersAlive;

            var golem = new GameObject("Test Golem").AddComponent<Monster>();
            float mult = gm.Level.HealthMultiplier(15);
            golem.Init(golemData, gm.Map.PathPoints, mult, 12f);
            golem.SplitCount = 3;
            yield return null;
            Vector3 where = golem.transform.position;
            golem.TakeDamage(1e9f);
            yield return null;

            var littles = Monster.Active.Where(m => m.Data == golemData.splitInto).ToList();
            Assert.AreEqual(3, littles.Count, "Wave 15's Golem breaks into 3");
            foreach (var l in littles)
            {
                Assert.Less(Vector3.Distance(l.transform.position, where), 1.6f, "Little Golems appear where the Golem fell");
                Assert.AreEqual(golemData.splitInto.health * mult, l.MaxHealth, 0.01f, "They get the wave's health boost");
                Assert.AreEqual(2, l.SplitCount, "On wave 15 each Little Golem breaks again, into 2");
            }
            // Destroy one Little Golem: 2 Tiny Golems appear, and they don't split.
            var tinyData = golemData.splitInto.splitInto;
            Assert.IsNotNull(tinyData, "Little Golem needs a Split Into monster");
            littles[0].TakeDamage(1e9f);
            yield return null;
            var tinies = Monster.Active.Where(m => m.Data == tinyData).ToList();
            Assert.AreEqual(2, tinies.Count);
            Assert.IsTrue(tinies.All(t => t.SplitCount == 0));
            Assert.GreaterOrEqual(gm.MonstersAlive, aliveBefore + 3 - 1, "The wave counts the Little Golems, so it isn't cleared until they're gone");

            yield return new WaitForSeconds(0.6f);
            PlaythroughTests.TakeScreenshot("playtest-golem-split.png");
            gm.SetPaused(true);
            yield return null;
            PlaythroughTests.TakeScreenshot("playtest-pause-menu.png");
            gm.SetPaused(false);
        }

        [UnityTest]
        public IEnumerator FinalBoss_ReachingTheCityEndsTheGame()
        {
            gm.TestSpeedMultiplier = 20f;
            gm.ApplyTimeScale();
            gm.SkipToWave(20);
            // No towers: wave 15 costs lives, then the boss walks in.
            gm.AddGold(0);
            gm.StartWave();
            float start = Time.realtimeSinceStartup;
            while (!gm.IsOver && Time.realtimeSinceStartup - start < 120f)
            {
                if (gm.BossIncoming) gm.StartWave(); // Space: face it now
                yield return null;
            }
            Assert.AreEqual(GameState.Lost, gm.State);
        }

        Tower PlaceAt(TowerData data, Vector2Int preferred)
        {
            if (!gm.IsUnlocked(data)) gm.SkipToWave(data.unlockWave);
            var spots = PlaythroughTests.BestBuildSpots(gm);
            var cell = gm.Map.CanBuild(preferred) ? preferred : spots[0];
            var t = gm.Build.TryPlace(data, cell);
            Assert.IsNotNull(t);
            return t;
        }

        /// <summary>
        /// A tough test Grunt at a position. It walks very slowly downwards on a long private path,
        /// so it stays put unless still is false (then it walks at normal speed, still on that path).
        /// </summary>
        Monster SpawnStill(Vector3 pos, bool still = true)
        {
            var grunt = Object.Instantiate(gm.Level.waves[0].groups[0].monster);
            if (still) grunt.speed = 0.01f;
            var m = new GameObject("Test Monster").AddComponent<Monster>();
            m.Init(grunt, new[] { pos, pos + Vector3.down * 100f }, 100f, 0f);
            m.transform.position = pos;
            return m;
        }
    }

    static class TestExtensions
    {
        public static T Also<T>(this T obj, System.Action<T> action) { action(obj); return obj; }
    }
}
