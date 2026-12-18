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
        public void Level_HasFiveTowersFifteenWavesAndABoss()
        {
            CollectionAssert.AreEqual(new[] { "Archer", "Cannon", "Sniper", "Trebuchet", "Wizard" }, gm.Level.towers.Select(t => t.displayName).ToArray());
            Assert.AreEqual(15, gm.TotalWaves);
            foreach (int w in new[] { 5, 10, 15 })
                Assert.IsTrue(gm.Level.waves[w - 1].groups.Any(g => g.monster.displayName == "Golem"), $"Wave {w} should have a Golem");
            Assert.IsFalse(gm.Level.waves[3].groups.Any(g => g.monster.displayName == "Golem"), "Wave 4 should not have a Golem");
            Assert.IsNotNull(gm.Level.bossWave);
            Assert.AreEqual("Monster King", gm.Level.bossWave.groups[0].monster.displayName);

            // Golems get tougher each time (monster health grows per wave).
            Assert.Less(gm.Level.HealthMultiplier(5), gm.Level.HealthMultiplier(10));
            Assert.Less(gm.Level.HealthMultiplier(10), gm.Level.HealthMultiplier(15));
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
        public IEnumerator Wizard_ElementsHaveTheirOwnUpgradeTracks()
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

            gm.Build.UpgradeSelectedElement(MagicElement.Water);
            Assert.AreEqual(MagicElement.Water, wizard.Element, "A newly unlocked school is put to use straight away");
            gm.Build.UseSelectedElement(MagicElement.Fire);
            Assert.AreEqual(MagicElement.Fire, wizard.Element, "Switching back to an unlocked school is free");
            gm.Build.UpgradeSelectedElement(MagicElement.Water);
            Assert.AreEqual(MagicElement.Fire, wizard.Element, "Levelling another school does not switch away");
            Assert.AreEqual(2, wizard.ElementLevel(MagicElement.Fire));
            Assert.AreEqual(2, wizard.ElementLevel(MagicElement.Water));
            Assert.AreEqual(0, wizard.ElementLevel(MagicElement.Lightning));

            for (int i = 0; i < 5; i++) gm.Build.UpgradeSelectedElement(MagicElement.Fire);
            Assert.AreEqual(wizard.Data.elementMaxLevel, wizard.ElementLevel(MagicElement.Fire), "Each school stops at its max level");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Wizard_WaterLeavesASlowingPuddleForFourSeconds()
        {
            var puddle = WaterPuddle.Create(Vector3.zero, 1f, 4f, 0.45f, 1f);
            var m = SpawnStill(Vector3.zero, still: false);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(m.IsSlowed);
            Assert.AreEqual(m.Data.speed * 0.55f, m.CurrentSpeed, 0.01f);
            yield return new WaitForSeconds(4.2f);
            Assert.IsTrue(puddle == null, "The puddle should dry up after 4 seconds");
            yield return new WaitForSeconds(1.2f);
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

            gm.SkipToWave(15);
            gm.StartWave();
            Assert.AreEqual(15, gm.WaveNumber);
            float start = Time.realtimeSinceStartup;
            while (gm.State == GameState.Fighting && Time.realtimeSinceStartup - start < 120f) yield return null;

            Assert.IsTrue(gm.BossIncoming, "Clearing wave 15 should bring the boss warning");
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
        public IEnumerator FinalBoss_ReachingTheCityEndsTheGame()
        {
            gm.TestSpeedMultiplier = 20f;
            gm.ApplyTimeScale();
            gm.SkipToWave(15);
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
}
