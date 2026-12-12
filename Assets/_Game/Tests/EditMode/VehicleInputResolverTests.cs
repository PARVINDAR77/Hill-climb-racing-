using HillRacing.Configuration;
using HillRacing.Input;
using NUnit.Framework;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class VehicleInputResolverTests
    {
        [Test]
        public void VehicleInputState_ClampsOutOfRangeAndNanValues()
        {
            var clampedHigh = new VehicleInputState(2.5f, 1.4f, true);
            Assert.AreEqual(1f, clampedHigh.Throttle);
            Assert.AreEqual(1f, clampedHigh.Brake);
            Assert.IsTrue(clampedHigh.ResetRequested);
            Assert.IsTrue(clampedHigh.HasBothPedals);

            var clampedLow = new VehicleInputState(-0.5f, float.NaN, false);
            Assert.AreEqual(0f, clampedLow.Throttle);
            Assert.AreEqual(0f, clampedLow.Brake);
            Assert.IsFalse(clampedLow.HasThrottle);
            Assert.IsFalse(clampedLow.HasBrake);
        }

        [Test]
        public void VehicleInputState_AppliesDeadzoneThreshold()
        {
            var belowDeadzone = new VehicleInputState(0.005f, 0.01f);
            Assert.AreEqual(0f, belowDeadzone.Throttle);
            Assert.AreEqual(0f, belowDeadzone.Brake);
            Assert.IsFalse(belowDeadzone.HasThrottle);
            Assert.IsFalse(belowDeadzone.HasBrake);

            var aboveDeadzone = new VehicleInputState(0.02f, 0.05f);
            Assert.IsTrue(aboveDeadzone.HasThrottle);
            Assert.IsTrue(aboveDeadzone.HasBrake);
        }

        [Test]
        public void Combine_TakesMaxPedalValuesAndOrsResetFlag()
        {
            var keyboard = new VehicleInputState(0.4f, 0f, false);
            var touch = new VehicleInputState(1f, 0.8f, true);

            VehicleInputState combined = VehicleInputResolver.Combine(keyboard, touch);

            Assert.AreEqual(1f, combined.Throttle, 0.0001f);
            Assert.AreEqual(0.8f, combined.Brake, 0.0001f);
            Assert.IsTrue(combined.ResetRequested);
        }

        [Test]
        public void ResolveConflicts_BrakePriority_SuppressesThrottle()
        {
            var both = new VehicleInputState(1f, 0.9f, true);

            VehicleInputState resolved = VehicleInputResolver.ResolveConflicts(both, SimultaneousInputPriority.BrakePriority);

            Assert.AreEqual(0f, resolved.Throttle);
            Assert.AreEqual(0.9f, resolved.Brake, 0.0001f);
            Assert.IsTrue(resolved.ResetRequested);
        }

        [Test]
        public void ResolveConflicts_GasPriority_SuppressesBrake()
        {
            var both = new VehicleInputState(0.75f, 1f, false);

            VehicleInputState resolved = VehicleInputResolver.ResolveConflicts(both, SimultaneousInputPriority.GasPriority);

            Assert.AreEqual(0.75f, resolved.Throttle, 0.0001f);
            Assert.AreEqual(0f, resolved.Brake);
            Assert.IsFalse(resolved.ResetRequested);
        }

        [Test]
        public void ResolveConflicts_CancelBoth_ClearsBothPedalsButPreservesReset()
        {
            var both = new VehicleInputState(1f, 1f, true);

            VehicleInputState resolved = VehicleInputResolver.ResolveConflicts(both, SimultaneousInputPriority.CancelBoth);

            Assert.AreEqual(0f, resolved.Throttle);
            Assert.AreEqual(0f, resolved.Brake);
            Assert.IsTrue(resolved.ResetRequested);
        }

        [Test]
        public void ResolveConflicts_SinglePedal_ReturnsUnchanged()
        {
            var gasOnly = new VehicleInputState(0.85f, 0f, false);
            VehicleInputState resolved = VehicleInputResolver.ResolveConflicts(gasOnly, SimultaneousInputPriority.BrakePriority);

            Assert.AreEqual(0.85f, resolved.Throttle, 0.0001f);
            Assert.AreEqual(0f, resolved.Brake);
        }
    }
}
