using System;
using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.Upgrades;
using TMPro;
using UnityEngine;

namespace HillRacing.UI.Menu
{
    public sealed class UpgradeUI : MonoBehaviour
    {
        [Header("Upgrade Cards")]
        [SerializeField] private Transform cardsContainer;
        [SerializeField] private UpgradeCardUI cardPrefab;
        [SerializeField] private Sprite engineIcon;
        [SerializeField] private Sprite suspensionIcon;
        [SerializeField] private Sprite tiresIcon;
        [SerializeField] private Sprite drivetrainIcon;
        [SerializeField] private TMP_Text feedbackText;

        private readonly UpgradeCardUI[] cards = new UpgradeCardUI[4];
        private string currentVehicleId;

        public event Action UpgradePurchased;

        public void RefreshForVehicle(string vehicleId)
        {
            currentVehicleId = vehicleId;
            if (feedbackText != null)
            {
                feedbackText.text = string.Empty;
            }

            if (AppServices.Upgrades == null || cardsContainer == null || cardPrefab == null || string.IsNullOrWhiteSpace(vehicleId))
            {
                return;
            }

            EnsureCards();

            int maxLevel = AppServices.Upgrades.MaxLevel;
            for (int i = 0; i < 4; i++)
            {
                UpgradeCategory cat = (UpgradeCategory)i;
                int level = AppServices.Upgrades.GetCurrentLevel(vehicleId, cat);
                bool isMax = level >= maxLevel;
                int cost = isMax ? 0 : AppServices.Upgrades.GetNextUpgradeCost(vehicleId, cat);
                bool canAfford = !isMax && AppServices.Economy != null && AppServices.Economy.CanAfford(cost);

                cards[i].Bind(cat, GetIcon(cat), level, maxLevel, cost, isMax, canAfford, HandleUpgradeClicked);
            }
        }

        private void EnsureCards()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] == null)
                {
                    cards[i] = Instantiate(cardPrefab, cardsContainer);
                    cards[i].gameObject.SetActive(true);
                }
            }
        }

        private Sprite GetIcon(UpgradeCategory category)
        {
            return category switch
            {
                UpgradeCategory.Engine => engineIcon,
                UpgradeCategory.Suspension => suspensionIcon,
                UpgradeCategory.Tires => tiresIcon,
                UpgradeCategory.Drivetrain => drivetrainIcon,
                _ => engineIcon
            };
        }

        private void HandleUpgradeClicked(UpgradeCategory category)
        {
            if (AppServices.Upgrades == null || string.IsNullOrWhiteSpace(currentVehicleId))
            {
                return;
            }

            UpgradePurchaseResult result = AppServices.Upgrades.TryPurchaseUpgrade(currentVehicleId, category);
            if (result == UpgradePurchaseResult.Success)
            {
                AppServices.Audio?.PlaySfx(SoundEffectId.UpgradePurchase);
                cards[(int)category]?.PlayUpgradePunch();
                SetFeedback($"{category} upgraded!", new Color(0.32f, 0.94f, 0.42f, 1f));
                RefreshForVehicle(currentVehicleId);
                UpgradePurchased?.Invoke();
            }
            else if (result == UpgradePurchaseResult.InsufficientFunds)
            {
                AppServices.Audio?.PlaySfx(SoundEffectId.ErrorBuzz);
                SetFeedback("Not enough coins for this upgrade.", new Color(1.0f, 0.36f, 0.28f, 1f));
            }
            else if (result == UpgradePurchaseResult.AlreadyMaxLevel)
            {
                SetFeedback("Upgrade is already at MAX level.", new Color(0.85f, 0.88f, 0.92f, 1f));
            }
        }

        private void SetFeedback(string message, Color color)
        {
            if (feedbackText != null)
            {
                feedbackText.text = message;
                feedbackText.color = color;
            }
        }
    }
}
