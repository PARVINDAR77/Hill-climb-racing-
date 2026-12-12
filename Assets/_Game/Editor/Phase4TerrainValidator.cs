using System;
using System.IO;
using System.Linq;
using HillRacing.Configuration;
using HillRacing.Terrain.Streaming;
using UnityEditor;
using UnityEngine;

namespace HillRacing.Editor
{
    public static class Phase4TerrainValidator
    {
        private const string TerrainConfigPath = "Assets/_Game/ScriptableObjects/Stages/Terrain_Countryside_Default.asset";
        private const string ChunkPrefabPath = "Assets/_Game/Prefabs/Terrain/TerrainChunk.prefab";
        private const string SoilMaterialPath = "Assets/_Game/Materials/Terrain/MAT_Countryside_Soil.mat";
        private const string GrassMaterialPath = "Assets/_Game/Materials/Terrain/MAT_Countryside_Grass.mat";
        private const string SoilTexturePath = "Assets/_Game/Art/Terrain/Countryside/Soil/TEX_TER_Countryside_Soil.png";
        private const string GrassTexturePath = "Assets/_Game/Art/Terrain/Countryside/Grass/TEX_TER_Countryside_Grass.png";
        private const string GameplayScenePath = "Assets/_Game/Scenes/Gameplay.unity";
        private const string DevTerrainScenePath = "Assets/_Game/Scenes/Development/TerrainGenerationTest.unity";

        [MenuItem("Tools/Hill Racing/Validate Phase 4 Endless Terrain")]
        public static void ValidateFromMenu()
        {
            bool passed = RunValidation(logResults: true);
            string summary = passed
                ? "Phase 4 Endless Terrain validation PASSED with zero errors."
                : "Phase 4 Endless Terrain validation FAILED. Review Console errors for details.";

            EditorUtility.DisplayDialog("Hill Racing — Phase 4 Validation", summary, "OK");
        }

        public static bool RunValidation(bool logResults)
        {
            bool passed = Phase3VehicleValidator.RunValidation(logResults);
            passed &= ValidateTexturesAndMaterials(logResults);
            passed &= ValidateTerrainConfig(logResults);
            passed &= ValidateTerrainChunkPrefab(logResults);
            passed &= ValidateScenes(logResults);

            if (logResults)
            {
                if (passed)
                {
                    Debug.Log("[HillRacing][Validator] Phase 4 Endless Terrain validation PASSED.");
                }
                else
                {
                    Debug.LogError("[HillRacing][Validator] Phase 4 Endless Terrain validation FAILED.");
                }
            }

            return passed;
        }

        private static bool ValidateTexturesAndMaterials(bool logResults)
        {
            bool passed = true;

            passed &= ValidateRepeatingTexture(SoilTexturePath, requireWrapVRepeat: true, logResults);
            passed &= ValidateRepeatingTexture(GrassTexturePath, requireWrapVRepeat: false, logResults);
            passed &= ValidateMaterial(SoilMaterialPath, logResults);
            passed &= ValidateMaterial(GrassMaterialPath, logResults);

            return passed;
        }

        private static bool ValidateRepeatingTexture(string path, bool requireWrapVRepeat, bool logResults)
        {
            if (!File.Exists(path))
            {
                LogErrorIf(logResults, $"Missing terrain texture asset: '{path}'.");
                return false;
            }

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                LogErrorIf(logResults, $"TextureImporter unavailable for '{path}'.");
                return false;
            }

            bool passed = true;
            if (importer.wrapModeU != TextureWrapMode.Repeat)
            {
                passed = false;
                LogErrorIf(logResults, $"Terrain texture '{path}' must use WrapModeU = Repeat.");
            }

            if (requireWrapVRepeat && importer.wrapModeV != TextureWrapMode.Repeat)
            {
                passed = false;
                LogErrorIf(logResults, $"Soil texture '{path}' must use WrapModeV = Repeat.");
            }

            return passed;
        }

        private static bool ValidateMaterial(string path, bool logResults)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                LogErrorIf(logResults, $"Missing terrain material at '{path}'.");
                return false;
            }

            if (mat.shader == null || mat.shader.name.Contains("Error"))
            {
                LogErrorIf(logResults, $"Terrain material '{path}' has a missing or error shader.");
                return false;
            }

            return true;
        }

        private static bool ValidateTerrainConfig(bool logResults)
        {
            TerrainConfig config = AssetDatabase.LoadAssetAtPath<TerrainConfig>(TerrainConfigPath);
            if (config == null)
            {
                LogErrorIf(logResults, $"Missing TerrainConfig at '{TerrainConfigPath}'.");
                return false;
            }

            if (!config.Validate(out string error))
            {
                LogErrorIf(logResults, $"Invalid TerrainConfig '{TerrainConfigPath}': {error}");
                return false;
            }

            bool passed = true;
            if (config.SoilMaterial == null)
            {
                passed = false;
                LogErrorIf(logResults, "Terrain_Countryside_Default.SoilMaterial is unassigned.");
            }

            if (config.GrassMaterial == null)
            {
                passed = false;
                LogErrorIf(logResults, "Terrain_Countryside_Default.GrassMaterial is unassigned.");
            }

            if (config.GroundPhysicsMaterial == null)
            {
                passed = false;
                LogErrorIf(logResults, "Terrain_Countryside_Default.GroundPhysicsMaterial is unassigned.");
            }

            return passed;
        }

        private static bool ValidateTerrainChunkPrefab(bool logResults)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChunkPrefabPath);
            if (prefab == null)
            {
                LogErrorIf(logResults, $"Missing or invalid prefab at '{ChunkPrefabPath}'.");
                return false;
            }

            bool passed = true;
            if (prefab.GetComponent<TerrainChunk>() == null)
            {
                passed = false;
                LogErrorIf(logResults, "TerrainChunk.prefab root is missing TerrainChunk component.");
            }

            Transform soil = prefab.transform.Find("SoilMesh");
            if (soil == null || soil.GetComponent<MeshFilter>() == null || soil.GetComponent<MeshRenderer>() == null)
            {
                passed = false;
                LogErrorIf(logResults, "TerrainChunk.prefab requires child 'SoilMesh' with MeshFilter and MeshRenderer.");
            }

            Transform grass = prefab.transform.Find("GrassSurface");
            if (grass == null || grass.GetComponent<MeshFilter>() == null || grass.GetComponent<MeshRenderer>() == null)
            {
                passed = false;
                LogErrorIf(logResults, "TerrainChunk.prefab requires child 'GrassSurface' with MeshFilter and MeshRenderer.");
            }

            Transform colObj = prefab.transform.Find("GroundCollider");
            if (colObj == null)
            {
                passed = false;
                LogErrorIf(logResults, "TerrainChunk.prefab requires child 'GroundCollider'.");
            }
            else
            {
                EdgeCollider2D edge = colObj.GetComponent<EdgeCollider2D>();
                if (edge == null)
                {
                    passed = false;
                    LogErrorIf(logResults, "TerrainChunk GroundCollider is missing EdgeCollider2D.");
                }
                else if (edge.isTrigger)
                {
                    passed = false;
                    LogErrorIf(logResults, "TerrainChunk GroundCollider must not be a trigger.");
                }

                int expectedGroundLayer = LayerMask.NameToLayer("Ground");
                if (expectedGroundLayer < 0 || colObj.gameObject.layer != expectedGroundLayer)
                {
                    passed = false;
                    LogErrorIf(logResults, $"TerrainChunk GroundCollider must be on layer Ground ({expectedGroundLayer}).");
                }

                Rigidbody2D rb = colObj.GetComponent<Rigidbody2D>();
                if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
                {
                    passed = false;
                    LogErrorIf(logResults, "TerrainChunk GroundCollider must not use a Dynamic Rigidbody2D.");
                }
            }

            return passed;
        }

        private static bool ValidateScenes(bool logResults)
        {
            bool passed = true;

            if (!File.Exists(GameplayScenePath))
            {
                passed = false;
                LogErrorIf(logResults, $"Missing production scene '{GameplayScenePath}'.");
            }

            if (!File.Exists(DevTerrainScenePath))
            {
                passed = false;
                LogErrorIf(logResults, $"Missing Phase 4 development test scene '{DevTerrainScenePath}'.");
            }

            bool devSceneInBuild = EditorBuildSettings.scenes.Any(s =>
                s != null &&
                s.enabled &&
                string.Equals(s.path, DevTerrainScenePath, StringComparison.OrdinalIgnoreCase));

            if (devSceneInBuild)
            {
                passed = false;
                LogErrorIf(logResults, $"Development test scene '{DevTerrainScenePath}' should not be enabled in production Build Settings.");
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
