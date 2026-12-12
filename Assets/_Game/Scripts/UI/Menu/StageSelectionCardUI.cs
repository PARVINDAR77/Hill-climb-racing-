using System;
using HillRacing.Configuration;
using HillRacing.UI.Animation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HillRacing.UI.Menu
{
    public sealed class StageSelectionCardUI : MonoBehaviour
    {
        [SerializeField] private Image previewImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text bestDistanceText;
        [SerializeField] private TMP_Text actionButtonText;
        [SerializeField] private Button actionButton;
        [SerializeField] private GameObject lockedBadge;
        [SerializeField] private GameObject selectedHighlight;
        [SerializeField] private UIAnimatorUtility animatorUtility;

        private string stageId;
        private Action<string> onActionClicked;

        public string StageId => stageId;

        private void Awake()
        {
            if (actionButton != null)
            {
                actionButton.onClick.AddListener(HandleClicked);
            }
        }

        public void Bind(
            StageConfig config,
            int bestDistanceMeters,
            bool isUnlocked,
            bool isSelected,
            Action<string> clickedCallback)
        {
            if (config == null)
            {
                return;
            }

            stageId = config.StageId;
            onActionClicked = clickedCallback;

            if (previewImage != null)
            {
                previewImage.sprite = config.PreviewSprite;
                previewImage.color = isUnlocked ? Color.white : new Color(0.55f, 0.55f, 0.60f, 1f);
            }

            if (nameText != null)
            {
                nameText.text = $"{config.DisplayName}  [{config.DifficultyLabel}]";
            }

            if (descriptionText != null)
            {
                descriptionText.text = config.Description;
            }

            if (bestDistanceText != null)
            {
                bestDistanceText.text = $"BEST: {Mathf.Max(0, bestDistanceMeters)} m";
            }

            if (lockedBadge != null)
            {
                lockedBadge.SetActive(!isUnlocked);
            }

            if (selectedHighlight != null)
            {
                selectedHighlight.SetActive(isSelected);
            }

            if (actionButtonText != null)
            {
                if (isSelected)
                {
                    actionButtonText.text = "SELECTED";
                }
                else if (isUnlocked)
                {
                    actionButtonText.text = "SELECT";
                }
                else
                {
                    actionButtonText.text = $"UNLOCK {config.UnlockCost:N0}";
                }
            }

            if (actionButton != null)
            {
                actionButton.interactable = !isSelected;
            }
        }

        public void PlayFeedbackPunch()
        {
            animatorUtility?.PlayPunch(1.08f, 0.18f);
        }

        private void HandleClicked()
        {
            onActionClicked?.Invoke(stageId);
        }
    }
}
