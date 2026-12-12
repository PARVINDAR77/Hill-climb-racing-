using System.Collections.Generic;
using HillRacing.Configuration;
using HillRacing.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace HillRacing.Tests.EditMode
{
    public sealed class DriverStuntCrashTests
    {
        [Test]
        public void StuntController_DetectsBackFlipAcrossAngleWrappingWithoutFalsePositives()
        {
            EconomyConfig eco = EconomyConfig.CreateRuntimeInstance();
            StuntController stunts = new StuntController(eco, minAirtime: 1.0f, flipDegrees: 330f);
            List<StuntAward> awards = new List<StuntAward>();
            stunts.StuntAwarded += a => awards.Add(a);

            stunts.Reset(0f);
            int midAirFlipCount = 0;
            stunts.MidAirFlipCompleted += (_, count) => midAirFlipCount = count;

            // Step smoothly counter-clockwise past +180 / -180 wrap -> full 360 back flip
            float[] angles = { 0f, 60f, 120f, 175f, -130f, -70f, -10f, 10f };
            for (int i = 0; i < angles.Length; i++)
            {
                stunts.Step(isAirborne: true, chassisAngleDeg: angles[i], deltaTime: 0.16f, isPlaying: true);
            }

            // Mid-air feedback fires immediately, while coin payout waits for safe landing
            Assert.AreEqual(1, midAirFlipCount);
            Assert.AreEqual(0, awards.Count);

            // Safe landing commits back flip + airtime (> 1.0s)
            stunts.Step(isAirborne: false, chassisAngleDeg: 5f, deltaTime: 0.02f, isPlaying: true);
            Assert.IsTrue(awards.Exists(a => a.Type == StuntType.BackFlip && a.BonusCoins == 1000));
            Assert.IsTrue(awards.Exists(a => a.Type == StuntType.Airtime && a.BonusCoins >= 250));

            Object.DestroyImmediate(eco);
        }

        [Test]
        public void StuntController_DetectsFrontFlipAndDiscardsOnCrash()
        {
            EconomyConfig eco = EconomyConfig.CreateRuntimeInstance();
            StuntController stunts = new StuntController(eco, minAirtime: 1.0f, flipDegrees: 330f);
            List<StuntAward> awards = new List<StuntAward>();
            stunts.StuntAwarded += a => awards.Add(a);

            stunts.Reset(0f);
            // Clockwise front flip
            float[] angles = { 0f, -75f, -150f, 135f, 60f, -10f };
            for (int i = 0; i < angles.Length; i++)
            {
                stunts.Step(true, angles[i], 0.12f, true);
            }

            stunts.Step(false, 0f, 0.02f, true);
            Assert.AreEqual(1, awards.Count);
            Assert.AreEqual(StuntType.FrontFlip, awards[0].Type);

            // Second flip cancelled by crash -> zero additional awards
            for (int i = 0; i < angles.Length; i++)
            {
                stunts.Step(true, angles[i], 0.12f, true);
            }

            stunts.CancelActiveStunts();
            stunts.Step(false, 0f, 0.02f, true);
            Assert.AreEqual(1, awards.Count);

            Object.DestroyImmediate(eco);
        }

        [Test]
        public void CrashDetector_RespectsSpawnGraceMinorImpactsOverturnAndDeduplicates()
        {
            CrashDetector detector = new CrashDetector(spawnGrace: 0.75f, overturnAngle: 125f, overturnDuration: 1.5f, minWorldY: -60f);
            List<CrashReason> reasons = new List<CrashReason>();
            detector.CrashDetected += r => reasons.Add(r);

            // During spawn grace, head impact ignored
            Assert.IsFalse(detector.ReportHeadImpact(5.0f, 2.5f));

            // Advance past grace period cleanly upright
            detector.Step(0f, 4f, 0f, true, 1.0f, true);

            // Minor bump below threshold ignored
            Assert.IsFalse(detector.ReportHeadImpact(1.2f, 2.5f));

            // Sustained overturn ends run once
            detector.Step(160f, 0.2f, 0f, false, 1.0f, true);
            Assert.IsFalse(detector.HasCrashed);
            detector.Step(160f, 0.2f, 0f, false, 0.7f, true);
            Assert.IsTrue(detector.HasCrashed);
            Assert.AreEqual(CrashReason.Overturned, detector.ActiveCrashReason);

            // Duplicate crash attempts ignored
            Assert.IsFalse(detector.ReportHeadImpact(10f, 2.5f));
            Assert.IsFalse(detector.ReportFuelExhausted());
            Assert.AreEqual(1, reasons.Count);
        }
    }
}
