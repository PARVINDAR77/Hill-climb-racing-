using System.Collections;
using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.Input;
using HillRacing.Physics;
using HillRacing.Vehicles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HillRacing.Tests.PlayMode
{
    [TestFixture]
    public sealed class VehiclePhysicsPlayModeTests
    {
        private GameObject testEnvironmentRoot;
        private VehicleConfig runtimeConfig;
        private PhysicsMaterial2D tireMat;
        private PhysicsMaterial2D chassisMat;
        private PhysicsMaterial2D groundMat;

        [TearDown]
        public void TearDown()
        {
            if (testEnvironmentRoot != null)
            {
                Object.Destroy(testEnvironmentRoot);
                testEnvironmentRoot = null;
            }

            if (runtimeConfig != null)
            {
                Object.Destroy(runtimeConfig);
                runtimeConfig = null;
            }

            if (tireMat != null)
            {
                Object.Destroy(tireMat);
                tireMat = null;
            }

            if (chassisMat != null)
            {
                Object.Destroy(chassisMat);
                chassisMat = null;
            }

            if (groundMat != null)
            {
                Object.Destroy(groundMat);
                groundMat = null;
            }
        }

        [UnityTest]
        public IEnumerator VehicleRig_HasValidRigidbodiesWheelJointsAndGroundDetection()
        {
            VehicleTestRig rig = CreateTestRig(spawnPosition: new Vector3(0f, 1.4f, 0f), createGround: true);

            Assert.IsNotNull(rig.Controller.ChassisRigidbody);
            Assert.IsNotNull(rig.FrontWheelBody);
            Assert.IsNotNull(rig.RearWheelBody);
            Assert.IsFalse(rig.FrontWheelBody.transform.IsChildOf(rig.Controller.ChassisRigidbody.transform));
            Assert.IsFalse(rig.RearWheelBody.transform.IsChildOf(rig.Controller.ChassisRigidbody.transform));
            Assert.AreEqual(rig.FrontWheelBody, rig.FrontJoint.connectedBody);
            Assert.AreEqual(rig.RearWheelBody, rig.RearJoint.connectedBody);
            Assert.IsFalse(rig.FrontJoint.enableCollision);
            Assert.IsFalse(rig.RearJoint.enableCollision);

            yield return WaitForGrounded(rig.Controller, maxSteps: 90);

            Assert.IsTrue(rig.Controller.GroundState.AreAllWheelsGrounded, "Both wheels should settle onto flat ground.");
            Assert.AreEqual(VehicleContactState.AllGrounded, rig.Controller.GroundState.ContactState);
        }

        [UnityTest]
        public IEnumerator Vehicle_GasAcceleratesForward_AndReleaseCoastsNaturally()
        {
            VehicleTestRig rig = CreateTestRig(spawnPosition: new Vector3(0f, 1.3f, 0f), createGround: true);
            yield return WaitForGrounded(rig.Controller, maxSteps: 90);

            float startX = rig.Controller.ChassisRigidbody.position.x;

            // Hold Gas
            rig.Controller.SetOverrideInput(new VehicleInputState(1f, 0f));
            for (int i = 0; i < 65; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            float acceleratedX = rig.Controller.ChassisRigidbody.position.x;
            float acceleratedSpeed = rig.Controller.ForwardSpeed;

            Assert.Greater(acceleratedX - startX, 1.0f, "Gas input should move the vehicle significantly forward (+X).");
            Assert.Greater(acceleratedSpeed, 1.0f, "Gas input should produce positive forward velocity.");
            AssertWheelsRemainedAttached(rig);

            // Release Gas -> Coast naturally
            rig.Controller.ClearOverrideInput();
            for (int i = 0; i < 12; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            float coastingX = rig.Controller.ChassisRigidbody.position.x;
            Assert.AreEqual(VehicleDriveMode.Coasting, rig.Controller.CurrentDriveMode);
            Assert.IsFalse(rig.Controller.MotorController.IsMotorEngaged);
            Assert.Greater(coastingX, acceleratedX + 0.1f, "Released input should allow natural coasting rather than stopping instantly.");
        }

        [UnityTest]
        public IEnumerator Vehicle_BrakeReducesSpeed_AndContinuedBrakeReverses()
        {
            VehicleTestRig rig = CreateTestRig(spawnPosition: new Vector3(0f, 1.3f, 0f), createGround: true);
            yield return WaitForGrounded(rig.Controller, maxSteps: 90);

            // Accelerate forward first
            rig.Controller.SetOverrideInput(new VehicleInputState(1f, 0f));
            for (int i = 0; i < 50; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            float peakForwardSpeed = rig.Controller.ForwardSpeed;
            Assert.Greater(peakForwardSpeed, 1.0f, "Vehicle should build forward speed before braking.");

            // Apply Brake while moving forward
            rig.Controller.SetOverrideInput(new VehicleInputState(0f, 1f));
            for (int i = 0; i < 20; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            float slowedSpeed = rig.Controller.ForwardSpeed;
            Assert.Less(slowedSpeed, peakForwardSpeed, "Brake input should reduce forward speed.");

            // Continue holding Brake to transition cleanly into Reverse
            for (int i = 0; i < 90; i++)
            {
                yield return new WaitForFixedUpdate();
                if (rig.Controller.CurrentDriveMode == VehicleDriveMode.Reversing && rig.Controller.ForwardSpeed < -0.5f)
                {
                    break;
                }
            }

            Assert.AreEqual(VehicleDriveMode.Reversing, rig.Controller.CurrentDriveMode);
            Assert.Less(rig.Controller.ForwardSpeed, -0.35f, "Continued brake input after slowing should drive in reverse.");
            AssertWheelsRemainedAttached(rig);
        }

        [UnityTest]
        public IEnumerator Vehicle_AirControl_RotatesNoseUpOnGasAndDownOnBrake()
        {
            // Spawn high with no ground so vehicle stays airborne during test
            VehicleTestRig rig = CreateTestRig(spawnPosition: new Vector3(0f, 30f, 0f), createGround: false);
            rig.Controller.ChassisRigidbody.gravityScale = 0f;
            rig.FrontWheelBody.gravityScale = 0f;
            rig.RearWheelBody.gravityScale = 0f;

            // Step once so ground sensors confirm airborne state
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(rig.Controller.GroundState.IsAirborne, "Elevated vehicle without ground should be airborne.");

            // Gas rotates nose upward (+Z angular velocity)
            rig.Controller.SetOverrideInput(new VehicleInputState(1f, 0f));
            for (int i = 0; i < 25; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.Greater(rig.Controller.ChassisAngularVelocity, 5f, "Airborne Gas should rotate nose upward (+Z).");

            // Reset physics state while airborne, then test Brake (-Z angular velocity)
            rig.Controller.ResetPhysicsState(new Vector3(0f, 30f, 0f), Quaternion.identity);
            rig.Controller.ChassisRigidbody.gravityScale = 0f;
            rig.FrontWheelBody.gravityScale = 0f;
            rig.RearWheelBody.gravityScale = 0f;

            rig.Controller.SetOverrideInput(new VehicleInputState(0f, 1f));
            for (int i = 0; i < 25; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.Less(rig.Controller.ChassisAngularVelocity, -5f, "Airborne Brake should rotate nose downward (-Z).");
        }

        [UnityTest]
        public IEnumerator Vehicle_ResetPhysicsState_RestoresSpawnAlignmentAndClearsVelocity()
        {
            Vector3 spawnPos = new Vector3(2f, 1.4f, 0f);
            VehicleTestRig rig = CreateTestRig(spawnPosition: spawnPos, createGround: true);
            yield return WaitForGrounded(rig.Controller, maxSteps: 90);

            rig.Controller.SetOverrideInput(new VehicleInputState(1f, 0f));
            for (int i = 0; i < 40; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.Greater(Vector3.Distance(rig.Controller.ChassisRigidbody.position, spawnPos), 0.5f);

            rig.Controller.ResetPhysicsState(spawnPos, Quaternion.identity);

            Assert.AreEqual(0f, rig.Controller.ChassisRigidbody.linearVelocity.magnitude, 0.01f);
            Assert.AreEqual(0f, rig.Controller.ChassisRigidbody.angularVelocity, 0.01f);
            Assert.AreEqual(spawnPos.x, rig.Controller.ChassisRigidbody.position.x, 0.05f);
            Assert.AreEqual(spawnPos.y, rig.Controller.ChassisRigidbody.position.y, 0.05f);
            Assert.AreEqual(0f, rig.Controller.CurrentInput.Throttle);
            Assert.AreEqual(0f, rig.Controller.CurrentInput.Brake);
            AssertWheelsRemainedAttached(rig);
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator VehicleSpawner_SpawnsJeepPrefabAssetWithoutErrors()
        {
            VehicleConfig assetConfig = UnityEditor.AssetDatabase.LoadAssetAtPath<VehicleConfig>(
                "Assets/_Game/ScriptableObjects/Vehicles/Vehicle_Jeep_Default.asset");

            if (assetConfig == null || assetConfig.VehiclePrefab == null)
            {
                Assert.Ignore("Vehicle_Jeep_Default.asset not imported yet in AssetDatabase.");
            }

            testEnvironmentRoot = new GameObject("PrefabSpawnTestRoot");
            CreateFlatGround(testEnvironmentRoot.transform);

            GameObject spawnObj = new GameObject("SpawnPoint");
            spawnObj.transform.SetParent(testEnvironmentRoot.transform);
            spawnObj.transform.position = new Vector3(0f, 1.5f, 0f);

            VehicleSpawner spawner = testEnvironmentRoot.AddComponent<VehicleSpawner>();
            spawner.Configure(assetConfig, spawnObj.transform);

            VehicleController spawned = spawner.SpawnVehicle();
            Assert.IsNotNull(spawned, "VehicleSpawner should instantiate Vehicle_Jeep.prefab.");
            Assert.IsTrue(spawned.IsInitialized);
            Assert.IsNotNull(spawned.ChassisRigidbody);
            Assert.AreEqual(1, Object.FindObjectsByType<VehicleController>().Length);

            yield return WaitForGrounded(spawned, maxSteps: 90);
            Assert.IsTrue(spawned.GroundState.IsAnyWheelGrounded, "Spawned Jeep prefab should land cleanly on test ground.");

            Object.Destroy(spawned.gameObject);
        }
#endif

        private IEnumerator WaitForGrounded(VehicleController controller, int maxSteps)
        {
            for (int i = 0; i < maxSteps; i++)
            {
                yield return new WaitForFixedUpdate();
                if (controller.GroundState.AreAllWheelsGrounded)
                {
                    yield break;
                }
            }
        }

        private static void AssertWheelsRemainedAttached(VehicleTestRig rig)
        {
            Vector3 expectedFront = rig.Controller.ChassisRigidbody.transform.TransformPoint(rig.FrontJoint.anchor);
            Vector3 expectedRear = rig.Controller.ChassisRigidbody.transform.TransformPoint(rig.RearJoint.anchor);

            float frontDrift = Vector2.Distance(rig.FrontWheelBody.position, expectedFront);
            float rearDrift = Vector2.Distance(rig.RearWheelBody.position, expectedRear);

            Assert.Less(frontDrift, 1.0f, $"Front wheel detached or drifted excessively ({frontDrift:F2}).");
            Assert.Less(rearDrift, 1.0f, $"Rear wheel detached or drifted excessively ({rearDrift:F2}).");
        }

        private VehicleTestRig CreateTestRig(Vector3 spawnPosition, bool createGround)
        {
            testEnvironmentRoot = new GameObject("VehiclePhysicsTestEnv");

            tireMat = new PhysicsMaterial2D("TestTire") { friction = 1.0f, bounciness = 0f };
            chassisMat = new PhysicsMaterial2D("TestChassis") { friction = 0.3f, bounciness = 0.05f };
            groundMat = new PhysicsMaterial2D("TestGround") { friction = 0.9f, bounciness = 0f };

            if (createGround)
            {
                CreateFlatGround(testEnvironmentRoot.transform);
            }

            runtimeConfig = VehicleConfig.CreateRuntimeInstance();

            GameObject vehicleRoot = new GameObject("TestJeep");
            vehicleRoot.transform.SetParent(testEnvironmentRoot.transform);
            vehicleRoot.transform.position = spawnPosition;

            int groundLayer = ResolveLayer("Ground", 6);
            int bodyLayer = ResolveLayer("VehicleBody", 7);
            int wheelLayer = ResolveLayer("VehicleWheel", 8);

            // Chassis
            GameObject chassisObj = new GameObject("Chassis");
            chassisObj.layer = bodyLayer;
            chassisObj.transform.SetParent(vehicleRoot.transform, false);
            Rigidbody2D chassisRb = chassisObj.AddComponent<Rigidbody2D>();
            BoxCollider2D chassisCol = chassisObj.AddComponent<BoxCollider2D>();
            chassisCol.size = new Vector2(2.6f, 0.7f);
            chassisCol.offset = new Vector2(0f, 0.05f);
            chassisCol.sharedMaterial = chassisMat;

            // Front Wheel (non-nested sibling)
            GameObject frontObj = new GameObject("FrontWheel");
            frontObj.layer = wheelLayer;
            frontObj.transform.SetParent(vehicleRoot.transform, false);
            frontObj.transform.localPosition = runtimeConfig.FrontWheelAnchorOffset;
            Rigidbody2D frontRb = frontObj.AddComponent<Rigidbody2D>();
            CircleCollider2D frontCol = frontObj.AddComponent<CircleCollider2D>();
            frontCol.radius = runtimeConfig.FrontWheelRadius;
            frontCol.sharedMaterial = tireMat;
            WheelGroundSensor frontSensor = frontObj.AddComponent<WheelGroundSensor>();
            frontSensor.Configure(WheelRole.Front, frontRb, 1 << groundLayer, 0.08f, 0.15f);

            // Rear Wheel (non-nested sibling)
            GameObject rearObj = new GameObject("RearWheel");
            rearObj.layer = wheelLayer;
            rearObj.transform.SetParent(vehicleRoot.transform, false);
            rearObj.transform.localPosition = runtimeConfig.RearWheelAnchorOffset;
            Rigidbody2D rearRb = rearObj.AddComponent<Rigidbody2D>();
            CircleCollider2D rearCol = rearObj.AddComponent<CircleCollider2D>();
            rearCol.radius = runtimeConfig.RearWheelRadius;
            rearCol.sharedMaterial = tireMat;
            WheelGroundSensor rearSensor = rearObj.AddComponent<WheelGroundSensor>();
            rearSensor.Configure(WheelRole.Rear, rearRb, 1 << groundLayer, 0.08f, 0.15f);

            // WheelJoint2Ds on Chassis
            WheelJoint2D frontJoint = chassisObj.AddComponent<WheelJoint2D>();
            frontJoint.connectedBody = frontRb;
            frontJoint.anchor = runtimeConfig.FrontWheelAnchorOffset;
            frontJoint.autoConfigureConnectedAnchor = false;
            frontJoint.connectedAnchor = Vector2.zero;
            frontJoint.enableCollision = false;

            WheelJoint2D rearJoint = chassisObj.AddComponent<WheelJoint2D>();
            rearJoint.connectedBody = rearRb;
            rearJoint.anchor = runtimeConfig.RearWheelAnchorOffset;
            rearJoint.autoConfigureConnectedAnchor = false;
            rearJoint.connectedAnchor = Vector2.zero;
            rearJoint.enableCollision = false;

            // Subsystems on Vehicle root
            VehicleSuspension suspension = vehicleRoot.AddComponent<VehicleSuspension>();
            suspension.ConfigureSlots(new[]
            {
                new WheelSuspensionSlot
                {
                    role = WheelRole.Front,
                    wheelJoint = frontJoint,
                    wheelRigidbody = frontRb,
                    wheelCollider = frontCol,
                    restLocalAnchor = runtimeConfig.FrontWheelAnchorOffset
                },
                new WheelSuspensionSlot
                {
                    role = WheelRole.Rear,
                    wheelJoint = rearJoint,
                    wheelRigidbody = rearRb,
                    wheelCollider = rearCol,
                    restLocalAnchor = runtimeConfig.RearWheelAnchorOffset
                }
            });

            WheelMotorController motor = vehicleRoot.AddComponent<WheelMotorController>();
            motor.Configure(suspension);

            VehicleGroundState groundState = vehicleRoot.AddComponent<VehicleGroundState>();
            groundState.ConfigureSensors(
                new[] { frontSensor, rearSensor },
                1 << groundLayer,
                runtimeConfig.GroundedGracePeriod,
                runtimeConfig.MinGroundNormalY);

            AirRotationController airController = vehicleRoot.AddComponent<AirRotationController>();
            airController.Configure(chassisRb);

            VehicleController controller = vehicleRoot.AddComponent<VehicleController>();
            controller.ConfigureForTests(
                runtimeConfig,
                chassisRb,
                chassisCol,
                suspension,
                motor,
                groundState,
                airController);
            controller.Initialize(runtimeConfig, null);

            return new VehicleTestRig
            {
                Controller = controller,
                FrontWheelBody = frontRb,
                RearWheelBody = rearRb,
                FrontJoint = frontJoint,
                RearJoint = rearJoint
            };
        }

        private void CreateFlatGround(Transform parent)
        {
            GameObject ground = new GameObject("TestFlatGround");
            ground.layer = ResolveLayer("Ground", 6);
            ground.transform.SetParent(parent, false);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);

            Rigidbody2D groundRb = ground.AddComponent<Rigidbody2D>();
            groundRb.bodyType = RigidbodyType2D.Static;

            BoxCollider2D groundCol = ground.AddComponent<BoxCollider2D>();
            groundCol.size = new Vector2(200f, 1.0f);
            groundCol.sharedMaterial = groundMat;
        }

        private static int ResolveLayer(string layerName, int fallbackIndex)
        {
            int index = LayerMask.NameToLayer(layerName);
            return index >= 0 ? index : fallbackIndex;
        }

        private sealed class VehicleTestRig
        {
            public VehicleController Controller;
            public Rigidbody2D FrontWheelBody;
            public Rigidbody2D RearWheelBody;
            public WheelJoint2D FrontJoint;
            public WheelJoint2D RearJoint;
        }
    }
}
