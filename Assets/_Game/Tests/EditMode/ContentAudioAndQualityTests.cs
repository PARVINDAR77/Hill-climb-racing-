using System.Collections.Generic;
using HillRacing.Configuration;
using HillRacing.Editor;
using NUnit.Framework;
using UnityEngine;

namespace HillRacing.Tests.EditMode
{
    public sealed class ContentAudioAndQualityTests
    {
        [Test]
        public void AudioConfig_And_QualityConfig_ValidateCleanly()
        {
            AudioConfig audio = AudioConfig.CreateRuntimeInstance();
            QualityConfig quality = QualityConfig.CreateRuntimeInstance();

            Assert.IsTrue(audio.Validate(out string aErr), aErr);
            Assert.IsTrue(quality.Validate(out string qErr), qErr);

            QualityTierSettings low = quality.GetPreset(GraphicsQualityTier.Low);
            QualityTierSettings high = quality.GetPreset(GraphicsQualityTier.High);
            Assert.Less(low.particleDensityScale, high.particleDensityScale);
            Assert.AreEqual(30, low.recommendedTargetFps);
            Assert.AreEqual(60, high.recommendedTargetFps);

            Object.DestroyImmediate(audio);
            Object.DestroyImmediate(quality);
        }

        [Test]
        public void StageConfig_ValidatesGravityBounds()
        {
            StageConfig moon = StageConfig.CreateRuntimeInstance("moon", "Lunar Crater", 12000, -2.4f);
            Assert.IsTrue(moon.Validate(out string err), err);

            StageConfig bad = StageConfig.CreateRuntimeInstance("bad", "Bad", 0, 5.0f);
            Assert.IsFalse(bad.Validate(out _));

            Object.DestroyImmediate(moon);
            Object.DestroyImmediate(bad);
        }

        [Test]
        public void Phase6To15FullGameValidator_PassesWithZeroErrors()
        {
            List<string> errors = Phase6To15Validators.ValidateAll();
            Assert.AreEqual(0, errors.Count, "Full game validator reported errors:\n" + string.Join("\n", errors));
        }
    }
}
