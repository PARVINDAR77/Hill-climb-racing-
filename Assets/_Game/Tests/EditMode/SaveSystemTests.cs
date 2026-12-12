using System;
using System.IO;
using HillRacing.Configuration;
using HillRacing.SaveSystem;
using NUnit.Framework;

namespace HillRacing.Tests.EditMode
{
    public sealed class SaveSystemTests
    {
        private string tempDir;

        [SetUp]
        public void SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "HillRacingSaveTests_" + Guid.NewGuid().ToString("N"));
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
        public void SaveManager_PersistsAndReloadsCoinsUpgradesStageRecordsAndSettings()
        {
            SaveManager writer = new SaveManager(null, tempDir);
            writer.Data.coinBalance = 4321;
            writer.Data.unlockedVehicleIds.Add("dirt_bike");
            writer.SetSelectedVehicle("dirt_bike", saveImmediately: false);
            writer.SetUpgradeLevel("dirt_bike", UpgradeCategory.Engine, 4, saveImmediately: false);
            writer.RecordStageDistance("moon", 789, saveImmediately: false);
            writer.Data.settings.musicVolume = 0.4f;
            writer.Data.settings.targetFps = 30;
            Assert.IsTrue(writer.SaveNow());

            SaveManager reader = new SaveManager(null, tempDir);
            Assert.AreEqual(4321L, reader.Data.coinBalance);
            Assert.AreEqual("dirt_bike", reader.Data.selectedVehicleId);
            Assert.AreEqual(4, reader.GetUpgradeLevel("dirt_bike", UpgradeCategory.Engine));
            Assert.AreEqual(789, reader.GetStageBestDistance("moon"));
            Assert.AreEqual(0.4f, reader.Data.settings.musicVolume, 0.001f);
            Assert.AreEqual(30, reader.Data.settings.targetFps);
        }

        [Test]
        public void SaveManager_RecoversFromBackupWhenPrimaryCorruptedAndFallsBackIfBothCorrupt()
        {
            SaveManager writer = new SaveManager(null, tempDir);
            writer.Data.coinBalance = 2500;
            writer.SaveNow();
            writer.Data.coinBalance = 3000;
            writer.SaveNow(); // Creates valid .bak containing 2500

            // Corrupt primary file
            File.WriteAllText(writer.PrimaryFilePath, "{{CORRUPT_JSON!!!");
            SaveManager recovered = new SaveManager(null, tempDir);
            Assert.IsTrue(recovered.LastLoadRecoveredFromBackup);
            Assert.AreEqual(2500L, recovered.Data.coinBalance);

            // Corrupt both primary and backup
            File.WriteAllText(recovered.PrimaryFilePath, "BROKEN");
            File.WriteAllText(recovered.BackupFilePath, "ALSO_BROKEN");
            SaveManager fallback = new SaveManager(null, tempDir);
            Assert.IsTrue(fallback.LastLoadFellBackToDefaults);
            Assert.AreEqual(0L, fallback.Data.coinBalance);
            Assert.IsTrue(fallback.IsVehicleUnlocked("jeep_default"));
            Assert.IsTrue(fallback.IsStageUnlocked("countryside"));
        }

        [Test]
        public void SaveMigrationService_MigratesLegacyV0SchemaCleanly()
        {
            PlayerSaveData v0 = new PlayerSaveData
            {
                schemaVersion = 0,
                coinBalance = 900,
                selectedVehicleId = "",
                selectedStageId = ""
            };

            Assert.IsTrue(SaveMigrationService.MigrateToCurrent(v0, out bool migrated));
            Assert.IsTrue(migrated);
            Assert.AreEqual(PlayerSaveData.CurrentSchemaVersion, v0.schemaVersion);
            Assert.AreEqual("jeep_default", v0.selectedVehicleId);
            Assert.AreEqual("countryside", v0.selectedStageId);
        }
    }
}
