namespace HillRacing.SaveSystem
{
    public static class SaveMigrationService
    {
        public static bool MigrateToCurrent(PlayerSaveData data, out bool wasMigrated)
        {
            wasMigrated = false;
            if (data == null)
            {
                return false;
            }

            if (data.schemaVersion < 1)
            {
                // Migrate legacy v0 pre-schema saves into schema v1 cleanly.
                if (string.IsNullOrWhiteSpace(data.selectedVehicleId))
                {
                    data.selectedVehicleId = "jeep_default";
                }

                if (string.IsNullOrWhiteSpace(data.selectedStageId))
                {
                    data.selectedStageId = "countryside";
                }

                data.schemaVersion = PlayerSaveData.CurrentSchemaVersion;
                wasMigrated = true;
            }

            // Future schema versions (v1 -> v2, etc.) plug in sequentially here.
            if (data.schemaVersion > PlayerSaveData.CurrentSchemaVersion)
            {
                // Forward-safe clamp without discarding player progress.
                data.schemaVersion = PlayerSaveData.CurrentSchemaVersion;
            }

            return true;
        }
    }
}
