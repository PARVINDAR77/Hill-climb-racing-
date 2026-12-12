using HillRacing.Editor;
using NUnit.Framework;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class Phase4ValidationTests
    {
        [Test]
        public void Phase4TerrainAssetsPrefabsAndScenes_PassEditorValidation()
        {
            bool passed = Phase4TerrainValidator.RunValidation(logResults: true);
            Assert.IsTrue(passed, "Phase 4 validation failed. Check Console errors for details.");
        }
    }
}
