using HillRacing.Core.Startup;
using NUnit.Framework;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class SceneLoadingServiceTests
    {
        private sealed class FakeAsyncSceneOp : IAsyncSceneOperation
        {
            public float Progress { get; set; }
            public bool IsDone { get; set; }
            public bool AllowSceneActivation { get; set; } = true;
        }

        [Test]
        public void ValidateTargetScene_RejectsEmptyAndMissingScenes()
        {
            var service = new SceneLoadingService(
                canLoadSceneCheck: name => name == "MainMenu",
                asyncLoadFactory: _ => new FakeAsyncSceneOp());

            Assert.IsFalse(service.ValidateTargetScene("", out string emptyErr));
            Assert.IsNotEmpty(emptyErr);

            Assert.IsFalse(service.ValidateTargetScene("NonExistentScene", out string missingErr));
            Assert.IsNotEmpty(missingErr);

            Assert.IsTrue(service.ValidateTargetScene("MainMenu", out string okErr));
            Assert.IsEmpty(okErr);
        }

        [Test]
        public void BeginLoadAsync_HoldsActivationNormalizesProgressAndPreventsDuplicateLoad()
        {
            var fakeOp = new FakeAsyncSceneOp { Progress = 0.45f, IsDone = false };
            int factoryCalls = 0;

            var service = new SceneLoadingService(
                canLoadSceneCheck: name => name == "MainMenu",
                asyncLoadFactory: _ =>
                {
                    factoryCalls++;
                    return fakeOp;
                });

            bool started = service.BeginLoadAsync("MainMenu", holdActivation: true);
            bool duplicate = service.BeginLoadAsync("MainMenu", holdActivation: true);

            Assert.IsTrue(started);
            Assert.IsFalse(duplicate);
            Assert.AreEqual(1, factoryCalls);
            Assert.IsTrue(service.IsLoading);
            Assert.IsFalse(fakeOp.AllowSceneActivation);
            Assert.AreEqual(0.5f, service.NormalizedProgress, 0.001f);
            Assert.IsFalse(service.IsReadyToActivate);

            fakeOp.Progress = 0.9f;
            Assert.IsTrue(service.IsReadyToActivate);
            Assert.AreEqual(1f, service.NormalizedProgress, 0.0001f);

            bool activated = service.ActivateLoadedScene();
            Assert.IsTrue(activated);
            Assert.IsTrue(fakeOp.AllowSceneActivation);

            fakeOp.IsDone = true;
            Assert.IsTrue(service.IsCompleted);
            Assert.IsFalse(service.IsLoading);
        }

        [Test]
        public void BeginLoadAsync_ReportsErrorWhenSceneMissing()
        {
            var service = new SceneLoadingService(
                canLoadSceneCheck: _ => false,
                asyncLoadFactory: _ => new FakeAsyncSceneOp());

            bool started = service.BeginLoadAsync("MissingScene", holdActivation: true);

            Assert.IsFalse(started);
            Assert.IsTrue(service.HasError);
            Assert.IsNotEmpty(service.LastError);
        }
    }
}
