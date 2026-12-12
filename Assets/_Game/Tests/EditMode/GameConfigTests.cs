using HillRacing.Configuration;
using NUnit.Framework;
using UnityEngine;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class GameConfigTests
    {
        private GameConfig config;

        [TearDown]
        public void TearDown()
        {
            if (config != null)
            {
                Object.DestroyImmediate(config);
                config = null;
            }
        }

        [Test]
        public void DefaultRuntimeInstance_IsValid()
        {
            config = GameConfig.CreateRuntimeInstance();

            bool isValid = config.Validate(out string error);

            Assert.IsTrue(isValid, error);
            Assert.AreEqual(60, config.TargetFrameRate);
            Assert.AreEqual(new Vector2Int(1920, 1080), config.ReferenceResolution);
            Assert.AreEqual("Bootstrap", config.BootstrapSceneName);
            Assert.AreEqual("MainMenu", config.DefaultSceneName);
            Assert.AreEqual("Gameplay", config.GameplaySceneName);
        }

        [Test]
        public void Validate_FailsWhenTargetFrameRateBelowMinimum()
        {
            config = GameConfig.CreateRuntimeInstance(targetFrameRate: 15);

            bool isValid = config.Validate(out string error);

            Assert.IsFalse(isValid);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void Validate_FailsWhenResolutionNonPositive()
        {
            config = GameConfig.CreateRuntimeInstance(referenceResolution: new Vector2Int(0, 1080));

            bool isValid = config.Validate(out string error);

            Assert.IsFalse(isValid);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void Validate_FailsWhenDefaultSceneMatchesBootstrapScene()
        {
            config = GameConfig.CreateRuntimeInstance(
                bootstrapSceneName: "Bootstrap",
                defaultSceneName: "Bootstrap");

            bool isValid = config.Validate(out string error);

            Assert.IsFalse(isValid);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void Validate_FailsWhenSceneNameIsBlank()
        {
            config = GameConfig.CreateRuntimeInstance(defaultSceneName: "   ");

            bool isValid = config.Validate(out string error);

            Assert.IsFalse(isValid);
            Assert.IsNotEmpty(error);
        }
    }
}
