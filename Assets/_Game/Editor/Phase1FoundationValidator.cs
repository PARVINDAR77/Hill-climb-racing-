using System;
using System.IO;
using System.Linq;
using HillRacing.Configuration;
using UnityEditor;
using UnityEngine;

namespace HillRacing.Editor
{
    public static class Phase1FoundationValidator
    {
        private const string GameConfigPath = "Assets/_Game/ScriptableObjects/Configuration/GameConfig.asset";

        private static readonly string[] RequiredScenes =
        {
            "Assets/_Game/Scenes/Bootstrap.unity",
            "Assets/_Game/Scenes/MainMenu.unity",
            "Assets/_Game/Scenes/Gameplay.unity"
        };

        private static readonly string[] RequiredLayers =
        {
            "Ground",
            "VehicleBody",
            "VehicleWheel",
            "Driver",
            "Collectible",
            "Hazard",
            "Trigger"
        };

        private static readonly string[] RequiredSortingLayers =
        {
            "Sky",
            "Clouds",
            "FarBackground",
            "NearBackground",
            "Environment",
            "Terrain",
            "Collectibles",
            "Vehicle",
            "Driver",
            "Effects",
            "Foreground",
            "UI"
        };

        [MenuItem("Tools/Hill Racing/Validate Phase 1 Foundation")]
        public static void ValidateFromMenu()
        {
            bool allPassed = RunValidation(logResults: true);
            string summary = allPassed
                ? "Phase 1 Foundation validation PASSED with zero errors."
                : "Phase 1 Foundation validation FAILED. Review Console errors for details.";

            EditorUtility.DisplayDialog("Hill Racing — Phase 1 Validation", summary, "OK");
        }

        public static bool RunValidation(bool logResults)
        {
            bool passed = true;

            passed &= ValidateGameConfig(logResults);
            passed &= ValidateScenesAndBuildSettings(logResults);
            passed &= ValidatePhysicsLayers(logResults);
            passed &= ValidateSortingLayers(logResults);
            passed &= ValidateBaselinePhysicsSettings(logResults);

            if (logResults)
            {
                if (passed)
                {
                    Debug.Log("[HillRacing][Validator] Phase 1 Foundation validation PASSED.");
                }
                else
                {
                    Debug.LogError("[HillRacing][Validator] Phase 1 Foundation validation FAILED.");
                }
            }

            return passed;
        }

        private static bool ValidateGameConfig(bool logResults)
        {
            GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>(GameConfigPath);
            if (config == null)
            {
                if (logResults)
                {
                    Debug.LogError($"[HillRacing][Validator] Missing GameConfig asset at '{GameConfigPath}'.");
                }

                return false;
            }

            if (!config.Validate(out string error))
            {
                if (logResults)
                {
                    Debug.LogError($"[HillRacing][Validator] Invalid GameConfig asset: {error}");
                }

                return false;
            }

            return true;
        }

        private static bool ValidateScenesAndBuildSettings(bool logResults)
        {
            bool passed = true;
            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;

            foreach (string scenePath in RequiredScenes)
            {
                if (!File.Exists(scenePath))
                {
                    passed = false;
                    if (logResults)
                    {
                        Debug.LogError($"[HillRacing][Validator] Missing required scene file: '{scenePath}'.");
                    }
                }

                bool registered = buildScenes.Any(s =>
                    s != null &&
                    s.enabled &&
                    string.Equals(s.path, scenePath, StringComparison.OrdinalIgnoreCase));

                if (!registered)
                {
                    passed = false;
                    if (logResults)
                    {
                        Debug.LogError($"[HillRacing][Validator] Scene '{scenePath}' is not enabled in EditorBuildSettings.");
                    }
                }
            }

            if (buildScenes.Length == 0 ||
                !string.Equals(buildScenes[0].path, RequiredScenes[0], StringComparison.OrdinalIgnoreCase) ||
                !buildScenes[0].enabled)
            {
                passed = false;
                if (logResults)
                {
                    Debug.LogError($"[HillRacing][Validator] '{RequiredScenes[0]}' must be build index 0 and enabled.");
                }
            }

            return passed;
        }

        private static bool ValidatePhysicsLayers(bool logResults)
        {
            bool passed = true;
            foreach (string layerName in RequiredLayers)
            {
                if (LayerMask.NameToLayer(layerName) < 0)
                {
                    passed = false;
                    if (logResults)
                    {
                        Debug.LogError($"[HillRacing][Validator] Missing physics layer: '{layerName}'.");
                    }
                }
            }

            return passed;
        }

        private static bool ValidateSortingLayers(bool logResults)
        {
            bool passed = true;
            SortingLayer[] existing = SortingLayer.layers;
            int previousOrder = int.MinValue;

            foreach (string expectedName in RequiredSortingLayers)
            {
                int index = Array.FindIndex(existing, l => string.Equals(l.name, expectedName, StringComparison.Ordinal));
                if (index < 0)
                {
                    passed = false;
                    if (logResults)
                    {
                        Debug.LogError($"[HillRacing][Validator] Missing sorting layer: '{expectedName}'.");
                    }
                }
                else if (index <= previousOrder)
                {
                    passed = false;
                    if (logResults)
                    {
                        Debug.LogError($"[HillRacing][Validator] Sorting layer '{expectedName}' is out of background-to-foreground order.");
                    }
                }
                else
                {
                    previousOrder = index;
                }
            }

            return passed;
        }

        private static bool ValidateBaselinePhysicsSettings(bool logResults)
        {
            bool passed = true;

            if (!Mathf.Approximately(Physics2D.gravity.x, 0f) || !Mathf.Approximately(Physics2D.gravity.y, -9.81f))
            {
                passed = false;
                if (logResults)
                {
                    Debug.LogError($"[HillRacing][Validator] Expected Physics2D.gravity=(0, -9.81) but found {Physics2D.gravity}.");
                }
            }

            if (!Mathf.Approximately(Time.fixedDeltaTime, 0.02f))
            {
                passed = false;
                if (logResults)
                {
                    Debug.LogError($"[HillRacing][Validator] Expected Time.fixedDeltaTime=0.02 but found {Time.fixedDeltaTime}.");
                }
            }

            return passed;
        }
    }
}
