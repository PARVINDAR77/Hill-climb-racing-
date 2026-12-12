using System;
using System.Collections.Generic;
using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HillRacing.UI.Menu
{
    public sealed class VehicleSelectionUI : MonoBehaviour
    {
        [Header("Data-Driven Card Setup")]
        [SerializeField] private Transform cardsContainer;
        [SerializeField] private VehicleSelectionCardUI cardPrefab;
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private Button backButton;

        private readonly List<VehicleSelectionCardUI> spawnedCards = new List<VehicleSelectionCardUI>(12);

        public event Action BackClicked;
        public event Action SelectionChanged;

        private void Awake()
        {
            if (backButton != null)
            {
                backButton.onClick.AddListener(HandleBack);
            }
        }

        public void Refresh()
        {
            if (feedbackText != null)
            {
                feedbackText.text = string.Empty;
            }

            ContentCatalog catalog = AppServices.Catalog;
            if (catalog == null || catalog.Vehicles == null || cardsContainer == null || cardPrefab == null)
            {
                return;
            }

            EnsureCardPool(catalog.Vehicles.Length);
            VehicleConfig selected = AppServices.VehicleUnlocks?.GetSelectedVehicle();

            for (int i = 0; i < catalog.Vehicles.Length; i++)
            {
                VehicleConfig cfg = catalog.Vehicles[i];
                VehicleSelectionCardUI card = spawnedCards[i];
                if (cfg == null)
                {
                    card.gameObject.SetActive(false);
                    continue;
                }

                card.gameObject.SetActive(true);
                bool unlocked = AppServices.VehicleUnlocks != null && AppServices.VehicleUnlocks.IsUnlocked(cfg.VehicleId);
                bool isSelected = selected != null && string.Equals(selected.VehicleId, cfg.VehicleId, StringComparison.OrdinalIgnoreCase);
                bool canAfford = AppServices.Economy != null && AppServices.Economy.CanAfford(cfg.UnlockCost);

                card.Bind(cfg, unlocked, isSelected, canAfford, HandleCardAction);
            }

            for (int i = catalog.Vehicles.Length; i < spawnedCards.Count; i++)
            {
                spawnedCards[i].gameObject.SetActive(false);
            }
        }

        private void EnsureCardPool(int needed)
        {
            while (spawnedCards.Count < needed)
            {
                VehicleSelectionCardUI card = Instantiate(cardPrefab, cardsContainer);
                card.gameObject.SetActive(true);
                spawnedCards.Add(card);
            }
        }

        private void HandleCardAction(string vehicleId)
        {
            if (AppServices.VehicleUnlocks == null)
            {
                return;
            }

            if (AppServices.VehicleUnlocks.IsUnlocked(vehicleId))
            {
                if (AppServices.VehicleUnlocks.TrySelectVehicle(vehicleId))
                {
                    AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
                    SetFeedback("Vehicle equipped!", new Color(0.32f, 0.92f, 0.44f, 1f));
                    Refresh();
                    SelectionChanged?.Invoke();
                }

                return;
            }

            PurchaseResult result = AppServices.VehicleUnlocks.TryUnlockVehicle(vehicleId, autoEquip: true);
            if (result == PurchaseResult.Success)
            {
                AppServices.Audio?.PlaySfx(SoundEffectId.VehicleUnlock);
                SetFeedback("New vehicle unlocked & equipped!", new Color(1.0f, 0.88f, 0.24f, 1f));
                Refresh();
                SelectionChanged?.Invoke();
            }
            else if (result == PurchaseResult.InsufficientFunds)
            {
                AppServices.Audio?.PlaySfx(SoundEffectId.ErrorBuzz);
                SetFeedback("Not enough coins to unlock this vehicle.", new Color(1.0f, 0.36f, 0.28f, 1f));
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

        private void HandleBack()
        {
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            BackClicked?.Invoke();
        }
    }
}
