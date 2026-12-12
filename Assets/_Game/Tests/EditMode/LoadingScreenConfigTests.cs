using HillRacing.Configuration;
using NUnit.Framework;
using UnityEngine;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class LoadingScreenConfigTests
    {
        private LoadingScreenConfig config;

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
            config = LoadingScreenConfig.CreateRuntimeInstance();

            bool isValid = config.Validate(out string error);

            Assert.IsTrue(isValid, error);
            Assert.AreEqual("MainMenu", config.TargetSceneName);
            Assert.AreEqual(0.4f, config.SplashFadeInDuration, 0.001f);
            Assert.AreEqual(0.8f, config.SplashVisibleDuration, 0.001f);
            Assert.AreEqual(0.4f, config.SplashFadeOutDuration, 0.001f);
            Assert.IsNotNull(config.GameplayTips);
            Assert.GreaterOrEqual(config.GameplayTips.Length, 5);
        }

        [Test]
        public void Validate_FailsWhenTargetSceneIsEmpty()
        {
            config = LoadingScreenConfig.CreateRuntimeInstance(targetSceneName: "   ");

            bool isValid = config.Validate(out string error);

            Assert.IsFalse(isValid);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void Validate_FailsWhenTargetSceneMatchesBootstrap()
        {
            config = LoadingScreenConfig.CreateRuntimeInstance(targetSceneName: "Bootstrap");

            bool isValid = config.Validate(out string error, bootstrapSceneName: "Bootstrap");

            Assert.IsFalse(isValid);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void Validate_FailsWhenSplashDurationIsNegative()
        {
            config = LoadingScreenConfig.CreateRuntimeInstance(splashVisible: -0.5f);

            bool isValid = config.Validate(out string error);

            Assert.IsFalse(isValid);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void Validate_FailsWhenSmoothingSpeedNonPositive()
        {
            config = LoadingScreenConfig.CreateRuntimeInstance(progressSmoothingSpeed: 0f);

            bool isValid = config.Validate(out string error);

            Assert.IsFalse(isValid);
            Assert.IsNotEmpty(error);
        }
    }
}
