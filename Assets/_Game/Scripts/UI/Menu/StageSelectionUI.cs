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
    public sealed class StageSelectionUI : MonoBehaviour
    {
        [Header("Data-Driven Card Setup")]
        [SerializeField] private Transform cardsContainer;
        [SerializeField] private StageSelectionCardUI cardPrefab;
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private Button backButton;

        private readonly List<StageSelectionCardUI> spawnedCards = new List<StageSelectionCardUI>(8);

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
            if (catalog == null || catalog.Stages == null || cardsContainer == null || cardPrefab == null)
            {
                return;
            }

            EnsureCardPool(catalog.Stages.Length);
            StageConfig selected = AppServices.StageUnlocks?.GetSelectedStage();

            for (int i = 0; i < catalog.Stages.Length; i++)
            {
                StageConfig cfg = catalog.Stages[i];
                StageSelectionCardUI card = spawnedCards[i];
                if (cfg == null)
                {
                    card.gameObject.SetActive(false);
                    continue;
                }

                card.gameObject.SetActive(true);
                bool unlocked = AppServices.StageUnlocks != null && AppServices.StageUnlocks.IsUnlocked(cfg.StageId);
                bool isSelected = selected != null && string.Equals(selected.StageId, cfg.StageId, StringComparison.OrdinalIgnoreCase);
                int bestMeters = AppServices.Save != null ? AppServices.Save.GetStageBestDistance(cfg.StageId) : 0;

                card.Bind(cfg, bestMeters, unlocked, isSelected, HandleCardAction);
            }

            for (int i = catalog.Stages.Length; i < spawnedCards.Count; i++)
            {
                spawnedCards[i].gameObject.SetActive(false);
            }
        }

        private void EnsureCardPool(int needed)
        {
            while (spawnedCards.Count < needed)
            {
                StageSelectionCardUI card = Instantiate(cardPrefab, cardsContainer);
                card.gameObject.SetActive(true);
                spawnedCards.Add(card);
            }
        }

        private void HandleCardAction(string stageId)
        {
            if (AppServices.StageUnlocks == null)
            {
                return;
            }

            if (AppServices.StageUnlocks.IsUnlocked(stageId))
            {
                if (AppServices.StageUnlocks.TrySelectStage(stageId))
                {
                    AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
                    SetFeedback("Stage selected!", new Color(0.32f, 0.92f, 0.44f, 1f));
                    Refresh();
                    SelectionChanged?.Invoke();
                }

                return;
            }

            PurchaseResult result = AppServices.StageUnlocks.TryUnlockStage(stageId, autoEquip: true);
            if (result == PurchaseResult.Success)
            {
                AppServices.Audio?.PlaySfx(SoundEffectId.StageUnlock);
                SetFeedback("New stage unlocked!", new Color(1.0f, 0.88f, 0.24f, 1f));
                Refresh();
                SelectionChanged?.Invoke();
            }
            else if (result == PurchaseResult.InsufficientFunds)
            {
                AppServices.Audio?.PlaySfx(SoundEffectId.ErrorBuzz);
                SetFeedback("Not enough coins to unlock this stage.", new Color(1.0f, 0.36f, 0.28f, 1f));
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
