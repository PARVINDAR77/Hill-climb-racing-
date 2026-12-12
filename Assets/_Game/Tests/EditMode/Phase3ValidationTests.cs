using HillRacing.Editor;
using NUnit.Framework;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class Phase3ValidationTests
    {
        [Test]
        public void Phase3VehicleAssetsPrefabsAndScene_PassEditorValidation()
        {
            bool passed = Phase3VehicleValidator.RunValidation(logResults: true);
            Assert.IsTrue(passed, "Phase 3 validation failed. Check Console errors for details.");
        }
    }
}
