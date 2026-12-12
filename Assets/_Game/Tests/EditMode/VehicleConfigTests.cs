using HillRacing.Configuration;
using NUnit.Framework;
using UnityEngine;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class VehicleConfigTests
    {
        private VehicleConfig config;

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
            config = VehicleConfig.CreateRuntimeInstance();

            bool isValid = config.Validate(out string error);

            Assert.IsTrue(isValid, error);
            Assert.IsEmpty(error);
            Assert.AreEqual(VehicleDrivetrainMode.RearWheelDrive, config.DrivetrainMode);
            Assert.AreEqual(-1f, config.ForwardMotorSpeedSign);
        }

        [Test]
        public void EmptyVehicleId_FailsValidation()
        {
            config = VehicleConfig.CreateRuntimeInstance(id: "   ");

            bool isValid = config.Validate(out string error);

            Assert.IsFalse(isValid);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void EmptyDisplayName_FailsValidation()
        {
            config = VehicleConfig.CreateRuntimeInstance(name: "");

            bool isValid = config.Validate(out string error);

            Assert.IsFalse(isValid);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void NonPositiveMass_FailsValidation()
        {
            config = VehicleConfig.CreateRuntimeInstance(chassisMass: 0f);

            bool isValid = config.Validate(out string error);

            Assert.IsFalse(isValid);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void NonPositiveWheelRadius_FailsValidation()
        {
            config = VehicleConfig.CreateRuntimeInstance(wheelRadius: -0.2f);

            bool isValid = config.Validate(out string error);

            Assert.IsFalse(isValid);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void InvalidSuspensionFrequency_FailsValidation()
        {
            config = VehicleConfig.CreateRuntimeInstance(suspensionFrequency: 0f);

            bool isValid = config.Validate(out string error);

            Assert.IsFalse(isValid);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void InvalidSuspensionDamping_FailsValidation()
        {
            config = VehicleConfig.CreateRuntimeInstance(suspensionDamping: 2.5f);

            bool isValid = config.Validate(out string error);

            Assert.IsFalse(isValid);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void NonPositiveSpeedLimits_FailValidation()
        {
            config = VehicleConfig.CreateRuntimeInstance(maxForwardSpeed: 0f);
            Assert.IsFalse(config.Validate(out _));

            Object.DestroyImmediate(config);
            config = VehicleConfig.CreateRuntimeInstance(maxReverseSpeed: -1f);
            Assert.IsFalse(config.Validate(out _));
        }

        [Test]
        public void EvaluateTorqueMultiplier_ClampsAndEvaluatesDefaultCurve()
        {
            config = VehicleConfig.CreateRuntimeInstance();

            float atZero = config.EvaluateTorqueMultiplier(0f);
            float atMax = config.EvaluateTorqueMultiplier(1f);
            float aboveOne = config.EvaluateTorqueMultiplier(2.5f);

            Assert.AreEqual(1.0f, atZero, 0.01f);
            Assert.AreEqual(0.45f, atMax, 0.01f);
            Assert.AreEqual(atMax, aboveOne, 0.001f);
        }
    }
}
