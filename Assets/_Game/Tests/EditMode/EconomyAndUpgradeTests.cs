using System;
using System.IO;
using HillRacing.Configuration;
using HillRacing.Economy;
using HillRacing.Gameplay;
using HillRacing.SaveSystem;
using HillRacing.Upgrades;
using NUnit.Framework;
using UnityEngine;

namespace HillRacing.Tests.EditMode
{
    public sealed class EconomyAndUpgradeTests
    {
        private string tempDir;

        [SetUp]
        public void SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "HillRacingTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void EconomyManager_PreventsNegativeBalanceOverflowAndDuplicateRunCommits()
        {
            SaveManager save = new SaveManager(null, tempDir);
            EconomyConfig cfg = EconomyConfig.CreateRuntimeInstance(startCoins: 0, maxBalance: 10000);
            EconomyManager econ = new EconomyManager(save, cfg);

            Assert.IsFalse(econ.TrySpendCoins(100));
            Assert.AreEqual(0L, econ.CoinBalance);

            // Single commit idempotency
            Assert.IsTrue(econ.TryCommitRunReward("run-tx-1", 1500));
            Assert.IsFalse(econ.TryCommitRunReward("run-tx-1", 1500));
            Assert.AreEqual(1500L, econ.CoinBalance);

            // Max balance clamp (overflow protection)
            Assert.IsTrue(econ.TryAddCoins(999999));
            Assert.AreEqual(10000L, econ.CoinBalance);

            UnityEngine.Object.DestroyImmediate(cfg);
        }

        [Test]
        public void UpgradeManager_ValidatesFundsMaxLevelAndNeverMutatesBaseVehicleConfig()
        {
            VehicleConfig jeep = VehicleConfig.CreateRuntimeInstance("jeep_default", "Hill Jeep");
            StageConfig stage = StageConfig.CreateRuntimeInstance("countryside", "Countryside");
            UpgradeConfig upgCfg = UpgradeConfig.CreateRuntimeInstance(maxLvl: 5, baseCost: 500, growth: 1.4f);
            EconomyConfig ecoCfg = EconomyConfig.CreateRuntimeInstance(startCoins: 50000);
            ContentCatalog catalog = ContentCatalog.CreateRuntimeInstance(new[] { jeep }, new[] { stage }, upgCfg, ecoCfg);

            SaveManager save = new SaveManager(catalog, tempDir);
            EconomyManager econ = new EconomyManager(save, ecoCfg);
            UpgradeManager upgrades = new UpgradeManager(catalog, upgCfg, save, econ);

            float originalTorque = jeep.MaxMotorTorque;
            float originalSpeed = jeep.MaxForwardSpeed;

            for (int lvl = 0; lvl < 5; lvl++)
            {
                Assert.AreEqual(UpgradePurchaseResult.Success, upgrades.TryPurchaseUpgrade("jeep_default", UpgradeCategory.Engine));
                Assert.AreEqual(UpgradePurchaseResult.Success, upgrades.TryPurchaseUpgrade("jeep_default", UpgradeCategory.Drivetrain));
            }

            Assert.AreEqual(UpgradePurchaseResult.AlreadyMaxLevel, upgrades.TryPurchaseUpgrade("jeep_default", UpgradeCategory.Engine));

            VehicleRuntimeStats computed = upgrades.ComputeRuntimeStats(jeep);
            Assert.Greater(computed.MaxMotorTorque, originalTorque);
            Assert.Greater(computed.MaxForwardSpeed, originalSpeed);
            Assert.AreEqual(VehicleDrivetrainMode.AllWheelDrive, computed.EffectiveDrivetrainMode);

            // Base ScriptableObject MUST remain untouched!
            Assert.AreEqual(originalTorque, jeep.MaxMotorTorque, 0.001f);
            Assert.AreEqual(originalSpeed, jeep.MaxForwardSpeed, 0.001f);

            // Verify MotorSpeed never bottlenecks upgraded MaxForwardSpeed!
            float avgRadius = (jeep.FrontWheelRadius + jeep.RearWheelRadius) * 0.5f;
            float requiredDegPerSec = (computed.MaxForwardSpeed / avgRadius) * Mathf.Rad2Deg;
            Assert.GreaterOrEqual(computed.MaxMotorSpeed, requiredDegPerSec, "Upgraded MaxMotorSpeed must never choke MaxForwardSpeed.");

            UnityEngine.Object.DestroyImmediate(catalog);
            UnityEngine.Object.DestroyImmediate(ecoCfg);
            UnityEngine.Object.DestroyImmediate(upgCfg);
            UnityEngine.Object.DestroyImmediate(stage);
            UnityEngine.Object.DestroyImmediate(jeep);
        }

        [Test]
        public void GameOverController_CommitsRewardsOnceAndUpdatesStageBest()
        {
            SaveManager save = new SaveManager(null, tempDir);
            EconomyConfig ecoCfg = EconomyConfig.CreateRuntimeInstance();
            EconomyManager econ = new EconomyManager(save, ecoCfg);
            GameOverController goCtrl = new GameOverController(ecoCfg, econ, save);

            RunStatistics stats = new RunStatistics("desert", "jeep_default", 100);
            stats.AddCollectedCoins(250);
            stats.AddStuntBonus(1000);
            stats.UpdateDistance(220, 220, true);

            RunRewardBreakdown first = goCtrl.FinalizeRun(stats, CrashReason.DriverHeadImpact);
            long balanceAfterFirst = econ.CoinBalance;
            Assert.Greater(first.TotalCoins, 1250L);
            Assert.AreEqual(first.TotalCoins, balanceAfterFirst);
            Assert.AreEqual(220, save.GetStageBestDistance("desert"));

            // Calling FinalizeRun again must NOT double-credit!
            goCtrl.FinalizeRun(stats, CrashReason.DriverHeadImpact);
            Assert.AreEqual(balanceAfterFirst, econ.CoinBalance);

            UnityEngine.Object.DestroyImmediate(ecoCfg);
        }
    }
}
