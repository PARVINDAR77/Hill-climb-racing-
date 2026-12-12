using System.IO;
using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.Input;
using HillRacing.Physics;
using HillRacing.UI.Controls;
using HillRacing.UI.Loading;
using HillRacing.Vehicles;
using UnityEditor;
using UnityEngine;

namespace HillRacing.Editor
{
    public static class Phase3VehicleValidator
    {
        private const string JeepConfigPath = "Assets/_Game/ScriptableObjects/Vehicles/Vehicle_Jeep_Default.asset";
        private const string JeepPrefabPath = "Assets/_Game/Prefabs/Vehicles/Vehicle_Jeep.prefab";
        private const string ControlsPrefabPath = "Assets/_Game/Prefabs/UI/VehicleControls.prefab";
        private const string TestScenePath = "Assets/_Game/Scenes/Development/VehiclePhysicsTest.unity";

        private static readonly string[] RequiredPhysicsMaterials =
        {
            "Assets/_Game/PhysicsMaterials/PM_Tire_Default.physicsMaterial2D",
            "Assets/_Game/PhysicsMaterials/PM_Chassis_Default.physicsMaterial2D",
            "Assets/_Game/PhysicsMaterials/PM_Ground_Default.physicsMaterial2D"
        };

        private static readonly string[] RequiredArtwork =
        {
            "Assets/_Game/Art/Vehicles/Jeep/SPR_VEH_Jeep_Body.png",
            "Assets/_Game/Art/Vehicles/Jeep/SPR_VEH_Jeep_FrontWheel.png",
            "Assets/_Game/Art/Vehicles/Jeep/SPR_VEH_Jeep_RearWheel.png",
            "Assets/_Game/Art/Vehicles/Jeep/SPR_VEH_Jeep_Suspension.png",
            "Assets/_Game/Art/Characters/Driver/SPR_CHAR_Driver_Body.png",
            "Assets/_Game/Art/Characters/Driver/SPR_CHAR_Driver_Head.png",
            "Assets/_Game/Art/UI/Controls/SPR_UI_Pedal_Gas_Normal.png",
            "Assets/_Game/Art/UI/Controls/SPR_UI_Pedal_Gas_Pressed.png",
            "Assets/_Game/Art/UI/Controls/SPR_UI_Pedal_Brake_Normal.png",
            "Assets/_Game/Art/UI/Controls/SPR_UI_Pedal_Brake_Pressed.png",
            "Assets/_Game/Art/UI/Controls/SPR_UI_Button_Reset.png"
        };

        [MenuItem("Tools/Hill Racing/Validate Phase 3 Vehicle Physics")]
        public static void ValidateFromMenu()
        {
            bool passed = RunValidation(logResults: true);
            string summary = passed
                ? "Phase 3 Vehicle Physics validation PASSED with zero errors."
                : "Phase 3 Vehicle Physics validation FAILED. Review Console errors for details.";

            EditorUtility.DisplayDialog("Hill Racing — Phase 3 Validation", summary, "OK");
        }

        public static bool RunValidation(bool logResults)
        {
            bool passed = Phase2StartupValidator.RunValidation(logResults);
            passed &= ValidatePhysicsMaterials(logResults);
            passed &= ValidateVehicleConfig(logResults);
            passed &= ValidateArtworkAndImporters(logResults);
            passed &= ValidateJeepPrefab(logResults);
            passed &= ValidateControlsPrefab(logResults);
            passed &= ValidateTestScene(logResults);

            if (logResults)
            {
                if (passed)
                {
                    Debug.Log("[HillRacing][Validator] Phase 3 Vehicle Physics validation PASSED.");
                }
                else
                {
                    Debug.LogError("[HillRacing][Validator] Phase 3 Vehicle Physics validation FAILED.");
                }
            }

            return passed;
        }

        private static bool ValidatePhysicsMaterials(bool logResults)
        {
            bool passed = true;

            foreach (string path in RequiredPhysicsMaterials)
            {
                PhysicsMaterial2D material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
                if (material == null)
                {
                    passed = false;
                    if (logResults)
                    {
                        Debug.LogError($"[HillRacing][Validator] Missing PhysicsMaterial2D at '{path}'.");
                    }
                }
            }

            return passed;
        }

        private static bool ValidateVehicleConfig(bool logResults)
        {
            VehicleConfig config = AssetDatabase.LoadAssetAtPath<VehicleConfig>(JeepConfigPath);
            if (config == null)
            {
                if (logResults)
                {
                    Debug.LogError($"[HillRacing][Validator] Missing VehicleConfig at '{JeepConfigPath}'.");
                }

                return false;
            }

            if (!config.Validate(out string error))
            {
                if (logResults)
                {
                    Debug.LogError($"[HillRacing][Validator] Invalid VehicleConfig '{JeepConfigPath}': {error}");
                }

                return false;
            }

            bool passed = true;
            if (config.VehiclePrefab == null)
            {
                passed = false;
                if (logResults)
                {
                    Debug.LogError("[HillRacing][Validator] Vehicle_Jeep_Default.VehiclePrefab is unassigned.");
                }
            }

            if (config.TireMaterial == null)
            {
                passed = false;
                if (logResults)
                {
                    Debug.LogError("[HillRacing][Validator] Vehicle_Jeep_Default.TireMaterial is unassigned.");
                }
            }

            if (config.ChassisMaterial == null)
            {
                passed = false;
                if (logResults)
                {
                    Debug.LogError("[HillRacing][Validator] Vehicle_Jeep_Default.ChassisMaterial is unassigned.");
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
                        Debug.LogError($"[HillRacing][Validator] Missing Phase 3 sprite asset: '{path}'.");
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

        private static bool ValidateJeepPrefab(bool logResults)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(JeepPrefabPath);
            if (prefab == null)
            {
                if (logResults)
                {
                    Debug.LogError($"[HillRacing][Validator] Missing or invalid prefab at '{JeepPrefabPath}'.");
                }

                return false;
            }

            bool passed = true;

            if (prefab.GetComponent<VehicleController>() == null)
            {
                passed = false;
                LogErrorIf(logResults, "Vehicle_Jeep.prefab root is missing VehicleController.");
            }

            if (prefab.GetComponent<VehicleSuspension>() == null)
            {
                passed = false;
                LogErrorIf(logResults, "Vehicle_Jeep.prefab root is missing VehicleSuspension.");
            }

            if (prefab.GetComponent<WheelMotorController>() == null)
            {
                passed = false;
                LogErrorIf(logResults, "Vehicle_Jeep.prefab root is missing WheelMotorController.");
            }

            if (prefab.GetComponent<VehicleGroundState>() == null)
            {
                passed = false;
                LogErrorIf(logResults, "Vehicle_Jeep.prefab root is missing VehicleGroundState.");
            }

            if (prefab.GetComponent<AirRotationController>() == null)
            {
                passed = false;
                LogErrorIf(logResults, "Vehicle_Jeep.prefab root is missing AirRotationController.");
            }

            if (prefab.GetComponent<VehicleVisualController>() == null)
            {
                passed = false;
                LogErrorIf(logResults, "Vehicle_Jeep.prefab root is missing VehicleVisualController.");
            }

            Transform chassis = prefab.transform.Find("Chassis");
            Transform frontWheel = prefab.transform.Find("FrontWheel");
            Transform rearWheel = prefab.transform.Find("RearWheel");

            if (chassis == null)
            {
                passed = false;
                LogErrorIf(logResults, "Vehicle_Jeep.prefab is missing direct child 'Chassis'.");
            }
            else
            {
                int expectedBodyLayer = LayerMask.NameToLayer("VehicleBody");
                if (expectedBodyLayer < 0 || chassis.gameObject.layer != expectedBodyLayer)
                {
                    passed = false;
                    LogErrorIf(logResults, $"Vehicle_Jeep Chassis must be on layer VehicleBody ({expectedBodyLayer}).");
                }

                if (chassis.GetComponent<Rigidbody2D>() == null)
                {
                    passed = false;
                    LogErrorIf(logResults, "Vehicle_Jeep Chassis is missing Rigidbody2D.");
                }

                if (chassis.GetComponent<Collider2D>() == null)
                {
                    passed = false;
                    LogErrorIf(logResults, "Vehicle_Jeep Chassis is missing Collider2D.");
                }

                WheelJoint2D[] joints = chassis.GetComponents<WheelJoint2D>();
                if (joints.Length < 2)
                {
                    passed = false;
                    LogErrorIf(logResults, "Vehicle_Jeep Chassis requires at least 2 WheelJoint2D components.");
                }
                else
                {
                    for (int i = 0; i < joints.Length; i++)
                    {
                        if (joints[i].connectedBody == null)
                        {
                            passed = false;
                            LogErrorIf(logResults, $"Vehicle_Jeep Chassis WheelJoint2D[{i}] has null connectedBody.");
                        }

                        if (joints[i].enableCollision)
                        {
                            passed = false;
                            LogErrorIf(logResults, $"Vehicle_Jeep Chassis WheelJoint2D[{i}] must have enableCollision = false.");
                        }
                    }
                }
            }

            passed &= ValidateWheelTransform(frontWheel, chassis, "FrontWheel", logResults);
            passed &= ValidateWheelTransform(rearWheel, chassis, "RearWheel", logResults);

            return passed;
        }

        private static bool ValidateWheelTransform(Transform wheel, Transform chassis, string name, bool logResults)
        {
            if (wheel == null)
            {
                LogErrorIf(logResults, $"Vehicle_Jeep.prefab is missing direct sibling child '{name}'.");
                return false;
            }

            bool passed = true;

            if (chassis != null && wheel.IsChildOf(chassis))
            {
                passed = false;
                LogErrorIf(logResults, $"Vehicle_Jeep '{name}' must NOT be nested under Chassis.");
            }

            int expectedWheelLayer = LayerMask.NameToLayer("VehicleWheel");
            if (expectedWheelLayer < 0 || wheel.gameObject.layer != expectedWheelLayer)
            {
                passed = false;
                LogErrorIf(logResults, $"Vehicle_Jeep '{name}' must be on layer VehicleWheel ({expectedWheelLayer}).");
            }

            if (wheel.GetComponent<Rigidbody2D>() == null)
            {
                passed = false;
                LogErrorIf(logResults, $"Vehicle_Jeep '{name}' is missing Rigidbody2D.");
            }

            if (wheel.GetComponent<CircleCollider2D>() == null)
            {
                passed = false;
                LogErrorIf(logResults, $"Vehicle_Jeep '{name}' is missing CircleCollider2D.");
            }

            if (wheel.GetComponent<WheelGroundSensor>() == null)
            {
                passed = false;
                LogErrorIf(logResults, $"Vehicle_Jeep '{name}' is missing WheelGroundSensor.");
            }

            return passed;
        }

        private static bool ValidateControlsPrefab(bool logResults)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ControlsPrefabPath);
            if (prefab == null)
            {
                LogErrorIf(logResults, $"Missing or invalid prefab at '{ControlsPrefabPath}'.");
                return false;
            }

            bool passed = true;

            if (prefab.GetComponentInChildren<TouchVehicleInput>(true) == null)
            {
                passed = false;
                LogErrorIf(logResults, "VehicleControls.prefab is missing TouchVehicleInput.");
            }

            PedalButton[] pedals = prefab.GetComponentsInChildren<PedalButton>(true);
            if (pedals.Length < 2)
            {
                passed = false;
                LogErrorIf(logResults, "VehicleControls.prefab requires at least 2 PedalButton components (Gas and Brake).");
            }

            if (prefab.GetComponentInChildren<SafeAreaController>(true) == null)
            {
                passed = false;
                LogErrorIf(logResults, "VehicleControls.prefab is missing SafeAreaController.");
            }

            if (prefab.GetComponentInChildren<VehicleDebugOverlay>(true) == null)
            {
                passed = false;
                LogErrorIf(logResults, "VehicleControls.prefab is missing VehicleDebugOverlay.");
            }

            return passed;
        }

        private static bool ValidateTestScene(bool logResults)
        {
            if (!File.Exists(TestScenePath))
            {
                LogErrorIf(logResults, $"Missing Phase 3 development test scene at '{TestScenePath}'.");
                return false;
            }

            return true;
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
