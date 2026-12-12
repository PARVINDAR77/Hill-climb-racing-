using System.Collections.Generic;
using System.IO;
using HillRacing.Configuration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HillRacing.Editor
{
    /// <summary>
    /// Idempotent Unity Editor automation commands for setting up, validating,
    /// and extending gameplay vehicles and stages without overwriting existing custom assets.
    /// </summary>
    public static class HillRacingEditorTools
    {
        private const string GameplayScenePath = "Assets/_Game/Scenes/Gameplay.unity";
        private const string BaseVehiclePrefabPath = "Assets/_Game/Prefabs/Vehicles/Vehicle_Jeep.prefab";
        private const string BaseTerrainConfigPath = "Assets/_Game/ScriptableObjects/Stages/Terrain_Countryside_Default.asset";
        private const string BaseEnvironmentConfigPath = "Assets/_Game/ScriptableObjects/Environments/Environment_Countryside_Default.asset";
        private const string BaseEnvironmentPrefabPath = "Assets/_Game/Prefabs/Environments/Environment_Countryside.prefab";

        private static readonly string[] RequiredFolders =
        {
            "Assets/_Game/Art/Vehicles",
            "Assets/_Game/Art/Characters",
            "Assets/_Game/Art/Terrain",
            "Assets/_Game/Art/Backgrounds",
            "Assets/_Game/Art/UI",
            "Assets/_Game/Art/Effects",
            "Assets/_Game/Audio/Music",
            "Assets/_Game/Audio/SFX",
            "Assets/_Game/Scenes",
            "Assets/_Game/Prefabs/Vehicles",
            "Assets/_Game/Prefabs/Terrain",
            "Assets/_Game/Prefabs/Collectibles",
            "Assets/_Game/Prefabs/Environments",
            "Assets/_Game/Prefabs/UI",
            "Assets/_Game/Prefabs/Effects",
            "Assets/_Game/ScriptableObjects/Vehicles",
            "Assets/_Game/ScriptableObjects/Stages",
            "Assets/_Game/ScriptableObjects/Environments",
            "Assets/_Game/ScriptableObjects/Configuration",
            "Assets/_Game/ScriptableObjects/Gameplay",
            "Assets/_Game/Materials",
            "Assets/_Game/PhysicsMaterials"
        };

        private static readonly (int Index, string Name)[] RequiredPhysicsLayers =
        {
            (6, "Ground"),
            (7, "VehicleBody"),
            (8, "VehicleWheel"),
            (9, "Driver"),
            (10, "Collectible"),
            (11, "Hazard"),
            (12, "Trigger")
        };

        [MenuItem("Tools/Hill Racing/Setup Gameplay", priority = 20)]
        public static void SetupGameplay()
        {
            int foldersCreated = EnsureRequiredFolders();
            int layersEnsured = EnsurePhysicsLayers();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            List<string> validationErrors = RunCompleteProjectValidation(logIndividualPhases: false);
            if (File.Exists(GameplayScenePath) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
            }

            if (validationErrors.Count == 0)
            {
                Debug.Log($"[HillRacing][Setup] Setup Gameplay complete. Folders created: {foldersCreated}, layers verified/updated: {layersEnsured}. Project validation PASSED (0 errors).");
            }
            else
            {
                Debug.LogWarning($"[HillRacing][Setup] Setup Gameplay finished with {validationErrors.Count} validation warning/error(s):\n - " + string.Join("\n - ", validationErrors));
            }
        }

        [MenuItem("Tools/Hill Racing/Validate Project", priority = 21)]
        public static void ValidateProject()
        {
            List<string> errors = RunCompleteProjectValidation(logIndividualPhases: true);
            if (errors.Count == 0)
            {
                Debug.Log("[HillRacing][Validate Project] ALL PHASES + PREFABS + SCENES PASSED WITH 0 ERRORS.");
            }
            else
            {
                Debug.LogError($"[HillRacing][Validate Project] FAILED with {errors.Count} error(s):\n - " + string.Join("\n - ", errors));
            }
        }

        [MenuItem("Tools/Hill Racing/Create Vehicle", priority = 22)]
        public static void CreateVehicleTemplate()
        {
            EnsureRequiredFolders();

            string configPath = AssetDatabase.GenerateUniqueAssetPath("Assets/_Game/ScriptableObjects/Vehicles/Vehicle_Custom_Config.asset");
            string prefabPath = AssetDatabase.GenerateUniqueAssetPath("Assets/_Game/Prefabs/Vehicles/Vehicle_Custom.prefab");

            GameObject createdPrefab = null;
            if (File.Exists(BaseVehiclePrefabPath))
            {
                AssetDatabase.CopyAsset(BaseVehiclePrefabPath, prefabPath);
                createdPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            }

            string baseName = Path.GetFileNameWithoutExtension(configPath);
            string vehicleId = baseName.ToLowerInvariant().Replace("_config", string.Empty);

            VehicleConfig config = VehicleConfig.CreateRuntimeInstance(
                id: vehicleId,
                name: baseName.Replace('_', ' '),
                maxForwardSpeed: 11.2f,
                maxMotorSpeed: 1950f,
                maxMotorTorque: 215f);

            AssetDatabase.CreateAsset(config, configPath);

            if (createdPrefab != null)
            {
                SerializedObject configSo = new SerializedObject(config);
                SerializedProperty prefabProp = configSo.FindProperty("vehiclePrefab");
                if (prefabProp != null)
                {
                    prefabProp.objectReferenceValue = createdPrefab;
                    configSo.ApplyModifiedPropertiesWithoutUndo();
                }

                EditorUtility.SetDirty(config);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = config;
            EditorGUIUtility.PingObject(config);

            Debug.Log($"[HillRacing][Create Vehicle] Created non-destructive vehicle template: Config='{configPath}', Prefab='{prefabPath}'. Assign custom sprites and register it in ContentCatalog.asset.");
        }

        [MenuItem("Tools/Hill Racing/Create Stage", priority = 23)]
        public static void CreateStageTemplate()
        {
            EnsureRequiredFolders();

            string terrainPath = AssetDatabase.GenerateUniqueAssetPath("Assets/_Game/ScriptableObjects/Stages/Terrain_Custom_Default.asset");
            string envPath = AssetDatabase.GenerateUniqueAssetPath("Assets/_Game/ScriptableObjects/Environments/Environment_Custom_Default.asset");
            string stagePath = AssetDatabase.GenerateUniqueAssetPath("Assets/_Game/ScriptableObjects/Stages/Stage_Custom.asset");

            TerrainConfig terrainConfig = null;
            if (File.Exists(BaseTerrainConfigPath))
            {
                AssetDatabase.CopyAsset(BaseTerrainConfigPath, terrainPath);
                terrainConfig = AssetDatabase.LoadAssetAtPath<TerrainConfig>(terrainPath);
            }

            EnvironmentConfig envConfig = null;
            if (File.Exists(BaseEnvironmentConfigPath))
            {
                AssetDatabase.CopyAsset(BaseEnvironmentConfigPath, envPath);
                envConfig = AssetDatabase.LoadAssetAtPath<EnvironmentConfig>(envPath);
            }

            string baseName = Path.GetFileNameWithoutExtension(stagePath);
            string stageId = baseName.ToLowerInvariant();
            StageConfig stageConfig = StageConfig.CreateRuntimeInstance(
                id: stageId,
                name: baseName.Replace('_', ' '),
                cost: 5000,
                gravity: -9.81f,
                terrain: terrainConfig,
                env: envConfig);

            AssetDatabase.CreateAsset(stageConfig, stagePath);

            GameObject baseEnvPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BaseEnvironmentPrefabPath);
            if (baseEnvPrefab != null)
            {
                SerializedObject stageSo = new SerializedObject(stageConfig);
                SerializedProperty envPrefabProp = stageSo.FindProperty("environmentPrefab");
                if (envPrefabProp != null)
                {
                    envPrefabProp.objectReferenceValue = baseEnvPrefab;
                    stageSo.ApplyModifiedPropertiesWithoutUndo();
                }

                EditorUtility.SetDirty(stageConfig);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = stageConfig;
            EditorGUIUtility.PingObject(stageConfig);

            Debug.Log($"[HillRacing][Create Stage] Created non-destructive stage template: Stage='{stagePath}', Terrain='{terrainPath}', Environment='{envPath}'. Assign unique biome materials and register it in ContentCatalog.asset.");
        }

        public static List<string> RunCompleteProjectValidation(bool logIndividualPhases)
        {
            List<string> errors = new List<string>();

            if (!Phase1FoundationValidator.RunValidation(logIndividualPhases))
            {
                errors.Add("Phase 1 Foundation validation reported issues.");
            }

            if (!Phase2StartupValidator.RunValidation(logIndividualPhases))
            {
                errors.Add("Phase 2 Splash & Loading validation reported issues.");
            }

            if (!Phase3VehicleValidator.RunValidation(logIndividualPhases))
            {
                errors.Add("Phase 3 Vehicle Physics validation reported issues.");
            }

            if (!Phase4TerrainValidator.RunValidation(logIndividualPhases))
            {
                errors.Add("Phase 4 Endless Terrain validation reported issues.");
            }

            if (!Phase5CameraEnvironmentValidator.RunValidation(logIndividualPhases))
            {
                errors.Add("Phase 5 Camera & Environment validation reported issues.");
            }

            List<string> fullGameErrors = Phase6To15Validators.ValidateAll();
            if (fullGameErrors != null && fullGameErrors.Count > 0)
            {
                errors.AddRange(fullGameErrors);
            }

            // Verify zero missing scripts across all prefabs under Assets/_Game/Prefabs
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Prefabs" });
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    continue;
                }

                int missingCount = CountMissingScriptsRecursive(prefab);
                if (missingCount > 0)
                {
                    errors.Add($"Prefab '{path}' has {missingCount} missing script component(s).");
                }
            }

            // Verify required Build Settings scenes are present and enabled
            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
            string[] requiredBuildScenes =
            {
                "Assets/_Game/Scenes/Bootstrap.unity",
                "Assets/_Game/Scenes/MainMenu.unity",
                "Assets/_Game/Scenes/Gameplay.unity"
            };

            for (int r = 0; r < requiredBuildScenes.Length; r++)
            {
                bool foundEnabled = false;
                for (int b = 0; b < buildScenes.Length; b++)
                {
                    if (buildScenes[b].enabled && buildScenes[b].path == requiredBuildScenes[r])
                    {
                        foundEnabled = true;
                        break;
                    }
                }

                if (!foundEnabled)
                {
                    errors.Add($"Scene '{requiredBuildScenes[r]}' is missing or disabled in EditorBuildSettings.");
                }
            }

            return errors;
        }

        private static int CountMissingScriptsRecursive(GameObject root)
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root);
            Transform t = root.transform;
            for (int i = 0; i < t.childCount; i++)
            {
                count += CountMissingScriptsRecursive(t.GetChild(i).gameObject);
            }

            return count;
        }

        private static int EnsureRequiredFolders()
        {
            int created = 0;
            for (int i = 0; i < RequiredFolders.Length; i++)
            {
                string folder = RequiredFolders[i];
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                    created++;
                }
            }

            return created;
        }

        private static int EnsurePhysicsLayers()
        {
            Object[] tagAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagAssets == null || tagAssets.Length == 0)
            {
                return 0;
            }

            SerializedObject tagManager = new SerializedObject(tagAssets[0]);
            SerializedProperty layersProp = tagManager.FindProperty("layers");
            if (layersProp == null || !layersProp.isArray)
            {
                return 0;
            }

            int updated = 0;
            for (int i = 0; i < RequiredPhysicsLayers.Length; i++)
            {
                int idx = RequiredPhysicsLayers[i].Index;
                string expectedName = RequiredPhysicsLayers[i].Name;
                if (idx >= layersProp.arraySize)
                {
                    continue;
                }

                SerializedProperty layerProp = layersProp.GetArrayElementAtIndex(idx);
                if (string.IsNullOrEmpty(layerProp.stringValue))
                {
                    layerProp.stringValue = expectedName;
                    updated++;
                }
            }

            if (updated > 0)
            {
                tagManager.ApplyModifiedPropertiesWithoutUndo();
            }

            return updated;
        }
    }
}
