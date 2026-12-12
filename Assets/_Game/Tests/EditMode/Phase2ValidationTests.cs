using HillRacing.Editor;
using NUnit.Framework;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class Phase2ValidationTests
    {
        [Test]
        public void Phase2StartupAssetsAndPrefabs_PassEditorValidation()
        {
            bool passed = Phase2StartupValidator.RunValidation(logResults: true);
            Assert.IsTrue(passed, "Phase 2 validation failed. Check Console errors for details.");
        }
    }
}
