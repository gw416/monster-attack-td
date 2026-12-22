using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;

namespace MonsterAttackTD.EditorTools
{
    /// <summary>
    /// Creates the first-playtest content: tower, monster, wave and level assets, and the Main scene.
    /// Existing assets are kept, so re-running never overwrites numbers you have tuned.
    /// Menu: Monster Attack TD > Create Playtest Content.
    /// Command line: -executeMethod MonsterAttackTD.EditorTools.PlaytestSetup.Run
    /// </summary>
    public static class PlaytestSetup
    {
        const string DataRoot = "Assets/Data";
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string UnlitSpriteMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        [MenuItem("Monster Attack TD/Create Playtest Content")]
        public static void Run()
        {
            var archer = Tower("Archer", t =>
            {
                t.displayName = "Archer"; t.description = "Steady arrows at one monster at a time. Cheap, quick to build and a good all-rounder."; t.role = "Cheap all-rounder";
                t.cost = 50; t.damage = 10; t.range = 2.5f; t.fireRate = 1f; t.splashRadius = 0;
                t.projectileSpeed = 12; t.projectileSize = 0.12f; t.projectileColor = new Color(1f, 0.95f, 0.8f);
                t.baseColor = new Color32(0x7A, 0x52, 0x2E, 0xFF); t.topColor = new Color32(0xE2, 0xB8, 0x6A, 0xFF);
            });
            var cannon = Tower("Cannon", t =>
            {
                t.displayName = "Cannon"; t.description = "Slow explosive shells that hurt every monster within 1 tile of where they land. Great against packs."; t.role = "Groups of enemies (splash damage)";
                t.look = TowerLook.Cannon;
                t.cost = 100; t.damage = 25; t.range = 2f; t.fireRate = 0.5f; t.splashRadius = 1f;
                t.projectileSpeed = 7; t.projectileSize = 0.22f; t.projectileColor = new Color(0.1f, 0.1f, 0.1f);
                t.baseColor = new Color32(0x4A, 0x4D, 0x55, 0xFF); t.topColor = new Color32(0x2A, 0x2C, 0x33, 0xFF);
            });

            var grunt = Monster("Grunt", m =>
            {
                m.displayName = "Grunt"; m.description = "The basic monster. Slow and steady, and comes in big groups."; m.health = 40; m.speed = 1f; m.goldOnKill = 5; m.livesLost = 1;
                m.color = new Color32(0xB8, 0x43, 0x3A, 0xFF); m.size = 0.5f;
            });
            var runner = Monster("Runner", m =>
            {
                m.displayName = "Runner"; m.description = "Twice as fast as a Grunt but fragile. Catches up with the pack."; m.look = MonsterLook.Runner; m.health = 25; m.speed = 2f; m.goldOnKill = 6; m.livesLost = 1;
                m.color = new Color32(0xF0, 0xA8, 0x30, 0xFF); m.size = 0.38f;
            });

            // Waves 1-3 follow the design doc. Waves 4-5 use only Grunts and Runners,
            // since Swarmlings and Brutes come after the first playtest.
            var waves = new List<WaveData>
            {
                Wave(1, new SpawnGroup { monster = grunt, count = 8, spacing = 0.8f }),
                Wave(2, new SpawnGroup { monster = grunt, count = 12, spacing = 0.8f }),
                Wave(3, new SpawnGroup { monster = grunt, count = 6, spacing = 0.8f },
                        new SpawnGroup { monster = runner, count = 6, spacing = 0.8f, delayBefore = 1f }),
                Wave(4, new SpawnGroup { monster = runner, count = 8, spacing = 0.5f },
                        new SpawnGroup { monster = grunt, count = 10, spacing = 0.6f, delayBefore = 1f }),
                Wave(5, new SpawnGroup { monster = grunt, count = 12, spacing = 0.6f },
                        new SpawnGroup { monster = runner, count = 12, spacing = 0.4f, delayBefore = 0.5f },
                        new SpawnGroup { monster = grunt, count = 6, spacing = 0.5f }),
            };

            var level = Asset<LevelData>($"{DataRoot}/Level01.asset", l =>
            {
                l.width = 16; l.height = 9;
                l.waypoints = new List<Vector2Int>
                {
                    new Vector2Int(-1, 6), new Vector2Int(3, 6), new Vector2Int(3, 2), new Vector2Int(7, 2),
                    new Vector2Int(7, 7), new Vector2Int(11, 7), new Vector2Int(11, 3), new Vector2Int(15, 3),
                };
                l.rocks = new List<Vector2Int> { new Vector2Int(1, 1), new Vector2Int(5, 8), new Vector2Int(9, 0), new Vector2Int(14, 7) };
                l.water = new List<Vector2Int> { new Vector2Int(0, 1), new Vector2Int(0, 2), new Vector2Int(13, 6), new Vector2Int(14, 6) };
                l.startingGold = 150; l.startingLives = 20;
                l.waveBonusBase = 20; l.waveBonusPerWave = 5; l.sellRefund = 0.7f;
                l.healthGrowthPerWave = 0.12f;
                l.towers = new List<TowerData> { archer, cannon };
                l.waves = waves;
            });

            ApplyRound3(level, archer, cannon, grunt, runner);
            ApplyRound4(level);
            ApplyRound5(level);
            ApplyRound6(level);
            ApplyRound7(level);
            ApplyRound8(level);
            ApplyRound9(level);
            ApplyRound10(level);

            // Save first: creating a new scene unloads unsaved in-memory assets.
            AssetDatabase.SaveAssets();
            CreateScene(AssetDatabase.GetAssetPath(level));
            AssetDatabase.SaveAssets();
            Debug.Log("[PlaytestSetup] Playtest content ready.");
        }

        /// <summary>
        /// Round 3 content: Sniper, Trebuchet and Wizard towers, the Golem mini boss and the Monster King,
        /// and 15 waves. Runs once per level (tracked by LevelData.contentVersion), so later tuning is kept.
        /// </summary>
        static void ApplyRound3(LevelData level, TowerData archer, TowerData cannon, MonsterData grunt, MonsterData runner)
        {
            if (level.contentVersion >= 3) return;

            var sniper = Tower("Sniper", t =>
            {
                t.displayName = "Sniper"; t.description = "Huge hits from very far away, but only one shot every 4 seconds. Aims at the strongest monster first."; t.role = "Long range, heavy hits, very slow";
                t.look = TowerLook.Sniper; t.defaultTargeting = TargetMode.Strongest;
                t.cost = 125; t.damage = 70; t.range = 6.5f; t.fireRate = 0.25f;
                t.projectileSpeed = 28; t.projectileSize = 0.12f; t.projectileColor = new Color(1f, 0.97f, 0.85f);
                t.baseColor = new Color(0.45f, 0.33f, 0.2f); t.topColor = new Color(0.3f, 0.5f, 0.25f);
            });
            var trebuchet = Tower("Trebuchet", t =>
            {
                t.displayName = "Trebuchet"; t.description = "Hurls a boulder that rolls in a straight line, hitting every monster on its path once."; t.role = "Boulders roll in a line, hitting every monster on the way";
                t.look = TowerLook.Trebuchet;
                t.cost = 200; t.damage = 40; t.range = 5f; t.fireRate = 0.3f; t.pierce = true; t.pierceWidth = 0.5f;
                t.projectileSpeed = 5.5f; t.projectileSize = 0.3f; t.projectileColor = new Color(0.55f, 0.52f, 0.5f);
                t.baseColor = new Color(0.6f, 0.42f, 0.22f); t.topColor = new Color(0.45f, 0.3f, 0.15f);
            });
            var wizard = Tower("Wizard", t =>
            {
                t.displayName = "Wizard"; t.description = "Magic bolts. Pick one school for good: Fire (big single hits), Lightning (chains between monsters) or Water (slowing puddles). Each school levels up 3 times."; t.role = "Magic: pick Fire, Lightning or Water and level it up";
                t.look = TowerLook.Wizard; t.hasElements = true;
                t.cost = 250; t.damage = 18; t.range = 3f; t.fireRate = 1f;
                t.projectileSpeed = 9; t.projectileSize = 0.16f; t.projectileColor = new Color(0.8f, 0.6f, 1f);
                t.baseColor = new Color(0.42f, 0.4f, 0.55f); t.topColor = new Color(0.4f, 0.25f, 0.75f);
            });

            var golem = Monster("Golem", m =>
            {
                m.displayName = "Golem"; m.description = "Mini boss on waves 5, 10 and 15, tougher each time. Very slow with a lot of health. Upgrade your towers before it comes."; m.look = MonsterLook.Golem; m.isBoss = true;
                m.health = 500; m.speed = 0.5f; m.goldOnKill = 75; m.livesLost = 5;
                m.color = new Color(0.55f, 0.52f, 0.48f); m.size = 0.95f;
            });
            var king = Monster("MonsterKing", m =>
            {
                m.displayName = "Monster King"; m.description = "The final boss. Marches alone after wave 15. If he reaches your city, it falls, however many lives you have left."; m.look = MonsterLook.King; m.isBoss = true;
                m.health = 2200; m.speed = 0.32f; m.goldOnKill = 0; m.livesLost = 999;
                m.color = new Color(0.45f, 0.15f, 0.55f); m.size = 1.35f;
            });

            SpawnGroup G(int n, float gap, float delay = 0f) => new SpawnGroup { monster = grunt, count = n, spacing = gap, delayBefore = delay };
            SpawnGroup R(int n, float gap, float delay = 0f) => new SpawnGroup { monster = runner, count = n, spacing = gap, delayBefore = delay };
            SpawnGroup Golem(float delay) => new SpawnGroup { monster = golem, count = 1, spacing = 1f, delayBefore = delay };

            level.waves = new List<WaveData>
            {
                SetWave(1, null, G(8, 0.8f)),
                SetWave(2, null, G(12, 0.8f)),
                SetWave(3, null, G(6, 0.8f), R(6, 0.8f, 1f)),
                SetWave(4, null, R(8, 0.5f), G(10, 0.6f, 1f)),
                SetWave(5, "A Golem approaches! Point your strongest towers at it.", G(10, 0.7f), Golem(1.5f)),
                SetWave(6, null, R(12, 0.45f), G(8, 0.6f)),
                SetWave(7, null, G(16, 0.55f), R(8, 0.45f)),
                SetWave(8, "Runners! Lots of them.", R(20, 0.35f)),
                SetWave(9, null, G(18, 0.5f), R(12, 0.4f)),
                SetWave(10, "A stronger Golem approaches!", G(12, 0.5f), R(10, 0.4f), Golem(1f)),
                SetWave(11, null, G(24, 0.45f)),
                SetWave(12, null, R(16, 0.35f), G(16, 0.45f)),
                SetWave(13, null, R(15, 0.3f), R(15, 0.3f, 2f), G(10, 0.45f)),
                SetWave(14, null, G(25, 0.4f), R(20, 0.3f)),
                SetWave(15, "The mightiest Golem leads the last wave!", G(20, 0.4f), R(20, 0.3f), Golem(1f)),
            };
            level.bossWave = Asset<WaveData>($"{DataRoot}/Waves/FinalBoss.asset", w => { });
            level.bossWave.groups = new List<SpawnGroup> { new SpawnGroup { monster = king, count = 1, spacing = 1f } };
            level.bossWarning = "THE MONSTER KING HAS ARRIVED!";
            level.bossCountdown = 12f;
            EditorUtility.SetDirty(level.bossWave);

            level.towers = new List<TowerData> { archer, cannon, sniper, trebuchet, wizard };
            level.contentVersion = 3;
            EditorUtility.SetDirty(level);
        }

        /// <summary>
        /// Round 4: the Golem breaks into 2 Little Golems on wave 10 and 3 on wave 15 (wave 5's Golem stays whole).
        /// </summary>
        static void ApplyRound4(LevelData level)
        {
            if (level.contentVersion >= 4) return;
            var golem = AssetDatabase.LoadAssetAtPath<MonsterData>($"{DataRoot}/Monsters/Golem.asset");
            var little = Monster("LittleGolem", m =>
            {
                m.displayName = "Little Golem"; m.look = MonsterLook.Golem;
                m.description = "Breaks off a Golem on waves 10 and 15. Smaller and quicker, but still tough.";
                m.health = 120; m.speed = 0.75f; m.goldOnKill = 15; m.livesLost = 2;
                m.color = new Color(0.62f, 0.6f, 0.56f); m.size = 0.6f;
            });
            if (golem != null)
            {
                golem.splitInto = little;
                golem.description = "Mini boss on waves 5, 10 and 15, tougher each time. On wave 10 it breaks into 2 Little Golems when destroyed, and on wave 15 into 3.";
                EditorUtility.SetDirty(golem);
            }
            void SetSplit(int waveNumber, int count)
            {
                if (level.waves.Count < waveNumber) return;
                var wave = level.waves[waveNumber - 1];
                foreach (var g in wave.groups)
                    if (g.monster == golem) g.splitCount = count;
                EditorUtility.SetDirty(wave);
            }
            SetSplit(10, 2);
            SetSplit(15, 3);
            level.contentVersion = 4;
            EditorUtility.SetDirty(level);
        }

        /// <summary>
        /// Round 5: tower unlocks (Sniper and Trebuchet from wave 5 at 200 gold, Wizard from wave 10),
        /// Golems cost 6 lives and Little Golems 3, waves 16-20 (the King is wave 21), and a gentler Water Wizard.
        /// </summary>
        static void ApplyRound5(LevelData level)
        {
            if (level.contentVersion >= 5) return;
            TowerData T(string n) => AssetDatabase.LoadAssetAtPath<TowerData>($"{DataRoot}/Towers/{n}.asset");
            MonsterData M(string n) => AssetDatabase.LoadAssetAtPath<MonsterData>($"{DataRoot}/Monsters/{n}.asset");

            var sniper = T("Sniper"); sniper.unlockWave = 5; sniper.cost = 200; EditorUtility.SetDirty(sniper);
            var trebuchet = T("Trebuchet"); trebuchet.unlockWave = 5; trebuchet.cost = 200; EditorUtility.SetDirty(trebuchet);
            var wizard = T("Wizard"); wizard.unlockWave = 10;
            wizard.waterPuddleSeconds = 2f; wizard.waterSlowLinger = 0.5f; wizard.waterPuddleEvery = 3;
            EditorUtility.SetDirty(wizard);

            var golem = M("Golem"); golem.livesLost = 6;
            golem.description = "Mini boss on waves 5, 10, 15 and 20, tougher each time. It breaks into 2 Little Golems on wave 10, and 3 on waves 15 and 20.";
            EditorUtility.SetDirty(golem);
            var little = M("LittleGolem"); little.livesLost = 3;
            little.description = "Breaks off a Golem on waves 10, 15 and 20. Smaller and quicker, but still tough.";
            EditorUtility.SetDirty(little);
            var grunt = M("Grunt"); var runner = M("Runner");
            var king = M("MonsterKing");
            // He now arrives after wave 20, when health has grown more: keep him about as tough as before.
            king.health = 1400;
            king.description = "The final boss. Marches alone after wave 20. If he reaches your city, it falls, however many lives you have left.";
            EditorUtility.SetDirty(king);

            SpawnGroup G(int n, float gap, float delay = 0f) => new SpawnGroup { monster = grunt, count = n, spacing = gap, delayBefore = delay };
            SpawnGroup R(int n, float gap, float delay = 0f) => new SpawnGroup { monster = runner, count = n, spacing = gap, delayBefore = delay };
            SpawnGroup Golem(float delay, int split) => new SpawnGroup { monster = golem, count = 1, spacing = 1f, delayBefore = delay, splitCount = split };

            while (level.waves.Count > 15) level.waves.RemoveAt(level.waves.Count - 1);
            level.waves.Add(SetWave(16, null, G(22, 0.4f), R(18, 0.3f)));
            level.waves.Add(SetWave(17, "A stampede of Runners!", R(30, 0.25f)));
            level.waves.Add(SetWave(18, null, G(30, 0.35f), R(15, 0.3f)));
            level.waves.Add(SetWave(19, null, G(25, 0.35f), R(25, 0.25f), R(10, 0.2f, 1f)));
            level.waves.Add(SetWave(20, "Two Golems lead the last wave!", G(20, 0.35f), R(20, 0.25f), Golem(1f, 3), Golem(4f, 3)));
            level.waves[14].announcement = "The mightiest Golem yet!";
            EditorUtility.SetDirty(level.waves[14]);

            level.contentVersion = 5;
            EditorUtility.SetDirty(level);
        }

        /// <summary>Round 6: three path layouts (short = hard, medium, long = easy) and three difficulties.</summary>
        static void ApplyRound6(LevelData level)
        {
            if (level.contentVersion >= 6) return;
            List<Vector2Int> V(params int[] xy)
            {
                var list = new List<Vector2Int>();
                for (int i = 0; i + 1 < xy.Length; i += 2) list.Add(new Vector2Int(xy[i], xy[i + 1]));
                return list;
            }
            level.layouts = new List<MapLayout>
            {
                new MapLayout
                {
                    name = "Short path", hint = "Hard: monsters reach the city fast",
                    waypoints = V(-1, 4, 5, 4, 5, 6, 10, 6, 10, 3, 15, 3),
                    rocks = V(2, 1, 8, 8, 13, 7, 1, 7), water = V(12, 0, 13, 0, 0, 8),
                },
                new MapLayout
                {
                    name = "Medium path", hint = "Normal: the classic map",
                    waypoints = new List<Vector2Int>(level.waypoints),
                    rocks = new List<Vector2Int>(level.rocks), water = new List<Vector2Int>(level.water),
                },
                new MapLayout
                {
                    name = "Long path", hint = "Easy: a winding road gives towers more time",
                    waypoints = V(-1, 7, 2, 7, 2, 1, 5, 1, 5, 7, 8, 7, 8, 1, 11, 1, 11, 7, 13, 7, 13, 4, 15, 4),
                    rocks = V(0, 4, 10, 4, 15, 8), water = V(14, 0, 15, 0, 0, 0),
                },
            };
            level.defaultLayout = 1;
            level.difficulties = new List<DifficultySetting>
            {
                new DifficultySetting { name = "Hard", lives = 10, gold = 100 },
                new DifficultySetting { name = "Normal", lives = 15, gold = 150 },
                new DifficultySetting { name = "Easy", lives = 20, gold = 150 },
            };
            level.defaultDifficulty = 1;
            // Normal now has 15 lives: monsters toughen a little slower (11% a wave, was 12%) to make up for it.
            level.healthGrowthPerWave = 0.11f;
            var king = AssetDatabase.LoadAssetAtPath<MonsterData>($"{DataRoot}/Monsters/MonsterKing.asset");
            if (king != null) { king.health = 1650; EditorUtility.SetDirty(king); }
            level.contentVersion = 6;
            EditorUtility.SetDirty(level);
        }

        /// <summary>Round 7: Swarmlings, Brutes, Bats and Healers join the waves.</summary>
        static void ApplyRound7(LevelData level)
        {
            if (level.contentVersion >= 7) return;
            var swarm = Monster("Swarmling", m =>
            {
                m.displayName = "Swarmling"; m.look = MonsterLook.Swarmling;
                m.description = "Tiny buzzing beetles that come in big, fast packs. Splash damage sweeps them up.";
                m.health = 10; m.speed = 1.9f; m.goldOnKill = 2; m.livesLost = 1;
                m.color = new Color(0.3f, 0.68f, 0.42f); m.size = 0.3f;
            });
            var brute = Monster("Brute", m =>
            {
                m.displayName = "Brute"; m.look = MonsterLook.Brute;
                m.description = "A slow ogre in iron armour. Each hit loses 4 damage, so weak, fast shots barely scratch it.";
                m.health = 120; m.speed = 0.7f; m.goldOnKill = 14; m.livesLost = 2; m.armor = 4f;
                m.color = new Color(0.55f, 0.62f, 0.36f); m.size = 0.68f;
            });
            var bat = Monster("Bat", m =>
            {
                m.displayName = "Bat"; m.look = MonsterLook.Bat; m.flies = true;
                m.description = "Flies straight from the cave to your city, ignoring the path. Guard the middle of the map.";
                m.health = 35; m.speed = 1.5f; m.goldOnKill = 8; m.livesLost = 1;
                m.color = new Color(0.4f, 0.28f, 0.5f); m.size = 0.45f;
            });
            var healer = Monster("Healer", m =>
            {
                m.displayName = "Healer"; m.look = MonsterLook.Healer;
                m.description = "Every second, heals the monsters around it (and itself) a little. Take it out first!";
                m.health = 70; m.speed = 0.85f; m.goldOnKill = 12; m.livesLost = 1; m.healPerSecond = 0.12f; m.healRadius = 1.6f;
                m.color = new Color(0.25f, 0.45f, 0.78f); m.size = 0.5f;
            });

            void Add(int wave, string announcement, params SpawnGroup[] groups)
            {
                if (level.waves.Count < wave) return;
                var w = level.waves[wave - 1];
                if (announcement != null) w.announcement = announcement;
                w.groups.AddRange(groups);
                EditorUtility.SetDirty(w);
            }
            SpawnGroup S(int n, float delay = 1f) => new SpawnGroup { monster = swarm, count = n, spacing = 0.12f, delayBefore = delay };
            SpawnGroup B(int n, float gap = 1.2f, float delay = 1f) => new SpawnGroup { monster = brute, count = n, spacing = gap, delayBefore = delay };
            SpawnGroup F(int n, float gap = 0.7f, float delay = 1f) => new SpawnGroup { monster = bat, count = n, spacing = gap, delayBefore = delay };
            SpawnGroup H(int n, float gap = 1.5f, float delay = 0.5f) => new SpawnGroup { monster = healer, count = n, spacing = gap, delayBefore = delay };

            Add(3, "Swarmlings! Tiny, fast, and lots of them.", S(8));
            Add(6, null, S(15));
            Add(7, "Brutes wear armour: weak hits barely scratch them.", B(3));
            Add(9, "Bats fly straight for the city!", F(6));
            Add(11, "Healers mend the monsters around them. Take them out first!", B(3), H(1));
            Add(12, null, F(10));
            Add(13, null, S(20), H(2));
            Add(14, null, B(5), F(8));
            Add(16, null, H(4), B(6));
            Add(17, null, F(14, 0.5f));
            Add(18, null, S(30));
            Add(19, null, B(5), H(3), F(8));
            Add(20, null, B(4));

            level.contentVersion = 7;
            EditorUtility.SetDirty(level);
        }

        /// <summary>Round 8: Tiny Golems, the King's Swarmlings on Hard, and Fire Wizard patches.</summary>
        static void ApplyRound8(LevelData level)
        {
            if (level.contentVersion >= 8) return;
            var tiny = Monster("TinyGolem", m =>
            {
                m.displayName = "Tiny Golem"; m.look = MonsterLook.Golem;
                m.description = "Breaks off a Little Golem on waves 15 and 20. Small and quick.";
                m.health = 45; m.speed = 1f; m.goldOnKill = 6; m.livesLost = 1;
                m.color = new Color(0.62f, 0.6f, 0.58f); m.size = 0.42f;
            });
            var little = AssetDatabase.LoadAssetAtPath<MonsterData>($"{DataRoot}/Monsters/LittleGolem.asset");
            if (little != null)
            {
                little.splitInto = tiny;
                little.description = "Breaks off a Golem on waves 10, 15 and 20. On waves 15 and 20 it breaks again, into 2 Tiny Golems.";
                EditorUtility.SetDirty(little);
            }
            var golem = AssetDatabase.LoadAssetAtPath<MonsterData>($"{DataRoot}/Monsters/Golem.asset");
            if (golem != null)
            {
                golem.description = "Mini boss on waves 5, 10, 15 and 20, tougher each time. It breaks into 2 Little Golems on wave 10, and 3 on waves 15 and 20, which break again.";
                EditorUtility.SetDirty(golem);
            }
            var king = AssetDatabase.LoadAssetAtPath<MonsterData>($"{DataRoot}/Monsters/MonsterKing.asset");
            if (king != null)
            {
                king.description = "The final boss. Marches after wave 20, and on Hard calls Swarmlings to his side. If he reaches your city, it falls.";
                EditorUtility.SetDirty(king);
            }
            level.bossSummon = AssetDatabase.LoadAssetAtPath<MonsterData>($"{DataRoot}/Monsters/Swarmling.asset");
            level.bossSummonCount = 4;
            level.bossSummonEvery = 8f;
            foreach (var d in level.difficulties) d.bossSummons = d.name == "Hard";

            var wizard = AssetDatabase.LoadAssetAtPath<TowerData>($"{DataRoot}/Towers/Wizard.asset");
            if (wizard != null)
            {
                wizard.description = "Magic bolts. Pick one school for good: Fire (big hits; every 3rd sets the ground burning), Lightning (chains between monsters) or Water (slowing puddles). Each school levels up 3 times.";
                EditorUtility.SetDirty(wizard);
            }
            level.contentVersion = 8;
            EditorUtility.SetDirty(level);
        }

        /// <summary>Round 9: Hard starts with Normal's gold; its monsters toughen faster instead.</summary>
        static void ApplyRound9(LevelData level)
        {
            if (level.contentVersion >= 9) return;
            foreach (var d in level.difficulties)
            {
                d.healthGrowthPerWave = -1f;
                if (d.name == "Hard") { d.gold = 150; d.healthGrowthPerWave = 0.12f; }
            }
            // A gentler first wave, so two well-placed Archers can hold it on any path.
            if (level.waves.Count > 0 && level.waves[0].groups.Count > 0)
            {
                var first = level.waves[0].groups[0];
                first.count = 6;
                first.spacing = 1.2f;
                EditorUtility.SetDirty(level.waves[0]);
            }
            level.contentVersion = 9;
            EditorUtility.SetDirty(level);
        }

        /// <summary>Round 10: the Monster King has 75% more health on Normal and Hard; Easy is unchanged.</summary>
        static void ApplyRound10(LevelData level)
        {
            if (level.contentVersion >= 10) return;
            foreach (var d in level.difficulties) d.bossHealthMultiplier = d.name == "Easy" ? 1f : 1.75f;
            level.contentVersion = 10;
            EditorUtility.SetDirty(level);
        }

        /// <summary>Creates the wave asset if needed and sets its monsters (used by content updates only).</summary>
        static WaveData SetWave(int number, string announcement, params SpawnGroup[] groups)
        {
            var wave = Asset<WaveData>($"{DataRoot}/Waves/Wave{number:00}.asset", w => { });
            wave.announcement = announcement;
            wave.groups = new List<SpawnGroup>(groups);
            EditorUtility.SetDirty(wave);
            return wave;
        }

        static void CreateScene(string levelPath)
        {
            if (File.Exists(ScenePath))
            {
                Debug.Log($"[PlaytestSetup] {ScenePath} already exists; leaving it as is.");
                SetBuildScenes();
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.5f; // 9 tile rows + room for the top and bottom bars
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x1B, 0x22, 0x1A, 0xFF);
            camGo.transform.position = new Vector3(0, 0, -10);
            cam.GetUniversalAdditionalCameraData();

            var lightGo = new GameObject("Global Light 2D");
            var light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            var module = esGo.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();

            var level = AssetDatabase.LoadAssetAtPath<LevelData>(levelPath);
            var gameGo = new GameObject("Game");
            var gm = gameGo.AddComponent<GameManager>();
            var so = new SerializedObject(gm);
            so.FindProperty("level").objectReferenceValue = level;
            so.FindProperty("spriteMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(UnlitSpriteMaterial);
            so.ApplyModifiedPropertiesWithoutUndo();
            if (so.FindProperty("spriteMaterial").objectReferenceValue == null)
                Debug.LogWarning($"[PlaytestSetup] Could not find {UnlitSpriteMaterial}; sprites will use the default material.");

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            SetBuildScenes();
        }

        static void SetBuildScenes()
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static TowerData Tower(string name, System.Action<TowerData> fill) => Asset($"{DataRoot}/Towers/{name}.asset", fill);
        static MonsterData Monster(string name, System.Action<MonsterData> fill) => Asset($"{DataRoot}/Monsters/{name}.asset", fill);

        static WaveData Wave(int number, params SpawnGroup[] groups)
            => Asset<WaveData>($"{DataRoot}/Waves/Wave{number:00}.asset", w => w.groups = new List<SpawnGroup>(groups));

        /// <summary>Loads the asset if it exists; otherwise creates it and fills in the starting values.</summary>
        static T Asset<T>(string path, System.Action<T> fill) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var asset = ScriptableObject.CreateInstance<T>();
            fill(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
