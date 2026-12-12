using HillRacing.Editor;
using NUnit.Framework;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class FoundationValidationTests
    {
        [Test]
        public void Phase1Foundation_PassesEditorValidationChecks()
        {
            bool passed = Phase1FoundationValidator.RunValidation(logResults: true);
            Assert.IsTrue(passed, "Phase 1 Foundation validation failed. Inspect Unity Console logs for details.");
        }
    }
}
