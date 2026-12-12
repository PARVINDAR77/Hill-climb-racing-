using System;
using HillRacing.Configuration;
using HillRacing.Core;
using NUnit.Framework;
using UnityEngine;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class AppServicesTests
    {
        private sealed class FakeSceneLoader : ISceneLoader
        {
            public string ActiveSceneName => "Bootstrap";
            public bool CanLoadScene(string sceneName) => !string.IsNullOrWhiteSpace(sceneName);
            public bool LoadScene(string sceneName) => CanLoadScene(sceneName);
            public AsyncOperation LoadSceneAsync(string sceneName) => null;
        }

        private GameConfig config;

        [SetUp]
        public void SetUp()
        {
            AppServices.Reset();
            config = GameConfig.CreateRuntimeInstance();
        }

        [TearDown]
        public void TearDown()
        {
            AppServices.Reset();
            if (config != null)
            {
                UnityEngine.Object.DestroyImmediate(config);
                config = null;
            }
        }

        [Test]
        public void Initialize_RegistersDependenciesAndSetsFlag()
        {
            var gameState = new GameStateManager(GameState.Bootstrapping);
            var sceneLoader = new FakeSceneLoader();

            AppServices.Initialize(config, gameState, sceneLoader);

            Assert.IsTrue(AppServices.IsInitialized);
            Assert.AreSame(config, AppServices.Config);
            Assert.AreSame(gameState, AppServices.GameState);
            Assert.AreSame(sceneLoader, AppServices.SceneLoader);
        }

        [Test]
        public void Initialize_ThrowsWhenAlreadyInitialized()
        {
            AppServices.Initialize(config, new GameStateManager(), new FakeSceneLoader());

            Assert.Throws<InvalidOperationException>(() =>
                AppServices.Initialize(config, new GameStateManager(), new FakeSceneLoader()));
        }

        [Test]
        public void Initialize_ThrowsWhenConfigIsNull()
        {
            Assert.Throws<ArgumentNullException>(() =>
                AppServices.Initialize(null, new GameStateManager(), new FakeSceneLoader()));
        }

        [Test]
        public void Reset_ClearsRegisteredServices()
        {
            AppServices.Initialize(config, new GameStateManager(), new FakeSceneLoader());

            AppServices.Reset();

            Assert.IsFalse(AppServices.IsInitialized);
            Assert.IsNull(AppServices.Config);
            Assert.IsNull(AppServices.GameState);
            Assert.IsNull(AppServices.SceneLoader);
        }
    }
}
