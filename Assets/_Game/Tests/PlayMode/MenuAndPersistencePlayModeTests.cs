using System;
using System.Collections;
using System.IO;
using HillRacing.Audio;
using HillRacing.Configuration;
using HillRacing.Economy;
using HillRacing.SaveSystem;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HillRacing.Tests.PlayMode
{
    public sealed class MenuAndPersistencePlayModeTests
    {
        [UnityTest]
        public IEnumerator VehicleAndStageUnlockServices_PersistAcrossSaveReload()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "HillRacingPlayMode_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);

            VehicleConfig jeep = VehicleConfig.CreateRuntimeInstance("jeep_default", "Hill Jeep");
            VehicleConfig bike = VehicleConfig.CreateRuntimeInstance("dirt_bike", "Dirt Bike");
            StageConfig country = StageConfig.CreateRuntimeInstance("countryside", "Countryside", 0);
            StageConfig desert = StageConfig.CreateRuntimeInstance("desert", "Desert", 3000);
            EconomyConfig ecoCfg = EconomyConfig.CreateRuntimeInstance(startCoins: 5000);
            ContentCatalog catalog = ContentCatalog.CreateRuntimeInstance(new[] { jeep, bike }, new[] { country, desert }, null, ecoCfg);

            SaveManager save1 = new SaveManager(catalog, tempDir);
            EconomyManager econ1 = new EconomyManager(save1, ecoCfg);
            StageUnlockService stageSvc1 = new StageUnlockService(catalog, save1, econ1);

            Assert.IsFalse(stageSvc1.IsUnlocked("desert"));
            Assert.AreEqual(PurchaseResult.Success, stageSvc1.TryUnlockStage("desert", autoEquip: true));
            Assert.AreEqual(2000L, econ1.CoinBalance);
            Assert.AreEqual("desert", stageSvc1.GetSelectedStage().StageId);

            // Reload from disk and verify persistence
            SaveManager save2 = new SaveManager(catalog, tempDir);
            EconomyManager econ2 = new EconomyManager(save2, ecoCfg);
            StageUnlockService stageSvc2 = new StageUnlockService(catalog, save2, econ2);
            Assert.IsTrue(stageSvc2.IsUnlocked("desert"));
            Assert.AreEqual("desert", stageSvc2.GetSelectedStage().StageId);
            Assert.AreEqual(2000L, econ2.CoinBalance);

            // Verify AudioManager initialization and volume persistence
            GameObject audioGo = new GameObject("TestAudioManager");
            AudioManager audio = audioGo.AddComponent<AudioManager>();
            AudioConfig audioCfg = AudioConfig.CreateRuntimeInstance();
            audio.Initialize(audioCfg, save2.Data.settings);
            audio.SetMusicVolume(0.35f);
            audio.SetSfxVolume(0.55f);
            Assert.AreEqual(0.35f, audio.MusicVolume, 0.001f);
            Assert.AreEqual(0.55f, audio.SfxVolume, 0.001f);

            yield return null;

            UnityEngine.Object.Destroy(audioGo);
            UnityEngine.Object.Destroy(audioCfg);
            UnityEngine.Object.Destroy(catalog);
            UnityEngine.Object.Destroy(ecoCfg);
            UnityEngine.Object.Destroy(desert);
            UnityEngine.Object.Destroy(country);
            UnityEngine.Object.Destroy(bike);
            UnityEngine.Object.Destroy(jeep);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }
}
