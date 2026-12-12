using System.Collections.Generic;
using System.IO;
using HillRacing.Configuration;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace HillRacing.Editor
{
    public static class Phase6To15Validators
    {
        private const string CatalogAssetPath = "Assets/_Game/ScriptableObjects/Configuration/ContentCatalog.asset";

        [MenuItem("Tools/Hill Racing/Validate Full Game (Phases 1-15)")]
        public static void RunValidationMenu()
        {
            List<string> errors = ValidateAll();
            if (errors.Count == 0)
            {
                Debug.Log("[HillRacing] Full Game Validation (Phases 1-15) PASSED with 0 errors.");
            }
            else
            {
                Debug.LogError($"[HillRacing] Full Game Validation FAILED with {errors.Count} error(s):\n - " + string.Join("\n - ", errors));
            }
        }

        public static List<string> ValidateAll()
        {
            List<string> errors = new List<string>();

            ContentCatalog catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                errors.Add($"Missing ContentCatalog at '{CatalogAssetPath}'.");
            }
            else
            {
                if (!catalog.Validate(out string catErr))
                {
                    errors.Add($"ContentCatalog invalid: {catErr}");
                }

                if (catalog.Vehicles == null || catalog.Vehicles.Length < 10)
                {
                    errors.Add($"Expected 10 configured vehicles in ContentCatalog, found {(catalog.Vehicles != null ? catalog.Vehicles.Length : 0)}.");
                }

                if (catalog.Stages == null || catalog.Stages.Length < 6)
                {
                    errors.Add($"Expected 6 configured stages in ContentCatalog, found {(catalog.Stages != null ? catalog.Stages.Length : 0)}.");
                }
                else
                {
                    HashSet<Material> uniqueSoilMats = new HashSet<Material>();
                    for (int s = 0; s < catalog.Stages.Length; s++)
                    {
                        StageConfig stage = catalog.Stages[s];
                        if (stage == null)
                        {
                            continue;
                        }

                        if (stage.EnvironmentConfig != null && !stage.EnvironmentConfig.Validate(out string envErr))
                        {
                            errors.Add($"Stage '{stage.StageId}' EnvironmentConfig invalid: {envErr}");
                        }

                        if (stage.TerrainConfig == null || stage.TerrainConfig.SoilMaterial == null || stage.TerrainConfig.GrassMaterial == null)
                        {
                            errors.Add($"Stage '{stage.StageId}' is missing TerrainConfig or terrain materials.");
                        }
                        else if (!uniqueSoilMats.Add(stage.TerrainConfig.SoilMaterial))
                        {
                            errors.Add($"Stage '{stage.StageId}' reuses another stage's SoilMaterial ('{stage.TerrainConfig.SoilMaterial.name}').");
                        }
                    }
                }

                if (catalog.UpgradeConfig == null)
                {
                    errors.Add("UpgradeConfig is missing in ContentCatalog.");
                }
                else if (!catalog.UpgradeConfig.Validate(out string upgErr))
                {
                    errors.Add($"UpgradeConfig invalid: {upgErr}");
                }

                if (catalog.EconomyConfig == null)
                {
                    errors.Add("EconomyConfig is missing in ContentCatalog.");
                }
                else if (!catalog.EconomyConfig.Validate(out string ecoErr))
                {
                    errors.Add($"EconomyConfig invalid: {ecoErr}");
                }

                if (catalog.AudioConfig == null)
                {
                    errors.Add("AudioConfig is missing in ContentCatalog.");
                }
                else if (!catalog.AudioConfig.Validate(out string audErr))
                {
                    errors.Add($"AudioConfig invalid: {audErr}");
                }

                if (catalog.QualityConfig == null)
                {
                    errors.Add("QualityConfig is missing in ContentCatalog.");
                }
                else if (!catalog.QualityConfig.Validate(out string qErr))
                {
                    errors.Add($"QualityConfig invalid: {qErr}");
                }

                if (catalog.DefaultCollectibleConfig == null)
                {
                    errors.Add("DefaultCollectibleConfig is missing in ContentCatalog.");
                }
                else if (!catalog.DefaultCollectibleConfig.Validate(out string colErr))
                {
                    errors.Add($"DefaultCollectibleConfig invalid: {colErr}");
                }
            }

            string[] requiredPrefabs =
            {
                "Assets/_Game/Prefabs/Vehicles/Vehicle_Jeep.prefab",
                "Assets/_Game/Prefabs/Vehicles/Vehicle_DirtBike.prefab",
                "Assets/_Game/Prefabs/Vehicles/Vehicle_MonsterTruck.prefab",
                "Assets/_Game/Prefabs/Vehicles/Vehicle_Tractor.prefab",
                "Assets/_Game/Prefabs/Vehicles/Vehicle_RaceCar.prefab",
                "Assets/_Game/Prefabs/Vehicles/Vehicle_Bus.prefab",
                "Assets/_Game/Prefabs/Vehicles/Vehicle_RallyCar.prefab",
                "Assets/_Game/Prefabs/Vehicles/Vehicle_HeavyTruck.prefab",
                "Assets/_Game/Prefabs/Vehicles/Vehicle_Snowmobile.prefab",
                "Assets/_Game/Prefabs/Vehicles/Vehicle_ElectricBuggy.prefab",
                "Assets/_Game/Prefabs/Collectibles/CoinCollectible.prefab",
                "Assets/_Game/Prefabs/Collectibles/FuelCollectible.prefab",
                "Assets/_Game/Prefabs/UI/GameplayHUD.prefab",
                "Assets/_Game/Prefabs/UI/PauseMenu.prefab",
                "Assets/_Game/Prefabs/UI/GameOverPanel.prefab",
                "Assets/_Game/Prefabs/UI/VehicleSelectionCard.prefab",
                "Assets/_Game/Prefabs/UI/StageSelectionCard.prefab",
                "Assets/_Game/Prefabs/UI/UpgradeCard.prefab",
                "Assets/_Game/Prefabs/Effects/DustEffect.prefab",
                "Assets/_Game/Prefabs/Effects/ExhaustEffect.prefab",
                "Assets/_Game/Prefabs/Effects/CoinCollectionEffect.prefab"
            };

            for (int i = 0; i < requiredPrefabs.Length; i++)
            {
                if (!File.Exists(requiredPrefabs[i]))
                {
                    errors.Add($"Missing required prefab: '{requiredPrefabs[i]}'.");
                }
            }

            string[] requiredScenes =
            {
                "Assets/_Game/Scenes/Bootstrap.unity",
                "Assets/_Game/Scenes/MainMenu.unity",
                "Assets/_Game/Scenes/Gameplay.unity"
            };

            for (int i = 0; i < requiredScenes.Length; i++)
            {
                if (!File.Exists(requiredScenes[i]))
                {
                    errors.Add($"Missing production scene: '{requiredScenes[i]}'.");
                }
            }

            string androidId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            if (string.IsNullOrWhiteSpace(androidId) || androidId.Contains("template.get-started"))
            {
                errors.Add($"Android Application Identifier is still using template value ('{androidId}').");
            }

            return errors;
        }
    }
}
