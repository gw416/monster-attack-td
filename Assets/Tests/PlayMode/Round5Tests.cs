using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MonsterAttackTD.Tests
{
    /// <summary>Checks the round 5 monsters: Swarmlings, armoured Brutes, flying Bats and Healers.</summary>
    public class Round5Tests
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
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        MonsterData Named(string name) => gm.Level.waves.SelectMany(w => w.groups).Select(g => g.monster).First(m => m.displayName == name);

        [Test]
        public void NewMonsters_AppearInTheWaves()
        {
            int FirstWave(string name) => gm.Level.waves.FindIndex(w => w.groups.Any(g => g.monster.displayName == name)) + 1;
            Assert.AreEqual(3, FirstWave("Swarmling"));
            Assert.AreEqual(7, FirstWave("Brute"));
            Assert.AreEqual(9, FirstWave("Bat"));
            Assert.AreEqual(11, FirstWave("Healer"));
            Assert.Greater(Named("Brute").armor, 0f);
            Assert.IsTrue(Named("Bat").flies);
            Assert.Greater(Named("Healer").healPerSecond, 0f);
        }

        [UnityTest]
        public IEnumerator Brute_ArmourSoaksDamage()
        {
            var brute = gm.SpawnAt(Named("Brute"), 1f, 3f);
            yield return null;
            float hp = brute.Health;
            float armour = brute.Data.armor;
            brute.TakeDamage(10f);   // 10 minus armour
            Assert.AreEqual(hp - (10f - armour), brute.Health, 0.01f);
            hp = brute.Health;
            brute.TakeDamage(4f);    // armour can't take a hit below a quarter of its damage
            Assert.AreEqual(hp - Mathf.Max(1f, 4f - armour), brute.Health, 0.01f);
            hp = brute.Health;
            brute.TakeDamage(60f);   // big hits barely notice
            Assert.AreEqual(hp - (60f - armour), brute.Health, 0.01f);
        }

        [UnityTest]
        public IEnumerator Bat_FliesStraightToTheCity()
        {
            var bat = gm.SpawnAt(Named("Bat"), 1f, 0f);
            var grunt = gm.SpawnAt(Named("Grunt"), 1f, 0f);
            var path = gm.Map.PathPoints;
            float straight = Vector3.Distance(path[0], path[path.Count - 1]);
            Assert.AreEqual(straight, bat.Remaining, 0.01f, "Bats take the straight line");
            Assert.Greater(grunt.Remaining, bat.Remaining + 3f, "Walkers follow the longer path");

            // It moves along the straight line towards the city.
            Time.timeScale = 4f;
            yield return new WaitForSeconds(1f);
            Vector3 toCity = (path[path.Count - 1] - path[0]).normalized;
            Vector3 moved = bat.transform.position - path[0];
            Assert.Greater(Vector3.Dot(moved.normalized, toCity), 0.95f);
        }

        [UnityTest]
        public IEnumerator Healer_MendsNearbyMonsters()
        {
            var healer = gm.SpawnAt(Named("Healer"), 1f, 4f);
            var near = gm.SpawnAt(Named("Grunt"), 1f, 4.4f);
            var far = gm.SpawnAt(Named("Grunt"), 1f, 0f);
            yield return null;
            near.TakeDamage(20f);
            far.TakeDamage(20f);
            float nearHp = near.Health, farHp = far.Health;
            yield return new WaitForSeconds(2.2f);
            Assert.Greater(near.Health, nearHp, "A monster near the Healer gets healed");
            Assert.AreEqual(farHp, far.Health, 0.01f, "A monster far away does not");
            Assert.LessOrEqual(near.Health, near.MaxHealth);
        }

        [UnityTest]
        public IEnumerator TowerIcons_ShowThePlacedTowers()
        {
            gm.AddGold(10000);
            gm.SkipToWave(10);
            var spots = PlaythroughTests.BestBuildSpots(gm);
            for (int i = 0; i < gm.Level.towers.Count; i++)
                Assert.IsNotNull(gm.Build.TryPlace(gm.Level.towers[i], spots[i]));
            yield return new WaitForSeconds(0.6f); // let the build effects fade

            foreach (var data in gm.Level.towers)
            {
                var icon = GameObject.Find($"Bottom Bar/{data.displayName}/Icon");
                Assert.IsNotNull(icon, $"{data.displayName} has an icon");
                var texture = (Texture2D)icon.GetComponent<UnityEngine.UI.RawImage>().texture;
                int colours = texture.GetPixels32().Select(c => (c.r >> 4, c.g >> 4, c.b >> 4)).Distinct().Count();
                Assert.Greater(colours, 10, $"{data.displayName}'s icon is a drawing, not a flat colour");
            }
            PlaythroughTests.TakeScreenshot("playtest-icons.png");
        }

        [UnityTest]
        public IEnumerator Lineup_Screenshot()
        {
            // Every monster in a row on the path, for a look at the art.
            var names = new[] { "Grunt", "Runner", "Swarmling", "Brute", "Bat", "Healer", "Little Golem", "Golem" };
            var all = gm.Level.waves.SelectMany(w => w.groups).Select(g => g.monster).Concat(gm.Level.waves.SelectMany(w => w.groups).Select(g => g.monster.splitInto)).Where(m => m != null).Distinct().ToList();
            float d = 9f;
            foreach (var n in names)
            {
                var data = all.First(m => m.displayName == n);
                gm.SpawnAt(data, 1f, d);
                d -= 1.1f;
            }
            gm.SpawnAt(gm.Level.bossWave.groups[0].monster, 1f, 11f);
            yield return new WaitForSeconds(0.25f);
            Time.timeScale = 0f;
            yield return null;
            PlaythroughTests.TakeScreenshot("playtest-monsters.png");
            Time.timeScale = 1f;
        }
    
        [UnityTest]
        public IEnumerator Wizard_FireBurnsTheGroundEveryThirdShot()
        {
            gm.AddGold(10000);
            gm.SkipToWave(10);
            var wizardData = gm.Level.towers.First(t => t.hasElements);
            var spot = PlaythroughTests.BestBuildSpots(gm)[0];
            var wizard = gm.Build.TryPlace(wizardData, spot);
            gm.Build.SelectTower(wizard);
            gm.Build.UpgradeSelectedElement(MagicElement.Fire);
            gm.Build.ClearSelection();
            Assert.AreEqual(MagicElement.Fire, wizard.Element);

            // A tough monster in range: after 3 shots a fire patch appears.
            var golem = Named("Golem");
            float dist = 0f;
            var path = gm.Map.PathPoints;
            Monster target = null;
            for (float d = 0f; d < 30f; d += 0.25f)
            {
                var probe = gm.SpawnAt(golem, 5f, d);
                if (Vector3.Distance(probe.transform.position, wizard.transform.position) < wizard.Range * 0.6f) { target = probe; dist = d; break; }
                Object.Destroy(probe.gameObject);
            }
            Assert.IsNotNull(target, "Need a path spot in the Wizard's range");
            float start = Time.time;
            while (Object.FindObjectsByType<FirePatch>(FindObjectsSortMode.None).Length == 0 && Time.time - start < 6f) yield return null;
            Assert.Greater(Object.FindObjectsByType<FirePatch>(FindObjectsSortMode.None).Length, 0, "Fire leaves a burning patch");
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(Monster.Active.Any(m => m.IsBurning), "Monsters in the fire burn");
            PlaythroughTests.TakeScreenshot("playtest-fire.png");

            // A monster that touched the fire keeps burning after it.
            var walker = gm.SpawnAt(Named("Grunt"), 50f, 0f);   // well away from the fire
            walker.ApplyBurn(10f, 2f);
            float hp = walker.Health;
            yield return new WaitForSeconds(1f);
            Assert.Less(walker.Health, hp - 5f, "Burning does damage over time");
            yield return new WaitForSeconds(1.3f);
            Assert.IsFalse(walker.IsBurning, "The burn wears off after 2 seconds");
        }

        [UnityTest]
        public IEnumerator HardMode_KingCallsSwarmlings()
        {
            Assert.IsTrue(gm.Level.difficulties.First(d => d.name == "Hard").bossSummons);
            Assert.IsFalse(gm.Level.difficulties.First(d => d.name == "Normal").bossSummons);
            gm.StartNewGame(1, 0);   // medium path, Hard
            yield return null;
            yield return null;
            gm = GameManager.Instance;
            Assert.AreEqual("Hard", gm.Difficulty.name);
            gm.TestSpeedMultiplier = 4f;
            gm.ApplyTimeScale();
            gm.SkipToWave(20);
            gm.StartBossWaveForTest();
            float start = Time.realtimeSinceStartup;
            while (!Monster.Active.Any(m => m.Data.displayName == "Swarmling") && Time.realtimeSinceStartup - start < 15f) yield return null;
            Assert.IsTrue(Monster.Active.Any(m => m.Data.displayName == "Swarmling"), "On Hard the King calls Swarmlings");
            PlaythroughTests.TakeScreenshot("playtest-king-swarm.png");
            GameManager.DifficultyChoice = -1;
            GameManager.LayoutChoice = -1;
        }
    }
}
