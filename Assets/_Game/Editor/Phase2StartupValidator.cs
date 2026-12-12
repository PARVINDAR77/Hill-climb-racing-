using System.IO;
using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.Core.Startup;
using HillRacing.UI.Loading;
using UnityEditor;
using UnityEngine;

namespace HillRacing.Editor
{
    public static class Phase2StartupValidator
    {
        private const string LoadingConfigPath = "Assets/_Game/ScriptableObjects/Configuration/LoadingScreenConfig.asset";

        private static readonly string[] RequiredPrefabs =
        {
            "Assets/_Game/Prefabs/UI/LoadingVehicle.prefab",
            "Assets/_Game/Prefabs/UI/SplashScreen.prefab",
            "Assets/_Game/Prefabs/UI/LoadingScreen.prefab"
        };

        private static readonly string[] RequiredArtwork =
        {
            "Assets/_Game/Art/Backgrounds/Loading/SPR_BG_Loading_Sky.png",
            "Assets/_Game/Art/Backgrounds/Loading/SPR_BG_Loading_Sun.png",
            "Assets/_Game/Art/Backgrounds/Loading/SPR_BG_Loading_CloudA.png",
            "Assets/_Game/Art/Backgrounds/Loading/SPR_BG_Loading_CloudB.png",
            "Assets/_Game/Art/Backgrounds/Loading/SPR_BG_Loading_FarMountains.png",
            "Assets/_Game/Art/Backgrounds/Loading/SPR_BG_Loading_NearMountains.png",
            "Assets/_Game/Art/Backgrounds/Loading/SPR_BG_Loading_NearHills.png",
            "Assets/_Game/Art/Backgrounds/Loading/SPR_BG_Loading_Tree.png",
            "Assets/_Game/Art/Backgrounds/Loading/SPR_BG_Loading_Bush.png",
            "Assets/_Game/Art/Backgrounds/Loading/SPR_BG_Loading_Terrain.png",
            "Assets/_Game/Art/Backgrounds/Loading/SPR_BG_Loading_GrassStrip.png",
            "Assets/_Game/Art/Backgrounds/Loading/SPR_BG_Loading_ForegroundTuft.png",
            "Assets/_Game/Art/Vehicles/Loading/SPR_VEH_Loading_JeepBody.png",
            "Assets/_Game/Art/Vehicles/Loading/SPR_VEH_Loading_FrontWheel.png",
            "Assets/_Game/Art/Vehicles/Loading/SPR_VEH_Loading_RearWheel.png",
            "Assets/_Game/Art/Vehicles/Loading/SPR_VEH_Loading_Suspension.png",
            "Assets/_Game/Art/Vehicles/Loading/SPR_VEH_Loading_Shadow.png",
            "Assets/_Game/Art/Vehicles/Loading/SPR_VFX_Loading_ExhaustPuff.png",
            "Assets/_Game/Art/Characters/Loading/SPR_CHAR_Loading_DriverBody.png",
            "Assets/_Game/Art/Characters/Loading/SPR_CHAR_Loading_DriverHead.png",
            "Assets/_Game/Art/UI/Branding/SPR_UI_StudioLogo.png",
            "Assets/_Game/Art/UI/Branding/SPR_UI_GameLogo.png",
            "Assets/_Game/Art/UI/Loading/SPR_UI_ProgressBar_Frame.png",
            "Assets/_Game/Art/UI/Loading/SPR_UI_ProgressBar_Fill.png"
        };

        [MenuItem("Tools/Hill Racing/Validate Phase 2 Splash & Loading")]
        public static void ValidateFromMenu()
        {
            bool passed = RunValidation(logResults: true);
            string summary = passed
                ? "Phase 2 Splash & Loading Screen validation PASSED with zero errors."
                : "Phase 2 Splash & Loading Screen validation FAILED. Review Console errors for details.";

            EditorUtility.DisplayDialog("Hill Racing — Phase 2 Validation", summary, "OK");
        }

        public static bool RunValidation(bool logResults)
        {
            bool passed = Phase1FoundationValidator.RunValidation(logResults);
            passed &= ValidateLoadingConfig(logResults);
            passed &= ValidateArtworkAndImporters(logResults);
            passed &= ValidatePrefabs(logResults);

            if (logResults)
            {
                if (passed)
                {
                    Debug.Log("[HillRacing][Validator] Phase 2 Splash & Loading Screen validation PASSED.");
                }
                else
                {
                    Debug.LogError("[HillRacing][Validator] Phase 2 Splash & Loading Screen validation FAILED.");
                }
            }

            return passed;
        }

        private static bool ValidateLoadingConfig(bool logResults)
        {
            LoadingScreenConfig config = AssetDatabase.LoadAssetAtPath<LoadingScreenConfig>(LoadingConfigPath);
            if (config == null)
            {
                if (logResults)
                {
                    Debug.LogError($"[HillRacing][Validator] Missing LoadingScreenConfig at '{LoadingConfigPath}'.");
                }

                return false;
            }

            if (!config.Validate(out string error))
            {
                if (logResults)
                {
                    Debug.LogError($"[HillRacing][Validator] Invalid LoadingScreenConfig: {error}");
                }

                return false;
            }

            bool passed = true;
            if (config.StudioLogo == null)
            {
                passed = false;
                if (logResults)
                {
                    Debug.LogError("[HillRacing][Validator] LoadingScreenConfig.StudioLogo is unassigned.");
                }
            }

            if (config.GameLogo == null)
            {
                passed = false;
                if (logResults)
                {
                    Debug.LogError("[HillRacing][Validator] LoadingScreenConfig.GameLogo is unassigned.");
                }
            }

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
                    if (logResults)
                    {
                        Debug.LogError($"[HillRacing][Validator] Missing Phase 2 sprite asset: '{path}'.");
                    }

                    continue;
                }

                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null || importer.textureType != TextureImporterType.Sprite)
                {
                    passed = false;
                    if (logResults)
                    {
                        Debug.LogError($"[HillRacing][Validator] Asset '{path}' must be imported as Sprite (2D and UI).");
                    }
                }
            }

            return passed;
        }

        private static bool ValidatePrefabs(bool logResults)
        {
            bool passed = true;

            foreach (string prefabPath in RequiredPrefabs)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null)
                {
                    passed = false;
                    if (logResults)
                    {
                        Debug.LogError($"[HillRacing][Validator] Missing or invalid prefab at '{prefabPath}'.");
                    }

                    continue;
                }

                if (prefabPath.EndsWith("SplashScreen.prefab") && prefab.GetComponent<SplashScreenController>() == null)
                {
                    passed = false;
                    if (logResults)
                    {
                        Debug.LogError("[HillRacing][Validator] SplashScreen.prefab is missing SplashScreenController.");
                    }
                }

                if (prefabPath.EndsWith("LoadingScreen.prefab"))
                {
                    if (prefab.GetComponent<LoadingScreenController>() == null)
                    {
                        passed = false;
                        if (logResults)
                        {
                            Debug.LogError("[HillRacing][Validator] LoadingScreen.prefab is missing LoadingScreenController.");
                        }
                    }

                    if (prefab.GetComponentInChildren<SafeAreaController>(true) == null)
                    {
                        passed = false;
                        if (logResults)
                        {
                            Debug.LogError("[HillRacing][Validator] LoadingScreen.prefab is missing SafeAreaController.");
                        }
                    }
                }

                if (prefabPath.EndsWith("LoadingVehicle.prefab") && prefab.GetComponent<LoadingVehicleAnimator>() == null)
                {
                    passed = false;
                    if (logResults)
                    {
                        Debug.LogError("[HillRacing][Validator] LoadingVehicle.prefab is missing LoadingVehicleAnimator.");
                    }
                }
            }

            return passed;
        }
    }
}
