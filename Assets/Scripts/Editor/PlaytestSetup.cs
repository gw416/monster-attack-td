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
                t.displayName = "Archer"; t.role = "Cheap all-rounder";
                t.cost = 50; t.damage = 10; t.range = 3; t.fireRate = 1f; t.splashRadius = 0;
                t.projectileSpeed = 12; t.projectileSize = 0.12f; t.projectileColor = new Color(1f, 0.95f, 0.8f);
                t.baseColor = new Color32(0x7A, 0x52, 0x2E, 0xFF); t.topColor = new Color32(0xE2, 0xB8, 0x6A, 0xFF);
            });
            var cannon = Tower("Cannon", t =>
            {
                t.displayName = "Cannon"; t.role = "Groups of enemies (splash damage)";
                t.look = TowerLook.Cannon;
                t.cost = 100; t.damage = 25; t.range = 2.5f; t.fireRate = 0.5f; t.splashRadius = 1f;
                t.projectileSpeed = 7; t.projectileSize = 0.22f; t.projectileColor = new Color(0.1f, 0.1f, 0.1f);
                t.baseColor = new Color32(0x4A, 0x4D, 0x55, 0xFF); t.topColor = new Color32(0x2A, 0x2C, 0x33, 0xFF);
            });

            var grunt = Monster("Grunt", m =>
            {
                m.displayName = "Grunt"; m.health = 40; m.speed = 1f; m.goldOnKill = 5; m.livesLost = 1;
                m.color = new Color32(0xB8, 0x43, 0x3A, 0xFF); m.size = 0.5f;
            });
            var runner = Monster("Runner", m =>
            {
                m.displayName = "Runner"; m.look = MonsterLook.Runner; m.health = 25; m.speed = 2f; m.goldOnKill = 6; m.livesLost = 1;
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

            // Save first: creating a new scene unloads unsaved in-memory assets.
            AssetDatabase.SaveAssets();
            CreateScene(AssetDatabase.GetAssetPath(level));
            AssetDatabase.SaveAssets();
            Debug.Log("[PlaytestSetup] Playtest content ready.");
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
