using System.Collections.Generic;
using HillRacing.Collectibles;
using HillRacing.Configuration;
using HillRacing.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace HillRacing.Tests.EditMode
{
    public sealed class GameplayAndCollectiblesTests
    {
        [Test]
        public void GameplayStateMachine_EnforcesValidTransitionsAndRejectsIllegalOnes()
        {
            GameplayStateMachine fsm = new GameplayStateMachine(GameplayRunState.Initializing);
            Assert.IsFalse(fsm.IsPlayable);
            Assert.IsFalse(fsm.TryTransitionTo(GameplayRunState.GameOver));
            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.Ready));
            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.Playing));
            Assert.IsTrue(fsm.IsPlayable);

            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.Paused));
            Assert.IsFalse(fsm.IsPlayable);
            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.Playing));

            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.Crashing));
            Assert.IsFalse(fsm.TryTransitionTo(GameplayRunState.Playing));
            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.GameOver));
            Assert.IsFalse(fsm.TryTransitionTo(GameplayRunState.Playing));
            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.Restarting));
        }

        [Test]
        public void DistanceTracker_IsMonotonicOnReverseAndSupportsFloatingOrigin()
        {
            DistanceTracker tracker = new DistanceTracker();
            tracker.Initialize(0.0, 1.0f, stageBestMeters: 50);

            tracker.UpdateFromUnityX(40f);
            Assert.AreEqual(40, tracker.MaxDistanceMetersInt);
            Assert.IsFalse(tracker.IsNewBestDistance);

            // Reversing must not inflate max distance
            tracker.UpdateFromUnityX(15f);
            Assert.AreEqual(15, tracker.CurrentDistanceMetersInt);
            Assert.AreEqual(40, tracker.MaxDistanceMetersInt);

            // Simulate floating origin shift of 100 units
            tracker.ApplyWorldOriginShift(100.0);
            tracker.UpdateFromUnityX(10f); // logical 110m
            Assert.AreEqual(110, tracker.MaxDistanceMetersInt);
            Assert.IsTrue(tracker.IsNewBestDistance);
            Assert.AreEqual(110, tracker.StageBestMeters);
        }

        [Test]
        public void FuelController_DrainsBySimulationTimePausesCleanlyAndRefills()
        {
            FuelController fuel = new FuelController();
            bool lowTriggered = false;
            bool exhausted = false;
            fuel.LowFuelWarningTriggered += () => lowTriggered = true;
            fuel.FuelExhausted += () => exhausted = true;

            fuel.Initialize(capacity: 100f, baseDrain: 10f, throttleDrain: 10f, lowThreshold01: 0.25f, outOfFuelGraceSec: 1.0f);

            // Paused -> zero drain
            fuel.Step(2.0f, 1.0f, 5.0f, isPlaying: false);
            Assert.AreEqual(100f, fuel.CurrentFuel, 0.001f);

            // Playing with full throttle: 20/sec -> 4 seconds drains 80 (down to 20 -> low fuel!)
            fuel.Step(4.0f, 1.0f, 5.0f, isPlaying: true);
            Assert.AreEqual(20f, fuel.CurrentFuel, 0.01f);
            Assert.IsTrue(lowTriggered);
            Assert.IsFalse(exhausted);

            // Refill clamps to max capacity and resets low-fuel state
            fuel.Refill(95f);
            Assert.AreEqual(100f, fuel.CurrentFuel, 0.001f);
            Assert.IsFalse(fuel.IsLowFuel);

            // Drain fully and exhaust while stopped
            fuel.Step(5.5f, 1.0f, 0f, isPlaying: true);
            fuel.Step(0.5f, 0f, 0f, isPlaying: true);
            Assert.IsTrue(exhausted);
        }

        [Test]
        public void CollectibleSpawnConfig_GuaranteedFuelPositionsPreventDroughts()
        {
            CollectibleSpawnConfig cfg = CollectibleSpawnConfig.CreateRuntimeInstance(65f, 105f, 75f, 100f);
            Assert.IsTrue(cfg.Validate(out string err), err);

            List<float> fuelXs = CollectibleSpawner.ComputeGuaranteedFuelPositionsInRange(0f, 500f, cfg, 1.0f, 12345);
            Assert.GreaterOrEqual(fuelXs.Count, 4);

            for (int i = 1; i < fuelXs.Count; i++)
            {
                float gap = fuelXs[i] - fuelXs[i - 1];
                Assert.Greater(gap, 35f);
                Assert.Less(gap, 140f);
            }

            // Progressive HCR petrol pacing: early gap is tighter/friendlier than deep-run gap
            float firstGap = fuelXs[1] - fuelXs[0];
            float lastGap = fuelXs[fuelXs.Count - 1] - fuelXs[fuelXs.Count - 2];
            Assert.Greater(lastGap, firstGap, "Petrol spacing should progressively stretch from early forgiving cadence toward deeper challenge cadence.");

            Object.DestroyImmediate(cfg);
        }

        [Test]
        public void CollectibleSpawnConfig_CoinTiersSupportFiveDenominationsAndApexBoost()
        {
            CollectibleSpawnConfig cfg = CollectibleSpawnConfig.CreateRuntimeInstance();
            Assert.AreEqual(new[] { 5, 10, 15, 50, 100 }, cfg.CoinValueTiers);

            int earlyBase = cfg.GetCoinTierIndexForSpawn(30f, 0.20, isApexCoin: false);
            int earlyApex = cfg.GetCoinTierIndexForSpawn(30f, 0.20, isApexCoin: true);
            Assert.Greater(earlyApex, earlyBase, "Apex coins on hills/jumps should upgrade denomination tier.");

            int hardHigh = cfg.GetCoinTierIndexForSpawn(500f, 0.85, isApexCoin: true);
            Assert.AreEqual(100, cfg.GetCoinValueForTier(hardHigh));

            Object.DestroyImmediate(cfg);
        }

        [Test]
        public void RunStatistics_ResetsCleanlyAndPreservesMonotonicRecords()
        {
            RunStatistics stats = new RunStatistics("countryside", "jeep_default", 120);
            stats.AddCollectedCoins(50);
            stats.AddStuntBonus(1000);
            stats.RecordFuelPickup();
            stats.UpdateDistance(140, 140, true);
            Assert.AreEqual(1050, stats.LiveRunCoins);
            Assert.AreEqual(1, stats.FuelCollectedCount);
            Assert.IsTrue(stats.IsNewBestDistance);

            string firstTx = stats.RunTransactionId;
            stats.Reset("desert", "dirt_bike", 200);
            Assert.AreNotEqual(firstTx, stats.RunTransactionId);
            Assert.AreEqual(0, stats.LiveRunCoins);
            Assert.AreEqual(0, stats.MaxDistanceMeters);
            Assert.AreEqual("desert", stats.StageId);
            Assert.IsFalse(stats.RewardsCommitted);
        }

        [Test]
        public void GameplayStateMachine_SupportsFullLifecycleWithOutOfFuelRecoveryAndResults()
        {
            GameplayStateMachine fsm = new GameplayStateMachine(GameplayRunState.Initializing);
            int transitions = 0;
            fsm.StateChanged += (_, __) => transitions++;

            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.Loading));
            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.Ready));
            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.Playing));
            Assert.IsTrue(fsm.IsRunActive);

            // Duplicate transition to same state must not re-fire StateChanged
            int beforeDup = transitions;
            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.Playing));
            Assert.AreEqual(beforeDup, transitions);

            // OutOfFuel keeps run active for downhill coasting and allows fuel pickup recovery
            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.OutOfFuel));
            Assert.IsTrue(fsm.IsRunActive);
            Assert.IsFalse(fsm.IsPlayable);
            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.Playing));
            Assert.IsTrue(fsm.IsPlayable);

            // Pause while OutOfFuel and return to OutOfFuel
            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.OutOfFuel));
            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.Paused));
            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.OutOfFuel));

            // End through Crashing -> GameOver -> Results -> Restarting
            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.Crashing));
            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.GameOver));
            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.Results));
            Assert.IsFalse(fsm.TryTransitionTo(GameplayRunState.Playing));
            Assert.IsTrue(fsm.TryTransitionTo(GameplayRunState.Restarting));
        }

        [Test]
        public void FuelController_AllowsCoastingRecoveryBeforeExhaustionGraceExpires()
        {
            FuelController fuel = new FuelController();
            bool exhausted = false;
            fuel.FuelExhausted += () => exhausted = true;

            fuel.Initialize(capacity: 20f, baseDrain: 10f, throttleDrain: 0f, lowThreshold01: 0.25f, outOfFuelGraceSec: 2.0f);

            // Drain to 0 while still moving fast
            fuel.Step(2.0f, 0f, 6.0f, isPlaying: true);
            Assert.IsTrue(fuel.IsEmpty);
            Assert.IsFalse(exhausted);

            // Coast for 1.0s (< 2.0s grace) at speed -> still not exhausted
            fuel.Step(1.0f, 0f, 4.0f, isPlaying: true);
            Assert.IsFalse(exhausted);

            // Collect a fuel can while coasting -> recovers cleanly and cancels exhaustion timer!
            float added = fuel.Refill(20f);
            Assert.AreEqual(20f, added, 0.01f);
            Assert.IsFalse(fuel.IsEmpty);
            Assert.IsFalse(fuel.IsExhausted);

            // Continue driving for another 1.0s -> still plenty of fuel, zero premature exhaustion
            fuel.Step(1.0f, 0f, 4.0f, isPlaying: true);
            Assert.IsFalse(exhausted);
            Assert.AreEqual(10f, fuel.CurrentFuel, 0.01f);
        }
    }
}
