using System;
using HillRacing.Configuration;
using HillRacing.UI.Animation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HillRacing.UI.Menu
{
    public sealed class VehicleSelectionCardUI : MonoBehaviour
    {
        [SerializeField] private Image previewImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text statsSummaryText;
        [SerializeField] private TMP_Text actionButtonText;
        [SerializeField] private Button actionButton;
        [SerializeField] private GameObject lockedBadge;
        [SerializeField] private GameObject selectedHighlight;
        [SerializeField] private UIAnimatorUtility animatorUtility;

        private string vehicleId;
        private Action<string> onActionClicked;

        public string VehicleId => vehicleId;

        private void Awake()
        {
            if (actionButton != null)
            {
                actionButton.onClick.AddListener(HandleClicked);
            }
        }

        public void Bind(
            VehicleConfig config,
            bool isUnlocked,
            bool isSelected,
            bool canAfford,
            Action<string> clickedCallback)
        {
            if (config == null)
            {
                return;
            }

            vehicleId = config.VehicleId;
            onActionClicked = clickedCallback;

            if (previewImage != null)
            {
                previewImage.sprite = config.PreviewSprite;
                previewImage.color = isUnlocked ? Color.white : new Color(0.55f, 0.55f, 0.60f, 1f);
            }

            if (nameText != null)
            {
                nameText.text = config.DisplayName;
            }

            if (statsSummaryText != null)
            {
                int kmh = Mathf.RoundToInt(config.MaxForwardSpeed * 3.6f);
                statsSummaryText.text =
                    $"SPD {kmh} KM/H  |  PWR {config.MaxMotorTorque:0}  |  FUEL {config.FuelCapacity:0}";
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
                    actionButtonText.text = "EQUIPPED";
                }
                else if (isUnlocked)
                {
                    actionButtonText.text = "SELECT";
                }
                else
                {
                    actionButtonText.text = $"BUY {config.UnlockCost:N0}";
                }
            }

            if (actionButton != null)
            {
                actionButton.interactable = !isSelected && (isUnlocked || canAfford || config.UnlockCost >= 0);
            }
        }

        public void PlayFeedbackPunch()
        {
            animatorUtility?.PlayPunch(1.08f, 0.18f);
        }

        private void HandleClicked()
        {
            onActionClicked?.Invoke(vehicleId);
        }
    }
}
