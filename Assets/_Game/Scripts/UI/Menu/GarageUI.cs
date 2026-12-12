using System;
using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.Upgrades;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HillRacing.UI.Menu
{
    public sealed class GarageUI : MonoBehaviour
    {
        [Header("Vehicle Showcase")]
        [SerializeField] private Image vehiclePreviewImage;
        [SerializeField] private TMP_Text vehicleNameText;
        [SerializeField] private TMP_Text vehicleStatsText;

        [Header("Upgrades & Navigation")]
        [SerializeField] private UpgradeUI upgradeUI;
        [SerializeField] private Button backButton;
        [SerializeField] private Button raceNowButton;

        public event Action BackClicked;
        public event Action RaceNowClicked;
        public event Action GarageStateChanged;

        private void Awake()
        {
            if (backButton != null)
            {
                backButton.onClick.AddListener(HandleBack);
            }

            if (raceNowButton != null)
            {
                raceNowButton.onClick.AddListener(HandleRaceNow);
            }

            if (upgradeUI != null)
            {
                upgradeUI.UpgradePurchased += HandleUpgradePurchased;
            }
        }

        public void Refresh()
        {
            VehicleConfig vehicle = AppServices.VehicleUnlocks?.GetSelectedVehicle();
            if (vehicle == null)
            {
                return;
            }

            VehicleRuntimeStats stats = AppServices.Upgrades != null
                ? AppServices.Upgrades.ComputeRuntimeStats(vehicle)
                : VehicleRuntimeStats.FromBaseConfig(vehicle);

            if (vehiclePreviewImage != null)
            {
                vehiclePreviewImage.sprite = vehicle.PreviewSprite;
            }

            if (vehicleNameText != null)
            {
                vehicleNameText.text = vehicle.DisplayName.ToUpperInvariant();
            }

            if (vehicleStatsText != null)
            {
                int topKmh = Mathf.RoundToInt(stats.MaxForwardSpeed * 3.6f);
                vehicleStatsText.text =
                    $"TOP SPEED: {topKmh} KM/H   |   POWER: {stats.MaxMotorTorque:0}\n" +
                    $"DRIVE: {stats.EffectiveDrivetrainMode}   |   FUEL TANK: {stats.FuelCapacity:0}";
            }

            upgradeUI?.RefreshForVehicle(vehicle.VehicleId);
        }

        private void HandleUpgradePurchased()
        {
            Refresh();
            GarageStateChanged?.Invoke();
        }

        private void HandleBack()
        {
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            BackClicked?.Invoke();
        }

        private void HandleRaceNow()
        {
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            RaceNowClicked?.Invoke();
        }
    }
}
