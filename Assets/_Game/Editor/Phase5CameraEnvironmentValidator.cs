using System.IO;
using HillRacing.Camera;
using HillRacing.Configuration;
using HillRacing.Environment;
using HillRacing.Environment.Clouds;
using HillRacing.Environment.Decorations;
using HillRacing.Environment.Parallax;
using HillRacing.Environment.Vegetation;
using UnityEditor;
using UnityEngine;

namespace HillRacing.Editor
{
    public static class Phase5CameraEnvironmentValidator
    {
        private const string CameraConfigPath = "Assets/_Game/ScriptableObjects/Cameras/Camera_Countryside_Default.asset";
        private const string EnvironmentConfigPath = "Assets/_Game/ScriptableObjects/Environments/Environment_Countryside_Default.asset";
        private const string EnvironmentPrefabPath = "Assets/_Game/Prefabs/Environments/Environment_Countryside.prefab";
        private const string CameraPrefabPath = "Assets/_Game/Prefabs/Cameras/GameplayCamera.prefab";

        private static readonly string[] RequiredArtwork =
        {
            "Assets/_Game/Art/Environments/Countryside/Sky/SPR_ENV_Countryside_SkyGradient.png",
            "Assets/_Game/Art/Environments/Countryside/Clouds/SPR_ENV_Countryside_Cloud_01.png",
            "Assets/_Game/Art/Environments/Countryside/Clouds/SPR_ENV_Countryside_Cloud_02.png",
            "Assets/_Game/Art/Environments/Countryside/Clouds/SPR_ENV_Countryside_Cloud_03.png",
            "Assets/_Game/Art/Environments/Countryside/Clouds/SPR_ENV_Countryside_Cloud_04.png",
            "Assets/_Game/Art/Environments/Countryside/Mountains/SPR_ENV_Countryside_DistantMountains.png",
            "Assets/_Game/Art/Environments/Countryside/Hills/SPR_ENV_Countryside_FarHills.png",
            "Assets/_Game/Art/Environments/Countryside/Hills/SPR_ENV_Countryside_NearHills.png",
            "Assets/_Game/Art/Environments/Countryside/Trees/SPR_ENV_Countryside_Tree_Large.png",
            "Assets/_Game/Art/Environments/Countryside/Trees/SPR_ENV_Countryside_Tree_Medium.png",
            "Assets/_Game/Art/Environments/Countryside/Trees/SPR_ENV_Countryside_Tree_Small.png",
            "Assets/_Game/Art/Environments/Countryside/Bushes/SPR_ENV_Countryside_Bush_01.png",
            "Assets/_Game/Art/Environments/Countryside/Bushes/SPR_ENV_Countryside_Bush_02.png",
            "Assets/_Game/Art/Environments/Countryside/Decorations/SPR_ENV_Countryside_GrassCluster.png",
            "Assets/_Game/Art/Environments/Countryside/Decorations/SPR_ENV_Countryside_Flowers.png",
            "Assets/_Game/Art/Environments/Countryside/Decorations/SPR_ENV_Countryside_Stone.png"
        };

        [MenuItem("Tools/Hill Racing/Validate Phase 5 Camera & Environment")]
        public static void ValidateFromMenu()
        {
            bool passed = RunValidation(logResults: true);
            string summary = passed
                ? "Phase 5 Camera & Environment validation PASSED with zero errors."
                : "Phase 5 Camera & Environment validation FAILED. Review Console errors for details.";

            EditorUtility.DisplayDialog("Hill Racing — Phase 5 Validation", summary, "OK");
        }

        public static bool RunValidation(bool logResults)
        {
            bool passed = Phase4TerrainValidator.RunValidation(logResults);
            passed &= ValidateCameraConfig(logResults);
            passed &= ValidateEnvironmentConfig(logResults);
            passed &= ValidateArtworkAndImporters(logResults);
            passed &= ValidatePrefabs(logResults);

            if (logResults)
            {
                if (passed)
                {
                    Debug.Log("[HillRacing][Validator] Phase 5 Camera & Environment validation PASSED.");
                }
                else
                {
                    Debug.LogError("[HillRacing][Validator] Phase 5 Camera & Environment validation FAILED.");
                }
            }

            return passed;
        }

        private static bool ValidateCameraConfig(bool logResults)
        {
            CameraConfig config = AssetDatabase.LoadAssetAtPath<CameraConfig>(CameraConfigPath);
            if (config == null)
            {
                LogErrorIf(logResults, $"Missing CameraConfig at '{CameraConfigPath}'.");
                return false;
            }

            if (!config.Validate(out string error))
            {
                LogErrorIf(logResults, $"Invalid CameraConfig '{CameraConfigPath}': {error}");
                return false;
            }

            return true;
        }

        private static bool ValidateEnvironmentConfig(bool logResults)
        {
            EnvironmentConfig config = AssetDatabase.LoadAssetAtPath<EnvironmentConfig>(EnvironmentConfigPath);
            if (config == null)
            {
                LogErrorIf(logResults, $"Missing EnvironmentConfig at '{EnvironmentConfigPath}'.");
                return false;
            }

            if (!config.Validate(out string error))
            {
                LogErrorIf(logResults, $"Invalid EnvironmentConfig '{EnvironmentConfigPath}': {error}");
                return false;
            }

            bool passed = true;
            if (config.SkyGradientSprite == null) { passed = false; LogErrorIf(logResults, "EnvironmentConfig.SkyGradientSprite is unassigned."); }
            if (config.CloudSprites == null || config.CloudSprites.Length < 3) { passed = false; LogErrorIf(logResults, "EnvironmentConfig requires at least 3 cloud sprite variants."); }
            if (config.DistantMountains.tileSprite == null) { passed = false; LogErrorIf(logResults, "EnvironmentConfig.DistantMountains.tileSprite is unassigned."); }
            if (config.FarHills.tileSprite == null) { passed = false; LogErrorIf(logResults, "EnvironmentConfig.FarHills.tileSprite is unassigned."); }
            if (config.NearHills.tileSprite == null) { passed = false; LogErrorIf(logResults, "EnvironmentConfig.NearHills.tileSprite is unassigned."); }
            if (config.BackgroundTreeSprites == null || config.BackgroundTreeSprites.Length < 3) { passed = false; LogErrorIf(logResults, "EnvironmentConfig requires 3 tree sprite variants."); }
            if (config.BackgroundBushSprites == null || config.BackgroundBushSprites.Length < 1) { passed = false; LogErrorIf(logResults, "EnvironmentConfig requires bush sprites."); }
            if (config.TerrainDecorationSprites == null || config.TerrainDecorationSprites.Length < 1) { passed = false; LogErrorIf(logResults, "EnvironmentConfig requires terrain decoration sprites."); }
            return passed;
        }

        private static bool ValidateArtworkAndImporters(bool logResults)
        {
            bool passed = true;
            foreach (string path in RequiredArtwork)
            {
                if (!File.Exists(path))
                {
                    passed = false;
                    LogErrorIf(logResults, $"Missing Phase 5 sprite asset: '{path}'.");
                    continue;
                }

                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null || importer.textureType != TextureImporterType.Sprite)
                {
                    passed = false;
                    LogErrorIf(logResults, $"Phase 5 artwork '{path}' must be imported as Sprite (2D and UI).");
                }
            }

            return passed;
        }

        private static bool ValidatePrefabs(bool logResults)
        {
            bool passed = true;

            GameObject envPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnvironmentPrefabPath);
            if (envPrefab == null)
            {
                passed = false;
                LogErrorIf(logResults, $"Missing prefab at '{EnvironmentPrefabPath}'.");
            }
            else
            {
                if (envPrefab.GetComponent<EnvironmentController>() == null) { passed = false; LogErrorIf(logResults, "Environment_Countryside.prefab missing EnvironmentController."); }
                if (envPrefab.GetComponent<ParallaxController>() == null) { passed = false; LogErrorIf(logResults, "Environment_Countryside.prefab missing ParallaxController."); }
                if (envPrefab.GetComponentInChildren<CloudController>(true) == null) { passed = false; LogErrorIf(logResults, "Environment_Countryside.prefab missing CloudController."); }
                if (envPrefab.GetComponentInChildren<VegetationController>(true) == null) { passed = false; LogErrorIf(logResults, "Environment_Countryside.prefab missing VegetationController."); }
                if (envPrefab.GetComponentInChildren<TerrainDecorationSpawner>(true) == null) { passed = false; LogErrorIf(logResults, "Environment_Countryside.prefab missing TerrainDecorationSpawner."); }
                if (envPrefab.GetComponentsInChildren<BackgroundTileRepeater>(true).Length < 3) { passed = false; LogErrorIf(logResults, "Environment_Countryside.prefab requires 3 BackgroundTileRepeaters."); }
                if (envPrefab.GetComponentInChildren<Collider2D>(true) != null) { passed = false; LogErrorIf(logResults, "Environment_Countryside.prefab must not contain physics Collider2D components."); }
            }

            GameObject camPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CameraPrefabPath);
            if (camPrefab == null)
            {
                passed = false;
                LogErrorIf(logResults, $"Missing prefab at '{CameraPrefabPath}'.");
            }
            else
            {
                if (camPrefab.GetComponent<UnityEngine.Camera>() == null) { passed = false; LogErrorIf(logResults, "GameplayCamera.prefab missing Camera."); }
                if (camPrefab.GetComponent<GameplayCameraController>() == null) { passed = false; LogErrorIf(logResults, "GameplayCamera.prefab missing GameplayCameraController."); }
                if (camPrefab.GetComponent<CameraTargetProvider>() == null) { passed = false; LogErrorIf(logResults, "GameplayCamera.prefab missing CameraTargetProvider."); }
            }

            return passed;
        }

        private static void LogErrorIf(bool enabled, string message)
        {
            if (enabled)
            {
                Debug.LogError($"[HillRacing][Validator] {message}");
            }
        }
    }
}
