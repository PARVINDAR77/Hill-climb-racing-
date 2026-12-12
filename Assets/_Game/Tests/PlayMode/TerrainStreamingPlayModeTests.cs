using System.Collections;
using System.Collections.Generic;
using HillRacing.Configuration;
using HillRacing.Input;
using HillRacing.Physics;
using HillRacing.Terrain.Streaming;
using HillRacing.Vehicles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HillRacing.Tests.PlayMode
{
    [TestFixture]
    public sealed class TerrainStreamingPlayModeTests
    {
        private GameObject testRoot;
        private GameObject chunkTemplateObj;
        private GameObject vehicleTemplateObj;
        private TerrainConfig terrainConfig;
        private VehicleConfig vehicleConfig;
        private PhysicsMaterial2D groundMat;
        private PhysicsMaterial2D tireMat;
        private PhysicsMaterial2D chassisMat;

        [TearDown]
        public void TearDown()
        {
            if (testRoot != null) { Object.Destroy(testRoot); testRoot = null; }
            if (chunkTemplateObj != null) { Object.Destroy(chunkTemplateObj); chunkTemplateObj = null; }
            if (vehicleTemplateObj != null) { Object.Destroy(vehicleTemplateObj); vehicleTemplateObj = null; }
            if (terrainConfig != null) { Object.Destroy(terrainConfig); terrainConfig = null; }
            if (vehicleConfig != null) { Object.Destroy(vehicleConfig); vehicleConfig = null; }
            if (groundMat != null) { Object.Destroy(groundMat); groundMat = null; }
            if (tireMat != null) { Object.Destroy(tireMat); tireMat = null; }
            if (chassisMat != null) { Object.Destroy(chassisMat); chassisMat = null; }
        }

        [UnityTest]
        public IEnumerator InitialTerrainGeneratesBeforeSpawn_VehicleSettlesAndDrivesAcrossGeneratedTerrain()
        {
            TerrainHarness h = CreateHarness(seed: 12345);

            Assert.IsFalse(h.Generator.IsInitialTerrainReady);
            Assert.IsNull(h.Spawner.ActiveVehicle);

            bool ok = h.Bootstrap.BootstrapRun(seedOverride: 12345);
            Assert.IsTrue(ok, "GameplayTerrainBootstrap should initialize terrain and spawn vehicle.");
            Assert.IsTrue(h.Generator.IsInitialTerrainReady, "Initial terrain must be ready immediately after bootstrap.");
            Assert.IsNotNull(h.Spawner.ActiveVehicle, "Vehicle must spawn after terrain is ready.");
            Assert.IsTrue(h.Generator.QueryService.IsTerrainReadyAtX(0f));

            VehicleController vehicle = h.Spawner.ActiveVehicle;
            Assert.Greater(vehicle.ChassisRigidbody.position.y, 0.5f, "Vehicle must spawn safely above flat terrain.");

            // Wait for wheels to land cleanly
            for (int i = 0; i < 90; i++)
            {
                yield return new WaitForFixedUpdate();
                if (vehicle.GroundState.AreAllWheelsGrounded)
                {
                    break;
                }
            }

            Assert.IsTrue(vehicle.GroundState.AreAllWheelsGrounded, "Both Jeep wheels should settle on generated starting terrain.");

            float startX = vehicle.ChassisRigidbody.position.x;
            vehicle.SetOverrideInput(new VehicleInputState(1f, 0f));

            for (int i = 0; i < 70; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.Greater(vehicle.ChassisRigidbody.position.x, startX + 1.5f, "Vehicle should drive forward smoothly across generated terrain.");
            Assert.IsTrue(vehicle.GroundState.IsAnyWheelGrounded, "Ground detection must remain active on generated terrain.");

            Object.Destroy(vehicle.gameObject);
        }

        [UnityTest]
        public IEnumerator Streaming_GeneratesAheadRecyclesBehindSupportsReverseAndBoundsActiveCount()
        {
            TerrainHarness h = CreateHarness(seed: 12345);
            Assert.IsTrue(h.Generator.Initialize(12345));
            Assert.IsTrue(h.Generator.EnsureInitialTerrainReady(0f));

            GameObject dummyTarget = new GameObject("StreamingTarget");
            dummyTarget.transform.SetParent(testRoot.transform, false);
            h.Streaming.SetTrackedVehicle(dummyTarget.transform, null);

            int initialActive = h.Generator.ActiveChunkCount;
            Assert.GreaterOrEqual(initialActive, 8, "Initial window should cover minChunksBehind + current + minChunksAhead.");

            // Move forward across 10 chunks (400 world units)
            for (int step = 1; step <= 20; step++)
            {
                dummyTarget.transform.position = new Vector3(step * 20f, 0f, 0f);
                h.Streaming.UpdateStreaming(allowBudgetLimit: false);
                yield return null;

                AssertNoDuplicateActiveChunkIndices(h.Generator);
                Assert.LessOrEqual(h.Generator.ActiveChunkCount, 14, "Active chunk count must stay strictly bounded during forward streaming.");
                Assert.IsTrue(h.Generator.QueryService.IsTerrainReadyAtX(dummyTarget.transform.position.x));
            }

            // Old starting chunk 0 should have been safely recycled far behind x=400
            Assert.IsFalse(h.Generator.ActiveChunks.ContainsKey(0), "Distant chunk 0 should be recycled when player reaches x=400.");
            Assert.IsTrue(h.Generator.ActiveChunks.ContainsKey(10), "Current chunk 10 should be active at x=400.");
            Assert.Greater(h.Generator.PooledChunkCount, 0, "Recycled chunks should return to pool.");

            // Capture height at chunk -2 before reversing
            float expectedNegHeight = h.Generator.HeightGenerator.SampleHeight(-65.0);

            // Reverse all the way back to negative coordinates (x = -65 -> chunk -2)
            for (float x = 360f; x >= -65f; x -= 40f)
            {
                dummyTarget.transform.position = new Vector3(x, 0f, 0f);
                h.Streaming.UpdateStreaming(allowBudgetLimit: false);
                yield return null;
            }

            Assert.IsTrue(h.Generator.ActiveChunks.ContainsKey(-2), "Reverse streaming must regenerate negative chunk -2.");
            Assert.IsTrue(h.Generator.QueryService.TryGetHeightAtX(-65f, out float activeNegHeight, allowUnloadedFallback: false));
            Assert.AreEqual(expectedNegHeight, activeNegHeight, 0.01f, "Regenerated negative chunk must match deterministic height.");
            AssertNoDuplicateActiveChunkIndices(h.Generator);
        }

        [UnityTest]
        public IEnumerator Vehicle_CrossesChunkBoundarySmoothlyWithoutSpuriousImpulse()
        {
            // Place boundary at x = 20 (chunkLength = 20, safeStart = 30 so terrain across x=20 is flat & predictable)
            TerrainHarness h = CreateHarness(seed: 12345, chunkLength: 20f, safeStart: 30f);
            Assert.IsTrue(h.Bootstrap.BootstrapRun(seedOverride: 12345));

            VehicleController vehicle = h.Spawner.ActiveVehicle;
            // Position near chunk boundary x = 14 so Jeep drives directly across x = 20 (chunk 0 -> chunk 1 seam)
            vehicle.ResetPhysicsState(new Vector3(14f, 1.15f, 0f), Quaternion.identity);

            for (int i = 0; i < 60; i++)
            {
                yield return new WaitForFixedUpdate();
                if (vehicle.GroundState.AreAllWheelsGrounded)
                {
                    break;
                }
            }

            Assert.IsTrue(vehicle.GroundState.AreAllWheelsGrounded);

            vehicle.SetOverrideInput(new VehicleInputState(1f, 0f));
            float maxAbsVerticalVelocityAtSeam = 0f;
            bool crossedBoundary = false;

            for (int i = 0; i < 160; i++)
            {
                yield return new WaitForFixedUpdate();
                float x = vehicle.ChassisRigidbody.position.x;
                if (x >= 18f && x <= 23f)
                {
                    maxAbsVerticalVelocityAtSeam = Mathf.Max(maxAbsVerticalVelocityAtSeam, Mathf.Abs(vehicle.VerticalSpeed));
                }

                if (x > 22.5f)
                {
                    crossedBoundary = true;
                    break;
                }
            }

            Assert.IsTrue(crossedBoundary, "Vehicle should cross chunk 0 -> chunk 1 boundary at x=20.");
            Assert.Less(maxAbsVerticalVelocityAtSeam, 2.5f, $"Unexpected vertical seam impact across chunk boundary ({maxAbsVerticalVelocityAtSeam:F2} u/s).");

            Object.Destroy(vehicle.gameObject);
        }

        [UnityTest]
        public IEnumerator Restart_SameSeedReproducesTerrain_DifferentSeedChangesTerrain_NoDuplicates()
        {
            TerrainHarness h = CreateHarness(seed: 12345);
            Assert.IsTrue(h.Bootstrap.BootstrapRun(seedOverride: 12345));
            yield return null;

            float sampleX = 110f;
            Assert.IsTrue(h.Generator.QueryService.TryGetHeightAtX(sampleX, out float heightSeed1Before));

            // Restart with SAME seed
            Assert.IsTrue(h.Bootstrap.ResetRun(newSeed: null));
            yield return null;

            Assert.AreEqual(12345, h.Generator.ActiveSeed);
            Assert.IsTrue(h.Generator.QueryService.TryGetHeightAtX(sampleX, out float heightSeed1After));
            Assert.AreEqual(heightSeed1Before, heightSeed1After, 0.0001f, "Same-seed restart must reproduce identical terrain.");
            Assert.AreEqual(1, Object.FindObjectsByType<VehicleController>().Length, "Restart must not leave duplicate vehicles.");
            AssertNoDuplicateActiveChunkIndices(h.Generator);

            // Restart with DIFFERENT seed
            Assert.IsTrue(h.Bootstrap.ResetRun(newSeed: 99991));
            yield return null;

            Assert.AreEqual(99991, h.Generator.ActiveSeed);
            float maxDiff = 0f;
            for (float x = 50f; x <= 180f; x += 5f)
            {
                h.Generator.QueryService.TryGetHeightAtX(x, out float hNew);
                float hOld = new HillRacing.Terrain.Generation.TerrainHeightGenerator(terrainConfig, 12345).SampleHeight(x);
                maxDiff = Mathf.Max(maxDiff, Mathf.Abs(hNew - hOld));
            }

            Assert.Greater(maxDiff, 0.35f, "Different-seed restart should generate distinct terrain.");
            Assert.AreEqual(1, Object.FindObjectsByType<VehicleController>().Length);

            if (h.Spawner.ActiveVehicle != null)
            {
                Object.Destroy(h.Spawner.ActiveVehicle.gameObject);
            }
        }

        private static void AssertNoDuplicateActiveChunkIndices(TerrainGenerator generator)
        {
            HashSet<int> seen = new HashSet<int>();
            foreach (KeyValuePair<int, TerrainChunk> kvp in generator.ActiveChunks)
            {
                Assert.IsNotNull(kvp.Value);
                Assert.AreEqual(kvp.Key, kvp.Value.ChunkIndex);
                Assert.IsTrue(seen.Add(kvp.Value.ChunkIndex), $"Duplicate active chunk index {kvp.Value.ChunkIndex}");
            }
        }

        private TerrainHarness CreateHarness(int seed, float chunkLength = 40f, float safeStart = 20f)
        {
            testRoot = new GameObject("TerrainPlayModeTestRoot");

            groundMat = new PhysicsMaterial2D("TestGroundMat") { friction = 0.9f, bounciness = 0f };
            tireMat = new PhysicsMaterial2D("TestTireMat") { friction = 1.0f, bounciness = 0f };
            chassisMat = new PhysicsMaterial2D("TestChassisMat") { friction = 0.3f, bounciness = 0.05f };

            terrainConfig = TerrainConfig.CreateRuntimeInstance(
                seed: seed,
                chunkLen: chunkLength,
                spacing: 0.25f,
                safeStart: safeStart,
                groundPhysMat: groundMat);

            // Build reusable TerrainChunk runtime template
            chunkTemplateObj = CreateRuntimeChunkTemplate();
            TerrainChunk chunkPrefab = chunkTemplateObj.GetComponent<TerrainChunk>();

            // Build reusable runtime Vehicle template & config
            vehicleTemplateObj = CreateRuntimeVehicleTemplate();
            vehicleConfig = VehicleConfig.CreateRuntimeInstance();
            AssignVehiclePrefabToConfig(vehicleConfig, vehicleTemplateObj);

            GameObject activeParent = new GameObject("ActiveChunks");
            activeParent.transform.SetParent(testRoot.transform, false);
            GameObject inactiveParent = new GameObject("InactiveChunks");
            inactiveParent.transform.SetParent(testRoot.transform, false);

            TerrainChunkPool pool = testRoot.AddComponent<TerrainChunkPool>();
            pool.Configure(chunkPrefab, activeParent.transform, inactiveParent.transform, terrainConfig.MaxPooledChunks);

            TerrainGenerator generator = testRoot.AddComponent<TerrainGenerator>();
            generator.ConfigureForTests(terrainConfig, pool, seed);

            TerrainStreamingController streaming = testRoot.AddComponent<TerrainStreamingController>();
            streaming.Configure(generator);

            GameObject spawnObj = new GameObject("VehicleSpawnPoint");
            spawnObj.transform.SetParent(testRoot.transform, false);

            VehicleSpawner spawner = testRoot.AddComponent<VehicleSpawner>();
            spawner.Configure(vehicleConfig, spawnObj.transform);

            GameplayTerrainBootstrap bootstrap = testRoot.AddComponent<GameplayTerrainBootstrap>();
            bootstrap.ConfigureForTests(generator, streaming, spawner, spawnPoint: spawnObj.transform, autoStart: false);

            return new TerrainHarness
            {
                Generator = generator,
                Streaming = streaming,
                Spawner = spawner,
                Bootstrap = bootstrap
            };
        }

        private GameObject CreateRuntimeChunkTemplate()
        {
            int groundLayer = ResolveLayer("Ground", 6);
            GameObject root = new GameObject("RuntimeTerrainChunkTemplate");
            root.SetActive(false);
            root.layer = groundLayer;

            GameObject soil = new GameObject("SoilMesh");
            soil.transform.SetParent(root.transform, false);
            MeshFilter soilMf = soil.AddComponent<MeshFilter>();
            MeshRenderer soilMr = soil.AddComponent<MeshRenderer>();

            GameObject grass = new GameObject("GrassSurface");
            grass.transform.SetParent(root.transform, false);
            MeshFilter grassMf = grass.AddComponent<MeshFilter>();
            MeshRenderer grassMr = grass.AddComponent<MeshRenderer>();

            GameObject col = new GameObject("GroundCollider");
            col.layer = groundLayer;
            col.transform.SetParent(root.transform, false);
            EdgeCollider2D edge = col.AddComponent<EdgeCollider2D>();

            TerrainChunk chunk = root.AddComponent<TerrainChunk>();
            chunk.ConfigureForTests(soilMf, soilMr, grassMf, grassMr, edge);
            return root;
        }

        private GameObject CreateRuntimeVehicleTemplate()
        {
            int groundLayer = ResolveLayer("Ground", 6);
            int bodyLayer = ResolveLayer("VehicleBody", 7);
            int wheelLayer = ResolveLayer("VehicleWheel", 8);

            GameObject root = new GameObject("RuntimeJeepTemplate");
            root.SetActive(false);

            GameObject chassis = new GameObject("Chassis");
            chassis.layer = bodyLayer;
            chassis.transform.SetParent(root.transform, false);
            Rigidbody2D chassisRb = chassis.AddComponent<Rigidbody2D>();
            BoxCollider2D chassisCol = chassis.AddComponent<BoxCollider2D>();
            chassisCol.size = new Vector2(2.6f, 0.7f);
            chassisCol.offset = new Vector2(0f, 0.05f);
            chassisCol.sharedMaterial = chassisMat;

            GameObject front = new GameObject("FrontWheel");
            front.layer = wheelLayer;
            front.transform.SetParent(root.transform, false);
            front.transform.localPosition = new Vector3(0.95f, -0.52f, 0f);
            Rigidbody2D frontRb = front.AddComponent<Rigidbody2D>();
            CircleCollider2D frontCol = front.AddComponent<CircleCollider2D>();
            frontCol.radius = 0.38f;
            frontCol.sharedMaterial = tireMat;
            WheelGroundSensor frontSensor = front.AddComponent<WheelGroundSensor>();
            frontSensor.Configure(WheelRole.Front, frontRb, 1 << groundLayer, 0.08f, 0.15f);

            GameObject rear = new GameObject("RearWheel");
            rear.layer = wheelLayer;
            rear.transform.SetParent(root.transform, false);
            rear.transform.localPosition = new Vector3(-0.95f, -0.52f, 0f);
            Rigidbody2D rearRb = rear.AddComponent<Rigidbody2D>();
            CircleCollider2D rearCol = rear.AddComponent<CircleCollider2D>();
            rearCol.radius = 0.38f;
            rearCol.sharedMaterial = tireMat;
            WheelGroundSensor rearSensor = rear.AddComponent<WheelGroundSensor>();
            rearSensor.Configure(WheelRole.Rear, rearRb, 1 << groundLayer, 0.08f, 0.15f);

            WheelJoint2D frontJoint = chassis.AddComponent<WheelJoint2D>();
            frontJoint.connectedBody = frontRb;
            frontJoint.anchor = new Vector2(0.95f, -0.52f);
            frontJoint.autoConfigureConnectedAnchor = false;
            frontJoint.connectedAnchor = Vector2.zero;
            frontJoint.enableCollision = false;

            WheelJoint2D rearJoint = chassis.AddComponent<WheelJoint2D>();
            rearJoint.connectedBody = rearRb;
            rearJoint.anchor = new Vector2(-0.95f, -0.52f);
            rearJoint.autoConfigureConnectedAnchor = false;
            rearJoint.connectedAnchor = Vector2.zero;
            rearJoint.enableCollision = false;

            VehicleSuspension suspension = root.AddComponent<VehicleSuspension>();
            suspension.ConfigureSlots(new[]
            {
                new WheelSuspensionSlot { role = WheelRole.Front, wheelJoint = frontJoint, wheelRigidbody = frontRb, wheelCollider = frontCol, restLocalAnchor = new Vector2(0.95f, -0.52f) },
                new WheelSuspensionSlot { role = WheelRole.Rear, wheelJoint = rearJoint, wheelRigidbody = rearRb, wheelCollider = rearCol, restLocalAnchor = new Vector2(-0.95f, -0.52f) }
            });

            WheelMotorController motor = root.AddComponent<WheelMotorController>();
            motor.Configure(suspension);

            VehicleGroundState groundState = root.AddComponent<VehicleGroundState>();
            groundState.ConfigureSensors(new[] { frontSensor, rearSensor }, 1 << groundLayer, 0.08f, 0.15f);

            AirRotationController airCtrl = root.AddComponent<AirRotationController>();
            airCtrl.Configure(chassisRb);

            VehicleController controller = root.AddComponent<VehicleController>();
            controller.ConfigureForTests(null, chassisRb, chassisCol, suspension, motor, groundState, airCtrl);

            return root;
        }

        private static void AssignVehiclePrefabToConfig(VehicleConfig cfg, GameObject prefab)
        {
            var field = typeof(VehicleConfig).GetField("vehiclePrefab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field?.SetValue(cfg, prefab);
        }

        private static int ResolveLayer(string layerName, int fallbackIndex)
        {
            int idx = LayerMask.NameToLayer(layerName);
            return idx >= 0 ? idx : fallbackIndex;
        }

        private sealed class TerrainHarness
        {
            public TerrainGenerator Generator;
            public TerrainStreamingController Streaming;
            public VehicleSpawner Spawner;
            public GameplayTerrainBootstrap Bootstrap;
        }
    }
}
