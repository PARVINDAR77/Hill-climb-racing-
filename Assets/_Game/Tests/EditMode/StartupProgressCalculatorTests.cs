using HillRacing.Core.Startup;
using NUnit.Framework;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class StartupProgressCalculatorTests
    {
        [Test]
        public void NormalizeUnitySceneProgress_MapsZeroToPointNineIntoZeroToOne()
        {
            Assert.AreEqual(0f, StartupProgressCalculator.NormalizeUnitySceneProgress(-0.2f), 0.0001f);
            Assert.AreEqual(0f, StartupProgressCalculator.NormalizeUnitySceneProgress(0f), 0.0001f);
            Assert.AreEqual(0.5f, StartupProgressCalculator.NormalizeUnitySceneProgress(0.45f), 0.001f);
            Assert.AreEqual(1f, StartupProgressCalculator.NormalizeUnitySceneProgress(0.9f), 0.0001f);
            Assert.AreEqual(1f, StartupProgressCalculator.NormalizeUnitySceneProgress(1.0f), 0.0001f);
        }

        [Test]
        public void UpdateTarget_RemainsBoundedAndNeverReachesHundredBeforeCompletion()
        {
            var calc = new StartupProgressCalculator(0.15f, 0.15f, 0.65f, 0.05f);

            float target = calc.UpdateTarget(1f, 1f, 1f, 1f, allWorkComplete: false);

            Assert.GreaterOrEqual(target, 0f);
            Assert.Less(target, 1f);

            for (int i = 0; i < 60; i++)
            {
                calc.StepDisplayedProgress(0.1f, 5f);
            }

            Assert.Less(calc.DisplayedProgress, 1f);
            Assert.LessOrEqual(calc.GetDisplayedPercentage(), 99);
        }

        [Test]
        public void DisplayedProgress_IsStrictlyMonotonicEvenIfStageInputDrops()
        {
            var calc = new StartupProgressCalculator();

            calc.UpdateTarget(1f, 1f, 0.6f, 0f, allWorkComplete: false);
            float first = calc.StepDisplayedProgress(0.2f, 4f);

            // Simulate a noisy lower scene value; target and displayed progress must not move backward.
            calc.UpdateTarget(1f, 1f, 0.2f, 0f, allWorkComplete: false);
            float second = calc.StepDisplayedProgress(0.2f, 4f);

            Assert.GreaterOrEqual(second, first);
            Assert.GreaterOrEqual(calc.TargetProgress, first);
        }

        [Test]
        public void UpdateTarget_ReachesOneHundredPercentWhenAllWorkComplete()
        {
            var calc = new StartupProgressCalculator();

            calc.UpdateTarget(1f, 1f, 1f, 1f, allWorkComplete: true);
            for (int i = 0; i < 50; i++)
            {
                calc.StepDisplayedProgress(0.1f, 5f);
            }

            Assert.AreEqual(1f, calc.TargetProgress, 0.0001f);
            Assert.AreEqual(1f, calc.DisplayedProgress, 0.001f);
            Assert.AreEqual(100, calc.GetDisplayedPercentage());
        }
    }
}
