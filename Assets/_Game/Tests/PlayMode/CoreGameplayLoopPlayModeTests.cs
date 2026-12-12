using System.Collections;
using HillRacing.Collectibles;
using HillRacing.Configuration;
using HillRacing.Gameplay;
using HillRacing.Vehicles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HillRacing.Tests.PlayMode
{
    public sealed class CoreGameplayLoopPlayModeTests
    {
        [UnityTest]
        public IEnumerator CoinAndFuelCollectibles_CollectExactlyOncePerActivation()
        {
            GameObject vehicleGo = new GameObject("TestVehicle");
            VehicleController vehicle = vehicleGo.AddComponent<VehicleController>();

            GameObject coinGo = new GameObject("TestCoin");
            CoinCollectible coin = coinGo.AddComponent<CoinCollectible>();
            coin.ConfigureCoin(25);
            coin.ActivateAt(Vector3.zero, 0, 0f);

            int collectedSum = 0;
            int collectCalls = 0;
            coin.CoinCollected += (_, val, __) => { collectedSum += val; collectCalls++; };

            Assert.IsTrue(coin.TryCollect(vehicle));
            Assert.IsFalse(coin.TryCollect(vehicle)); // Duplicate prevention!
            Assert.AreEqual(25, collectedSum);
            Assert.AreEqual(1, collectCalls);

            GameObject fuelGo = new GameObject("TestFuel");
            FuelCollectible fuel = fuelGo.AddComponent<FuelCollectible>();
            fuel.ConfigureFuel(100f);
            fuel.ActivateAt(Vector3.right, 0, 0f);

            float refilled = 0f;
            fuel.FuelCollected += (_, amt, __) => refilled += amt;
            Assert.IsTrue(fuel.TryCollect(vehicle));
            Assert.IsFalse(fuel.TryCollect(vehicle));
            Assert.AreEqual(100f, refilled, 0.001f);

            yield return null;

            Object.Destroy(coinGo);
            Object.Destroy(fuelGo);
            Object.Destroy(vehicleGo);
        }

        [UnityTest]
        public IEnumerator GameplayController_StageGravityAndPauseRestoreCleanly()
        {
            float initialGravityY = Physics2D.gravity.y;
            StageConfig moon = StageConfig.CreateRuntimeInstance("moon", "Lunar Crater", 0, -2.4f);
            VehicleConfig jeep = VehicleConfig.CreateRuntimeInstance("jeep_default", "Hill Jeep");
            ContentCatalog catalog = ContentCatalog.CreateRuntimeInstance(new[] { jeep }, new[] { moon }, starterStageId: "moon");

            GameObject ctrlGo = new GameObject("TestGameplayController");
            GameplayController ctrl = ctrlGo.AddComponent<GameplayController>();
            ctrl.ConfigureForTests(catalog, null, null, null, 0.02f);

            Assert.IsTrue(ctrl.InitializeAndStartRun());
            Assert.AreEqual(-2.4f, Physics2D.gravity.y, 0.01f);
            Assert.AreEqual(GameplayRunState.Playing, ctrl.CurrentState);

            ctrl.PauseRun();
            Assert.AreEqual(GameplayRunState.Paused, ctrl.CurrentState);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);

            ctrl.ResumeRun();
            Assert.AreEqual(GameplayRunState.Playing, ctrl.CurrentState);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);

            Object.Destroy(ctrlGo);
            yield return null;

            // OnDestroy must restore original gravity cleanly!
            Assert.AreEqual(initialGravityY, Physics2D.gravity.y, 0.01f);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);

            Object.Destroy(catalog);
            Object.Destroy(jeep);
            Object.Destroy(moon);
        }

        [UnityTest]
        public IEnumerator VehicleController_EngineFuelCutoffTogglesSafelyWithoutResettingControls()
        {
            GameObject vehicleGo = new GameObject("TestFuelCutoffVehicle");
            VehicleController vehicle = vehicleGo.AddComponent<VehicleController>();
            Assert.IsTrue(vehicle.HasFuel);

            vehicle.SetEngineFuelAvailable(false);
            Assert.IsFalse(vehicle.HasFuel);
            Assert.IsTrue(vehicle.ControlsEnabled);

            vehicle.SetEngineFuelAvailable(true);
            Assert.IsTrue(vehicle.HasFuel);

            yield return null;
            Object.Destroy(vehicleGo);
        }
    }
}
