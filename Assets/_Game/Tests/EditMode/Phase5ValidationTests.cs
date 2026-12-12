using HillRacing.Editor;
using NUnit.Framework;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class Phase5ValidationTests
    {
        [Test]
        public void Phase5CameraAndEnvironmentAssetsAndPrefabs_PassEditorValidation()
        {
            bool passed = Phase5CameraEnvironmentValidator.RunValidation(logResults: true);
            Assert.IsTrue(passed, "Phase 5 validation failed. Check Console errors for details.");
        }
    }
}
