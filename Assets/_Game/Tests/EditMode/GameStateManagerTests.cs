using HillRacing.Core;
using NUnit.Framework;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class GameStateManagerTests
    {
        [Test]
        public void Constructor_SetsInitialState()
        {
            var manager = new GameStateManager(GameState.Bootstrapping);

            Assert.AreEqual(GameState.Bootstrapping, manager.CurrentState);
        }

        [Test]
        public void SetState_UpdatesStateAndInvokesEvent()
        {
            var manager = new GameStateManager(GameState.Bootstrapping);
            GameState capturedPrevious = GameState.Uninitialized;
            GameState capturedNext = GameState.Uninitialized;
            int callCount = 0;

            manager.StateChanged += (prev, next) =>
            {
                capturedPrevious = prev;
                capturedNext = next;
                callCount++;
            };

            bool changed = manager.SetState(GameState.MainMenu);

            Assert.IsTrue(changed);
            Assert.AreEqual(GameState.MainMenu, manager.CurrentState);
            Assert.AreEqual(GameState.Bootstrapping, capturedPrevious);
            Assert.AreEqual(GameState.MainMenu, capturedNext);
            Assert.AreEqual(1, callCount);
        }

        [Test]
        public void SetState_SameStateReturnsFalseWithoutRaisingEvent()
        {
            var manager = new GameStateManager(GameState.MainMenu);
            int callCount = 0;
            manager.StateChanged += (_, _) => callCount++;

            bool changed = manager.SetState(GameState.MainMenu);

            Assert.IsFalse(changed);
            Assert.AreEqual(0, callCount);
        }
    }
}
