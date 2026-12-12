using HillRacing.Configuration;
using HillRacing.Input;
using HillRacing.Physics;
using NUnit.Framework;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class VehicleDriveLogicTests
    {
        private VehicleDriveLogic logic;

        [SetUp]
        public void SetUp()
        {
            logic = new VehicleDriveLogic();
        }

        [Test]
        public void IsWheelDriven_MatchesDrivetrainModes()
        {
            Assert.IsFalse(VehicleDriveLogic.IsWheelDriven(VehicleDrivetrainMode.RearWheelDrive, isFrontWheel: true, isRearWheel: false));
            Assert.IsTrue(VehicleDriveLogic.IsWheelDriven(VehicleDrivetrainMode.RearWheelDrive, isFrontWheel: false, isRearWheel: true));

            Assert.IsTrue(VehicleDriveLogic.IsWheelDriven(VehicleDrivetrainMode.FrontWheelDrive, isFrontWheel: true, isRearWheel: false));
            Assert.IsFalse(VehicleDriveLogic.IsWheelDriven(VehicleDrivetrainMode.FrontWheelDrive, isFrontWheel: false, isRearWheel: true));

            Assert.IsTrue(VehicleDriveLogic.IsWheelDriven(VehicleDrivetrainMode.AllWheelDrive, isFrontWheel: true, isRearWheel: false));
            Assert.IsTrue(VehicleDriveLogic.IsWheelDriven(VehicleDrivetrainMode.AllWheelDrive, isFrontWheel: false, isRearWheel: true));
        }

        [Test]
        public void ComputeSpeedLimitedMotorSpeed_RespectsLinearAndMotorCaps()
        {
            // Linear limit: (12 / 0.38) * 57.2957795 ~= 1809.34 deg/s -> capped by configured 1000 deg/s
            float cappedByMotor = VehicleDriveLogic.ComputeSpeedLimitedMotorSpeed(1000f, 12f, 0.38f);
            Assert.AreEqual(1000f, cappedByMotor, 0.01f);

            // Linear limit: (5 / 0.38) * 57.2957795 ~= 753.89 deg/s -> capped by linear speed
            float cappedByLinear = VehicleDriveLogic.ComputeSpeedLimitedMotorSpeed(1000f, 5f, 0.38f);
            Assert.AreEqual(753.89f, cappedByLinear, 0.5f);

            // Invalid values safely return 0
            Assert.AreEqual(0f, VehicleDriveLogic.ComputeSpeedLimitedMotorSpeed(1000f, 10f, 0f));
            Assert.AreEqual(0f, VehicleDriveLogic.ComputeSpeedLimitedMotorSpeed(0f, 10f, 0.38f));
            Assert.AreEqual(0f, VehicleDriveLogic.ComputeSpeedLimitedMotorSpeed(1000f, -2f, 0.38f));
        }

        [Test]
        public void Evaluate_NoInput_CoastsWithMotorDisabled()
        {
            WheelMotorCommand cmd = EvaluateDefault(VehicleInputState.Empty, forwardSpeed: 4f, dt: 0.02f);

            Assert.IsFalse(cmd.UseMotor);
            Assert.AreEqual(0f, cmd.TargetMotorSpeed);
            Assert.AreEqual(0f, cmd.MaxMotorTorque);
            Assert.AreEqual(VehicleDriveMode.Coasting, cmd.DriveMode);
        }

        [Test]
        public void Evaluate_ForwardThrottle_RampsProgressivelyWithConfiguredSign()
        {
            var gas = new VehicleInputState(1f, 0f);

            WheelMotorCommand firstStep = EvaluateDefault(gas, forwardSpeed: 0f, dt: 0.02f);
            WheelMotorCommand secondStep = EvaluateDefault(gas, forwardSpeed: 0.5f, dt: 0.02f);

            Assert.IsTrue(firstStep.UseMotor);
            Assert.AreEqual(VehicleDriveMode.AcceleratingForward, firstStep.DriveMode);
            Assert.Less(firstStep.TargetMotorSpeed, 0f, "Forward motor sign -1 should produce negative motor speed for clockwise wheel spin.");
            Assert.Greater(secondStep.MaxMotorTorque, firstStep.MaxMotorTorque, "Progressive smoothing should ramp torque over consecutive steps.");
        }

        [Test]
        public void Evaluate_AboveMaxForwardSpeed_DisablesMotorForNaturalCoasting()
        {
            var gas = new VehicleInputState(1f, 0f);

            WheelMotorCommand cmd = EvaluateDefault(gas, forwardSpeed: 13.5f, dt: 0.1f);

            Assert.IsFalse(cmd.UseMotor);
            Assert.AreEqual(VehicleDriveMode.AcceleratingForward, cmd.DriveMode);
        }

        [Test]
        public void Evaluate_BrakeWhileMovingForward_BrakesThenTransitionsToReverseWithHysteresis()
        {
            var brake = new VehicleInputState(0f, 1f);

            // Moving forward fast -> Braking mode with target speed 0
            WheelMotorCommand braking = EvaluateDefault(brake, forwardSpeed: 4.0f, dt: 0.1f);
            Assert.IsTrue(braking.UseMotor);
            Assert.AreEqual(VehicleDriveMode.Braking, braking.DriveMode);
            Assert.AreEqual(0f, braking.TargetMotorSpeed);
            Assert.Greater(braking.MaxMotorTorque, 0f);

            // Still above brakeToReverseThreshold (0.45) -> stays Braking
            WheelMotorCommand stillBraking = EvaluateDefault(brake, forwardSpeed: 0.55f, dt: 0.1f);
            Assert.AreEqual(VehicleDriveMode.Braking, stillBraking.DriveMode);

            // Drops below brakeToReverseThreshold -> enters Reversing (positive motor speed when forwardSign = -1)
            WheelMotorCommand reversing = EvaluateDefault(brake, forwardSpeed: 0.30f, dt: 0.1f);
            Assert.IsTrue(reversing.UseMotor);
            Assert.AreEqual(VehicleDriveMode.Reversing, reversing.DriveMode);
            Assert.Greater(reversing.TargetMotorSpeed, 0f);

            // Hysteresis band (0.45..0.75): small forward jitter at 0.60 should NOT flicker back to Braking
            WheelMotorCommand hysteresisHold = EvaluateDefault(brake, forwardSpeed: 0.60f, dt: 0.1f);
            Assert.AreEqual(VehicleDriveMode.Reversing, hysteresisHold.DriveMode);

            // Above reverseExitThreshold (0.75) -> cleanly returns to Braking
            WheelMotorCommand exitReverse = EvaluateDefault(brake, forwardSpeed: 0.90f, dt: 0.1f);
            Assert.AreEqual(VehicleDriveMode.Braking, exitReverse.DriveMode);
        }

        [Test]
        public void Evaluate_ReverseSpeedCap_DisablesMotorAtMaxReverseSpeed()
        {
            var brake = new VehicleInputState(0f, 1f);

            EvaluateDefault(brake, forwardSpeed: 0f, dt: 0.2f);
            WheelMotorCommand capped = EvaluateDefault(brake, forwardSpeed: -5.1f, dt: 0.2f);

            Assert.AreEqual(VehicleDriveMode.Reversing, capped.DriveMode);
            Assert.IsFalse(capped.UseMotor);
        }

        [Test]
        public void Reset_ClearsModeAndSmoothedPedalState()
        {
            EvaluateDefault(new VehicleInputState(1f, 0f), forwardSpeed: 2f, dt: 0.2f);
            Assert.AreEqual(VehicleDriveMode.AcceleratingForward, logic.CurrentMode);
            Assert.Greater(logic.SmoothedThrottle, 0f);

            logic.Reset();

            Assert.AreEqual(VehicleDriveMode.Coasting, logic.CurrentMode);
            Assert.AreEqual(0f, logic.SmoothedThrottle);
            Assert.AreEqual(0f, logic.SmoothedBrake);
        }

        [Test]
        public void ComputeAirControlTorque_AppliesCorrectDirectionAndRespectsVelocityLimit()
        {
            float gasTorque = VehicleDriveLogic.ComputeAirControlTorque(new VehicleInputState(1f, 0f), 0f, 18f, 220f);
            float brakeTorque = VehicleDriveLogic.ComputeAirControlTorque(new VehicleInputState(0f, 1f), 0f, 18f, 220f);
            float neutralTorque = VehicleDriveLogic.ComputeAirControlTorque(VehicleInputState.Empty, 0f, 18f, 220f);
            float cappedPositive = VehicleDriveLogic.ComputeAirControlTorque(new VehicleInputState(1f, 0f), 225f, 18f, 220f);
            float cappedNegative = VehicleDriveLogic.ComputeAirControlTorque(new VehicleInputState(0f, 1f), -225f, 18f, 220f);

            Assert.Greater(gasTorque, 0f, "Gas should pitch nose up (+Z CCW).");
            Assert.Less(brakeTorque, 0f, "Brake should pitch nose down (-Z CW).");
            Assert.AreEqual(0f, neutralTorque);
            Assert.AreEqual(0f, cappedPositive);
            Assert.AreEqual(0f, cappedNegative);
        }

        [Test]
        public void GroundState_ClassifyContactState_CoversAllCombinations()
        {
            Assert.AreEqual(VehicleContactState.Airborne, VehicleGroundState.ClassifyContactState(0, 2, false, false));
            Assert.AreEqual(VehicleContactState.AllGrounded, VehicleGroundState.ClassifyContactState(2, 2, true, true));
            Assert.AreEqual(VehicleContactState.FrontOnly, VehicleGroundState.ClassifyContactState(1, 2, true, false));
            Assert.AreEqual(VehicleContactState.RearOnly, VehicleGroundState.ClassifyContactState(1, 2, false, true));
            Assert.AreEqual(VehicleContactState.PartiallyGrounded, VehicleGroundState.ClassifyContactState(2, 3, true, true));
        }

        private WheelMotorCommand EvaluateDefault(VehicleInputState input, float forwardSpeed, float dt)
        {
            return logic.Evaluate(
                input: input,
                forwardSpeed: forwardSpeed,
                fixedDeltaTime: dt,
                maxMotorSpeed: 1000f,
                maxMotorTorque: 150f,
                reverseTorque: 110f,
                brakingTorque: 170f,
                accelerationResponse: 6f,
                maxForwardSpeed: 12f,
                maxReverseSpeed: 5f,
                wheelRadius: 0.38f,
                brakeToReverseThreshold: 0.45f,
                reverseExitThreshold: 0.75f,
                forwardMotorSign: -1f,
                torqueCurveMultiplier: 1f);
        }
    }
}
