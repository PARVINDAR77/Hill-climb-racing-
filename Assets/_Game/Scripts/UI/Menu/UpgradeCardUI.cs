using System;
using HillRacing.Configuration;
using HillRacing.UI.Animation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HillRacing.UI.Menu
{
    public sealed class UpgradeCardUI : MonoBehaviour
    {
        [SerializeField] private Image categoryIcon;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private Image progressFillImage;
        [SerializeField] private TMP_Text priceButtonText;
        [SerializeField] private Button upgradeButton;
        [SerializeField] private UIAnimatorUtility animatorUtility;

        private UpgradeCategory category;
        private Action<UpgradeCategory> onUpgradeClicked;

        public UpgradeCategory Category => category;

        private void Awake()
        {
            if (upgradeButton != null)
            {
                upgradeButton.onClick.AddListener(HandleClicked);
            }
        }

        public void Bind(
            UpgradeCategory cat,
            Sprite icon,
            int currentLevel,
            int maxLevel,
            int nextCost,
            bool isMaxLevel,
            bool canAfford,
            Action<UpgradeCategory> clickedCallback)
        {
            category = cat;
            onUpgradeClicked = clickedCallback;

            if (categoryIcon != null && icon != null)
            {
                categoryIcon.sprite = icon;
            }

            if (titleText != null)
            {
                titleText.text = FormatCategoryName(cat);
            }

            if (levelText != null)
            {
                levelText.text = $"LVL {currentLevel} / {maxLevel}";
            }

            if (progressFillImage != null)
            {
                progressFillImage.fillAmount = maxLevel > 0 ? Mathf.Clamp01((float)currentLevel / maxLevel) : 0f;
            }

            if (priceButtonText != null)
            {
                priceButtonText.text = isMaxLevel ? "MAXED" : $"{nextCost:N0}";
            }

            if (upgradeButton != null)
            {
                upgradeButton.interactable = !isMaxLevel;
                ColorBlock cb = upgradeButton.colors;
                cb.normalColor = isMaxLevel
                    ? new Color(0.42f, 0.46f, 0.50f, 1f)
                    : (canAfford ? new Color(0.24f, 0.78f, 0.34f, 1f) : new Color(0.75f, 0.45f, 0.22f, 1f));
                upgradeButton.colors = cb;
            }
        }

        public void PlayUpgradePunch()
        {
            animatorUtility?.PlayPunch(1.12f, 0.22f);
        }

        private void HandleClicked()
        {
            onUpgradeClicked?.Invoke(category);
        }

        private static string FormatCategoryName(UpgradeCategory cat)
        {
            return cat switch
            {
                UpgradeCategory.Engine => "ENGINE",
                UpgradeCategory.Suspension => "SUSPENSION",
                UpgradeCategory.Tires => "TIRES",
                UpgradeCategory.Drivetrain => "DRIVETRAIN & FUEL",
                _ => cat.ToString().ToUpperInvariant()
            };
        }
    }
}
