using System.Collections;
using HillRacing.Configuration;
using HillRacing.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HillRacing.Tests.PlayMode
{
    [TestFixture]
    public sealed class AppBootstrapperSmokeTests
    {
        private GameConfig runtimeConfig;
        private GameObject primaryBootstrapObject;
        private GameObject duplicateBootstrapObject;

        [TearDown]
        public void TearDown()
        {
            if (duplicateBootstrapObject != null)
            {
                Object.Destroy(duplicateBootstrapObject);
                duplicateBootstrapObject = null;
            }

            if (primaryBootstrapObject != null)
            {
                Object.Destroy(primaryBootstrapObject);
                primaryBootstrapObject = null;
            }

            if (runtimeConfig != null)
            {
                Object.Destroy(runtimeConfig);
                runtimeConfig = null;
            }

            AppServices.Reset();
        }

        [UnityTest]
        public IEnumerator AppBootstrapper_InitializesServicesAndAppliesTargetFrameRate()
        {
            runtimeConfig = GameConfig.CreateRuntimeInstance(
                targetFrameRate: 60,
                autoTransitionFromBootstrap: false);

            primaryBootstrapObject = new GameObject("TestAppBootstrapper");
            primaryBootstrapObject.SetActive(false);

            AppBootstrapper bootstrapper = primaryBootstrapObject.AddComponent<AppBootstrapper>();
            bootstrapper.ConfigureForTests(runtimeConfig);

            primaryBootstrapObject.SetActive(true);
            yield return null;

            Assert.IsTrue(bootstrapper.IsBootstrapped);
            Assert.IsTrue(AppServices.IsInitialized);
            Assert.AreSame(runtimeConfig, AppServices.Config);
            Assert.AreEqual(60, Application.targetFrameRate);
            Assert.AreEqual(GameState.Bootstrapping, AppServices.GameState.CurrentState);
        }

        [UnityTest]
        public IEnumerator AppBootstrapper_DestroysDuplicatePersistentInstance()
        {
            runtimeConfig = GameConfig.CreateRuntimeInstance(
                targetFrameRate: 60,
                autoTransitionFromBootstrap: false);

            primaryBootstrapObject = new GameObject("PrimaryBootstrapper");
            primaryBootstrapObject.SetActive(false);
            AppBootstrapper primary = primaryBootstrapObject.AddComponent<AppBootstrapper>();
            primary.ConfigureForTests(runtimeConfig);
            primaryBootstrapObject.SetActive(true);
            yield return null;

            LogAssert.Expect(LogType.Warning, "[HillRacing] Duplicate AppBootstrapper detected. Destroying duplicate instance.");

            duplicateBootstrapObject = new GameObject("DuplicateBootstrapper");
            duplicateBootstrapObject.SetActive(false);
            AppBootstrapper duplicate = duplicateBootstrapObject.AddComponent<AppBootstrapper>();
            duplicate.ConfigureForTests(runtimeConfig);
            duplicateBootstrapObject.SetActive(true);
            yield return null;

            Assert.IsTrue(duplicateBootstrapObject == null, "Duplicate AppBootstrapper GameObject should be destroyed.");
            Assert.AreSame(primary, AppBootstrapper.ActiveInstance);
        }
    }
}
