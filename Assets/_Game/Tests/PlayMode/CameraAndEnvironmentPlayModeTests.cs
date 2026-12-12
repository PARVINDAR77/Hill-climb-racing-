using System.Collections;
using HillRacing.Camera;
using HillRacing.Configuration;
using HillRacing.Environment;
using HillRacing.Environment.Clouds;
using HillRacing.Environment.Decorations;
using HillRacing.Environment.Parallax;
using HillRacing.Environment.Vegetation;
using HillRacing.Terrain.Streaming;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HillRacing.Tests.PlayMode
{
    [TestFixture]
    public sealed class CameraAndEnvironmentPlayModeTests
    {
        private GameObject testRoot;
        private CameraConfig camConfig;
        private EnvironmentConfig envConfig;
        private TerrainConfig terrainConfig;
        private GameObject chunkTemplateObj;
        private Texture2D dummyTex;
        private Sprite dummySprite;

        [TearDown]
        public void TearDown()
        {
            if (testRoot != null) { Object.Destroy(testRoot); testRoot = null; }
            if (chunkTemplateObj != null) { Object.Destroy(chunkTemplateObj); chunkTemplateObj = null; }
            if (camConfig != null) { Object.Destroy(camConfig); camConfig = null; }
            if (envConfig != null) { Object.Destroy(envConfig); envConfig = null; }
            if (terrainConfig != null) { Object.Destroy(terrainConfig); terrainConfig = null; }
            if (dummySprite != null) { Object.Destroy(dummySprite); dummySprite = null; }
            if (dummyTex != null) { Object.Destroy(dummyTex); dummyTex = null; }
        }

        [UnityTest]
        public IEnumerator Camera_FollowsTargetWithoutInheritingRotation_AndHandlesForwardReverseAndReset()
        {
            Rig rig = CreateCameraEnvironmentRig();

            // Place vehicle target at origin, rotated 42 degrees to verify camera NEVER inherits chassis tilt
            rig.TargetObj.transform.SetPositionAndRotation(new Vector3(0f, 1f, 0f), Quaternion.Euler(0f, 0f, 42f));
            rig.TargetProvider.SetTransformTarget(rig.TargetObj.transform);
            rig.CameraCtrl.SnapToTargetAndReset();

            Assert.AreEqual(0f, rig.CameraObj.transform.eulerAngles.z, 0.01f, "Camera must stay upright on snap.");
            float initialCamX = rig.CameraObj.transform.position.x;

            // Simulate forward motion
            for (int i = 0; i < 45; i++)
            {
                rig.TargetObj.transform.position += new Vector3(0.25f, 0f, 0f);
                rig.TargetObj.transform.rotation = Quaternion.Euler(0f, 0f, 35f);
                rig.CameraCtrl.StepCamera(0.02f);
                yield return null;
            }

            Assert.Greater(rig.CameraObj.transform.position.x, initialCamX + 4f, "Camera should smoothly follow forward target.");
            Assert.AreEqual(0f, rig.CameraObj.transform.eulerAngles.z, 0.01f, "Camera must not inherit target rotation.");
            Assert.GreaterOrEqual(rig.CameraCtrl.CurrentOrthographicSize, camConfig.MinOrthographicSize);
            Assert.LessOrEqual(rig.CameraCtrl.CurrentOrthographicSize, camConfig.MaxOrthographicSize);

            // Reset target back to spawn and snap camera
            rig.TargetObj.transform.SetPositionAndRotation(new Vector3(0f, 1f, 0f), Quaternion.identity);
            rig.CameraCtrl.SnapToTargetAndReset();

            Assert.AreEqual(initialCamX, rig.CameraObj.transform.position.x, 0.25f, "Camera reset must immediately restore starting framing.");
            Assert.AreEqual(camConfig.DefaultOrthographicSize, rig.CameraCtrl.CurrentOrthographicSize, 0.05f);
        }

        [UnityTest]
        public IEnumerator Environment_UpdatesParallaxTilesRecyclesOnForwardReverseZoomAndReset_WithNoDuplicates()
        {
            Rig rig = CreateCameraEnvironmentRig();

            rig.TargetObj.transform.position = Vector3.zero;
            rig.TargetProvider.SetTransformTarget(rig.TargetObj.transform);
            rig.CameraCtrl.SnapToTargetAndReset();
            Assert.IsTrue(rig.EnvCtrl.Initialize(rig.CameraCtrl, rig.TerrainGen));

            int initialTiles = rig.EnvCtrl.ActiveBackgroundTileCount;
            Assert.Greater(initialTiles, 3, "Sky + 3 repeating background layers should be active.");
            Assert.AreEqual(envConfig.CloudCount, rig.EnvCtrl.ActiveCloudCount);
            Assert.Greater(rig.EnvCtrl.ActiveTerrainDecorationCount, 0, "Active terrain chunks should spawn deterministic decorations.");

            Vector3 mtnPosStart = rig.ParallaxCtrl.DistantMountainsRepeater.Layer.transform.position;
            Vector3 nearPosStart = rig.ParallaxCtrl.NearHillsRepeater.Layer.transform.position;

            // Move camera far forward (+160 units) and test dynamic zoom up to max size
            for (int step = 1; step <= 20; step++)
            {
                float x = step * 8f;
                rig.TargetObj.transform.position = new Vector3(x, 2f, 0f);
                rig.CameraObj.GetComponent<UnityEngine.Camera>().orthographicSize = Mathf.Lerp(5.5f, 7.5f, step / 20f);
                rig.CameraCtrl.StepCamera(0.05f);
                yield return null;
            }

            Vector3 mtnPosMoved = rig.ParallaxCtrl.DistantMountainsRepeater.Layer.transform.position;
            Vector3 nearPosMoved = rig.ParallaxCtrl.NearHillsRepeater.Layer.transform.position;

            // Distant mountains (0.15) track closer to camera X than near hills (0.40) -> slower visual scroll
            Assert.Greater(mtnPosMoved.x - mtnPosStart.x, nearPosMoved.x - nearPosStart.x, "Parallax depth ratio violated.");
            Assert.LessOrEqual(rig.EnvCtrl.ActiveBackgroundTileCount, 24, "Repeating tiles should recycle and remain strictly bounded.");

            // Reverse into negative X coordinates
            for (float x = 140f; x >= -120f; x -= 20f)
            {
                rig.TargetObj.transform.position = new Vector3(x, 0f, 0f);
                rig.CameraCtrl.StepCamera(0.05f);
                yield return null;
            }

            Assert.Greater(rig.EnvCtrl.ActiveBackgroundTileCount, 3, "Reverse driving must maintain continuous background tile coverage.");

            // Recycle distant terrain chunk and confirm decoration spawner recycles cleanly
            int activeBeforeRecycle = rig.EnvCtrl.ActiveTerrainDecorationCount;
            rig.TerrainGen.RecycleChunk(4);
            rig.CameraCtrl.StepCamera(0.02f);
            Assert.LessOrEqual(rig.EnvCtrl.ActiveTerrainDecorationCount, activeBeforeRecycle);

            // Reset camera & environment -> no duplicate EnvironmentControllers
            rig.TargetObj.transform.position = Vector3.zero;
            rig.CameraCtrl.SnapToTargetAndReset();
            Assert.AreEqual(1, Object.FindObjectsByType<EnvironmentController>().Length);
            Assert.Greater(rig.EnvCtrl.ActiveBackgroundTileCount, 3);
        }

        private Rig CreateCameraEnvironmentRig()
        {
            testRoot = new GameObject("Phase5PlayModeTestRoot");

            dummyTex = new Texture2D(1024, 512, TextureFormat.RGBA32, false);
            dummySprite = Sprite.Create(dummyTex, new Rect(0, 0, 1024, 512), new Vector2(0.5f, 0f), 100f);

            camConfig = CameraConfig.CreateRuntimeInstance();
            envConfig = EnvironmentConfig.CreateRuntimeInstance();
            AssignDummySpritesToEnvConfig(envConfig, dummySprite);

            // Terrain setup for TerrainAwareCamera & TerrainDecorationSpawner
            terrainConfig = TerrainConfig.CreateRuntimeInstance();
            chunkTemplateObj = CreateRuntimeChunkTemplate();

            GameObject activeParent = new GameObject("ActiveChunks");
            activeParent.transform.SetParent(testRoot.transform, false);
            GameObject inactiveParent = new GameObject("InactiveChunks");
            inactiveParent.transform.SetParent(testRoot.transform, false);

            TerrainChunkPool pool = testRoot.AddComponent<TerrainChunkPool>();
            pool.Configure(chunkTemplateObj.GetComponent<TerrainChunk>(), activeParent.transform, inactiveParent.transform, 12);

            TerrainGenerator terrainGen = testRoot.AddComponent<TerrainGenerator>();
            terrainGen.ConfigureForTests(terrainConfig, pool, 12345);
            terrainGen.Initialize(12345);
            terrainGen.EnsureInitialTerrainReady(0f);

            // Target
            GameObject targetObj = new GameObject("FakeVehicleTarget");
            targetObj.transform.SetParent(testRoot.transform, false);

            // Camera
            GameObject camObj = new GameObject("TestGameplayCamera");
            camObj.transform.SetParent(testRoot.transform, false);
            UnityEngine.Camera cam = camObj.AddComponent<UnityEngine.Camera>();
            cam.orthographic = true;
            CameraTargetProvider provider = camObj.AddComponent<CameraTargetProvider>();
            GameplayCameraController camCtrl = camObj.AddComponent<GameplayCameraController>();
            camCtrl.ConfigureForTests(camConfig, cam, provider, terrainGen.QueryService);

            // Environment hierarchy
            GameObject envObj = new GameObject("Environment_Countryside");
            envObj.transform.SetParent(testRoot.transform, false);

            GameObject skyObj = new GameObject("Sky");
            skyObj.transform.SetParent(envObj.transform, false);
            SpriteRenderer skySr = skyObj.AddComponent<SpriteRenderer>();

            BackgroundTileRepeater mtnRep = CreateRepeater("DistantMountains", envObj.transform);
            BackgroundTileRepeater farRep = CreateRepeater("FarHills", envObj.transform);
            BackgroundTileRepeater nearRep = CreateRepeater("NearHills", envObj.transform);

            ParallaxController parallaxCtrl = envObj.AddComponent<ParallaxController>();
            parallaxCtrl.ConfigureForTests(skySr, mtnRep, farRep, nearRep);

            GameObject cloudObj = new GameObject("Clouds");
            cloudObj.transform.SetParent(envObj.transform, false);
            CloudController cloudCtrl = cloudObj.AddComponent<CloudController>();
            cloudCtrl.ConfigureForTests(cloudObj.AddComponent<ParallaxLayer>(), cloudObj.transform);

            GameObject vegObj = new GameObject("BackgroundVegetation");
            vegObj.transform.SetParent(envObj.transform, false);
            VegetationController vegCtrl = vegObj.AddComponent<VegetationController>();
            vegCtrl.ConfigureForTests(vegObj.AddComponent<ParallaxLayer>(), vegObj.transform, vegObj.AddComponent<EnvironmentObjectPool>());

            GameObject decoObj = new GameObject("TerrainDecorations");
            decoObj.transform.SetParent(envObj.transform, false);
            TerrainDecorationSpawner decoSpawner = decoObj.AddComponent<TerrainDecorationSpawner>();
            decoSpawner.ConfigureForTests(decoObj.transform, decoObj.AddComponent<EnvironmentObjectPool>());

            EnvironmentController envCtrl = envObj.AddComponent<EnvironmentController>();
            envCtrl.ConfigureForTests(envConfig, parallaxCtrl, cloudCtrl, vegCtrl, decoSpawner);

            return new Rig
            {
                TargetObj = targetObj,
                CameraObj = camObj,
                TargetProvider = provider,
                CameraCtrl = camCtrl,
                EnvCtrl = envCtrl,
                ParallaxCtrl = parallaxCtrl,
                TerrainGen = terrainGen
            };
        }

        private static BackgroundTileRepeater CreateRepeater(string name, Transform parent)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.AddComponent<ParallaxLayer>();
            return obj.AddComponent<BackgroundTileRepeater>();
        }

        private GameObject CreateRuntimeChunkTemplate()
        {
            GameObject root = new GameObject("TestChunkTemplate");
            root.SetActive(false);

            GameObject soil = new GameObject("Soil");
            soil.transform.SetParent(root.transform, false);
            GameObject grass = new GameObject("Grass");
            grass.transform.SetParent(root.transform, false);
            GameObject col = new GameObject("Col");
            col.transform.SetParent(root.transform, false);

            TerrainChunk chunk = root.AddComponent<TerrainChunk>();
            chunk.ConfigureForTests(
                soil.AddComponent<MeshFilter>(),
                soil.AddComponent<MeshRenderer>(),
                grass.AddComponent<MeshFilter>(),
                grass.AddComponent<MeshRenderer>(),
                col.AddComponent<EdgeCollider2D>());
            return root;
        }

        private static void AssignDummySpritesToEnvConfig(EnvironmentConfig cfg, Sprite s)
        {
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(EnvironmentConfig).GetField("skyGradientSprite", flags)?.SetValue(cfg, s);
            typeof(EnvironmentConfig).GetField("cloudSprites", flags)?.SetValue(cfg, new[] { s, s, s });
            typeof(EnvironmentConfig).GetField("backgroundTreeSprites", flags)?.SetValue(cfg, new[] { s, s });
            typeof(EnvironmentConfig).GetField("backgroundBushSprites", flags)?.SetValue(cfg, new[] { s });
            typeof(EnvironmentConfig).GetField("terrainDecorationSprites", flags)?.SetValue(cfg, new[] { s });

            foreach (string layerField in new[] { "distantMountains", "farHills", "nearHills" })
            {
                var fi = typeof(EnvironmentConfig).GetField(layerField, flags);
                if (fi != null)
                {
                    ParallaxLayerSettings settings = (ParallaxLayerSettings)fi.GetValue(cfg);
                    settings.tileSprite = s;
                    fi.SetValue(cfg, settings);
                }
            }
        }

        private sealed class Rig
        {
            public GameObject TargetObj;
            public GameObject CameraObj;
            public CameraTargetProvider TargetProvider;
            public GameplayCameraController CameraCtrl;
            public EnvironmentController EnvCtrl;
            public ParallaxController ParallaxCtrl;
            public TerrainGenerator TerrainGen;
        }
    }
}
