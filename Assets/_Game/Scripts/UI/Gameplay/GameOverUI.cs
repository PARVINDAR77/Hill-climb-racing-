using System;
using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.Gameplay;
using HillRacing.UI.Animation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HillRacing.UI.Gameplay
{
    public sealed class GameOverUI : MonoBehaviour
    {
        [Header("Panel & Animation")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private UIAnimatorUtility panelAnimator;

        [Header("Result Readouts")]
        [SerializeField] private TMP_Text titleReasonText;
        [SerializeField] private TMP_Text distanceValueText;
        [SerializeField] private TMP_Text bestDistanceValueText;
        [SerializeField] private TMP_Text collectedCoinsText;
        [SerializeField] private TMP_Text stuntBonusText;
        [SerializeField] private TMP_Text totalRewardText;
        [SerializeField] private GameObject newRecordBanner;

        [Header("Action Buttons")]
        [SerializeField] private Button retryButton;
        [SerializeField] private Button garageButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Optional Crash Snapshot Bindings (Auto-Built if Unassigned)")]
        [SerializeField] private RectTransform snapshotFrameRect;
        [SerializeField] private RawImage snapshotRawImage;
        [SerializeField] private TMP_Text snapshotCaptionPrimary;
        [SerializeField] private TMP_Text snapshotCaptionSecondary;

        private RectTransform resultsCardRect;
        private CanvasGroup shutterFlashGroup;
        private float shutterFlashTimer;
        private float snapshotPopTimer;
        private bool layoutInitialized;
        private bool actionConsumed;

        private const float ShutterFlashDuration = 0.30f;
        private const float SnapshotPopDuration = 0.34f;

        public bool IsVisible => panelRoot != null && panelRoot.activeSelf;

        public event Action RetryClicked;
        public event Action GarageClicked;
        public event Action MainMenuClicked;

        private void Awake()
        {
            if (retryButton != null)
            {
                retryButton.onClick.AddListener(HandleRetry);
            }

            if (garageButton != null)
            {
                garageButton.onClick.AddListener(HandleGarage);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.AddListener(HandleMainMenu);
            }

            EnsureEnhancedSideBySideLayout();
            Hide();
        }

        public void Show(
            RunStatistics stats,
            Texture2D crashSnapshot = null,
            string stageDisplayName = null,
            string vehicleDisplayName = null)
        {
            actionConsumed = false;
            EnsureEnhancedSideBySideLayout();

            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            if (stats != null)
            {
                if (titleReasonText != null)
                {
                    titleReasonText.text = FormatCrashReason(stats.CrashReason);
                    titleReasonText.color = stats.CrashReason == CrashReason.OutOfFuel
                        ? new Color(1.0f, 0.72f, 0.22f, 1f)
                        : new Color(1.0f, 0.38f, 0.30f, 1f);
                }

                if (distanceValueText != null)
                {
                    distanceValueText.text = $"{stats.MaxDistanceMeters:N0} m";
                }

                if (bestDistanceValueText != null)
                {
                    bestDistanceValueText.text = $"{stats.EffectiveStageBestMeters:N0} m";
                }

                if (collectedCoinsText != null)
                {
                    collectedCoinsText.text = $"+{stats.FinalRewardBreakdown.CollectedCoins:N0}";
                }

                if (stuntBonusText != null)
                {
                    long bonus = stats.FinalRewardBreakdown.StuntCoins +
                                 stats.FinalRewardBreakdown.DistanceBonusCoins +
                                 stats.FinalRewardBreakdown.NewRecordBonusCoins;
                    stuntBonusText.text = $"+{bonus:N0}";
                }

                if (totalRewardText != null)
                {
                    totalRewardText.text = $"+{stats.FinalRewardBreakdown.TotalCoins:N0}";
                }

                if (newRecordBanner != null)
                {
                    newRecordBanner.SetActive(stats.IsNewBestDistance);
                }

                UpdateSnapshotDisplay(stats, crashSnapshot, stageDisplayName, vehicleDisplayName);
            }
            else
            {
                UpdateSnapshotDisplay(null, crashSnapshot, stageDisplayName, vehicleDisplayName);
            }

            // Trigger crisp white Polaroid shutter flash & photo settle bounce.
            if (shutterFlashGroup != null)
            {
                shutterFlashGroup.gameObject.SetActive(true);
                shutterFlashGroup.alpha = crashSnapshot != null ? 0.92f : 0.45f;
                shutterFlashTimer = ShutterFlashDuration;
            }

            if (snapshotFrameRect != null)
            {
                snapshotPopTimer = SnapshotPopDuration;
                snapshotFrameRect.localScale = new Vector3(1.08f, 1.08f, 1f);
            }

            panelAnimator?.PlayFadeIn(0.22f);
        }

        public void Hide()
        {
            actionConsumed = false;
            shutterFlashTimer = 0f;
            snapshotPopTimer = 0f;

            if (shutterFlashGroup != null)
            {
                shutterFlashGroup.alpha = 0f;
                shutterFlashGroup.gameObject.SetActive(false);
            }

            if (snapshotRawImage != null)
            {
                snapshotRawImage.texture = null;
            }

            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (shutterFlashTimer > 0f && shutterFlashGroup != null)
            {
                shutterFlashTimer = Mathf.Max(0f, shutterFlashTimer - dt);
                float t = shutterFlashTimer / ShutterFlashDuration;
                shutterFlashGroup.alpha = t * t * 0.92f;
                if (shutterFlashTimer <= 0f)
                {
                    shutterFlashGroup.gameObject.SetActive(false);
                }
            }

            if (snapshotPopTimer > 0f && snapshotFrameRect != null)
            {
                snapshotPopTimer = Mathf.Max(0f, snapshotPopTimer - dt);
                float progress = 1f - (snapshotPopTimer / SnapshotPopDuration);
                float easeOut = 1f - ((1f - progress) * (1f - progress) * (1f - progress));
                float scale = Mathf.Lerp(1.08f, 1.0f, easeOut);
                snapshotFrameRect.localScale = new Vector3(scale, scale, 1f);
            }
        }

        public static string FormatCrashReason(CrashReason reason)
        {
            return reason switch
            {
                CrashReason.DriverHeadImpact => "DRIVER DOWN!",
                CrashReason.Overturned => "VEHICLE OVERTURNED!",
                CrashReason.OutOfFuel => "OUT OF FUEL!",
                CrashReason.OutOfBounds => "OFF THE TRACK!",
                CrashReason.VehicleImpact => "CRASHED!",
                _ => "RUN COMPLETE"
            };
        }

        private void UpdateSnapshotDisplay(
            RunStatistics stats,
            Texture2D crashSnapshot,
            string stageDisplayName,
            string vehicleDisplayName)
        {
            if (snapshotRawImage != null)
            {
                snapshotRawImage.texture = crashSnapshot;
                snapshotRawImage.color = crashSnapshot != null
                    ? Color.white
                    : new Color(0.14f, 0.20f, 0.30f, 1f);
            }

            string stageLabel = !string.IsNullOrWhiteSpace(stageDisplayName)
                ? stageDisplayName.ToUpperInvariant()
                : (stats != null && !string.IsNullOrWhiteSpace(stats.StageId) ? stats.StageId.ToUpperInvariant() : "COUNTRYSIDE");

            string vehicleLabel = !string.IsNullOrWhiteSpace(vehicleDisplayName)
                ? vehicleDisplayName.ToUpperInvariant()
                : "HILL JEEP";

            int meters = stats != null ? stats.MaxDistanceMeters : 0;

            if (snapshotCaptionPrimary != null)
            {
                snapshotCaptionPrimary.text = $"{stageLabel}  •  {meters:N0} m";
            }

            if (snapshotCaptionSecondary != null)
            {
                string tag = stats != null && stats.IsNewBestDistance
                    ? "NEW RECORD!"
                    : (stats != null ? FormatCrashReason(stats.CrashReason) : "CRASH SNAPSHOT");
                snapshotCaptionSecondary.text = $"{vehicleLabel}  •  {tag}";
            }
        }

        /// <summary>
        /// Ensures the classic Hill Climb Racing side-by-side Game Over layout:
        /// Left side = tilted Polaroid live crash snapshot photo;
        /// Right side = cleanly labeled, non-clipping Results Card;
        /// Full-screen scrim + white camera shutter flash overlay.
        /// Built once and reused cleanly across all retries (zero per-run garbage).
        /// </summary>
        private void EnsureEnhancedSideBySideLayout()
        {
            if (layoutInitialized || panelRoot == null)
            {
                return;
            }

            layoutInitialized = true;

            RectTransform overlayRect = panelRoot.GetComponent<RectTransform>();
            if (overlayRect == null)
            {
                return;
            }

            // 1. Sleek edge-to-edge dark translucent backdrop scrim (extends safely past phone notches).
            Image overlayScrim = panelRoot.GetComponent<Image>();
            if (overlayScrim == null)
            {
                overlayScrim = panelRoot.AddComponent<Image>();
            }

            overlayScrim.color = new Color(0.03f, 0.06f, 0.12f, 0.78f);
            overlayScrim.raycastTarget = true;
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = new Vector2(-360f, -180f);
            overlayRect.offsetMax = new Vector2(360f, 180f);

            // Locate the right-side Results Card transform (parent of CrashReasonText).
            resultsCardRect = titleReasonText != null
                ? titleReasonText.transform.parent as RectTransform
                : (overlayRect.childCount > 0 ? overlayRect.GetChild(0) as RectTransform : null);

            TMP_FontAsset sharedFont = titleReasonText != null ? titleReasonText.font : null;

            // 2. Build Left-Side Polaroid Crash Snapshot Card if not already serialized.
            if (snapshotFrameRect == null)
            {
                BuildPolaroidSnapshotCard(overlayRect, sharedFont);
            }

            // 3. Configure Right-Side Results Card with crisp labeled stat rows & generous pill widths.
            if (resultsCardRect != null)
            {
                ConfigureRightResultsCard(resultsCardRect, sharedFont);
            }

            // 4. Build edge-to-edge White Camera Shutter Flash overlay on GameOverPanel above panelRoot.
            RectTransform flashParent = transform as RectTransform;
            BuildShutterFlashOverlay(flashParent != null ? flashParent : overlayRect);
        }

        private void BuildPolaroidSnapshotCard(RectTransform parent, TMP_FontAsset font)
        {
            GameObject rootGo = new GameObject("CrashSnapshotCard", typeof(RectTransform));
            rootGo.transform.SetParent(parent, false);
            snapshotFrameRect = rootGo.GetComponent<RectTransform>();
            snapshotFrameRect.anchorMin = new Vector2(0.5f, 0.5f);
            snapshotFrameRect.anchorMax = new Vector2(0.5f, 0.5f);
            snapshotFrameRect.pivot = new Vector2(0.5f, 0.5f);
            snapshotFrameRect.anchoredPosition = new Vector2(-362f, -4f);
            snapshotFrameRect.sizeDelta = new Vector2(560f, 498f);
            snapshotFrameRect.localRotation = Quaternion.Euler(0f, 0f, 2.4f);
            snapshotFrameRect.SetAsFirstSibling();

            // Soft layered drop shadow behind Polaroid card
            RectTransform shadowRt = CreateColorRect("Shadow", snapshotFrameRect, new Color(0f, 0f, 0f, 0.54f));
            shadowRt.anchorMin = Vector2.zero;
            shadowRt.anchorMax = Vector2.one;
            shadowRt.offsetMin = new Vector2(12f, -16f);
            shadowRt.offsetMax = new Vector2(12f, -16f);

            // Outer cream-white Polaroid matte border
            RectTransform paperRt = CreateColorRect("PolaroidPaper", snapshotFrameRect, new Color(0.98f, 0.97f, 0.94f, 1f));
            paperRt.anchorMin = Vector2.zero;
            paperRt.anchorMax = Vector2.one;
            paperRt.offsetMin = Vector2.zero;
            paperRt.offsetMax = Vector2.zero;

            // Playful translucent masking tape strip pinning the top of the Polaroid
            RectTransform tapeRt = CreateColorRect("PolaroidTape", snapshotFrameRect, new Color(0.96f, 0.90f, 0.68f, 0.72f));
            tapeRt.anchorMin = new Vector2(0.5f, 1f);
            tapeRt.anchorMax = new Vector2(0.5f, 1f);
            tapeRt.pivot = new Vector2(0.5f, 0.5f);
            tapeRt.anchoredPosition = new Vector2(0f, 4f);
            tapeRt.sizeDelta = new Vector2(138f, 30f);
            tapeRt.localRotation = Quaternion.Euler(0f, 0f, -3.5f);

            // Subtle inner dark photo bezel
            RectTransform bezelRt = CreateColorRect("PhotoBezel", snapshotFrameRect, new Color(0.08f, 0.11f, 0.16f, 1f));
            bezelRt.anchorMin = new Vector2(0.5f, 0.5f);
            bezelRt.anchorMax = new Vector2(0.5f, 0.5f);
            bezelRt.anchoredPosition = new Vector2(0f, 44f);
            bezelRt.sizeDelta = new Vector2(516f, 350f);

            // Live captured RawImage crash photo
            GameObject rawGo = new GameObject("SnapshotPhoto", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            rawGo.transform.SetParent(bezelRt, false);
            RectTransform rawRt = rawGo.GetComponent<RectTransform>();
            rawRt.anchorMin = Vector2.zero;
            rawRt.anchorMax = Vector2.one;
            rawRt.offsetMin = new Vector2(6f, 6f);
            rawRt.offsetMax = new Vector2(-6f, -6f);
            snapshotRawImage = rawGo.GetComponent<RawImage>();
            snapshotRawImage.raycastTarget = false;
            snapshotRawImage.color = Color.white;

            // Crisp bottom-right camera film stamp inside the photo (never covers top coins!)
            RectTransform stampBg = CreateColorRect("CrashCamStampBorder", bezelRt, new Color(0.06f, 0.08f, 0.12f, 0.88f));
            stampBg.anchorMin = new Vector2(1f, 0f);
            stampBg.anchorMax = new Vector2(1f, 0f);
            stampBg.pivot = new Vector2(1f, 0f);
            stampBg.anchoredPosition = new Vector2(-12f, 12f);
            stampBg.sizeDelta = new Vector2(156f, 32f);

            RectTransform stampRt = CreateColorRect("CrashCamStamp", stampBg, new Color(0.86f, 0.16f, 0.18f, 0.96f));
            StretchFill(stampRt, 2f, 2f);

            TMP_Text stampText = CreateLabel("StampLabel", stampRt, "CRASH CAM", font, 15f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            stampText.enableAutoSizing = true;
            stampText.fontSizeMin = 12f;
            stampText.fontSizeMax = 15f;
            StretchFill(stampText.rectTransform, 6f, 2f);

            // Bottom white Polaroid caption strip
            RectTransform captionRoot = new GameObject("CaptionArea", typeof(RectTransform)).GetComponent<RectTransform>();
            captionRoot.SetParent(snapshotFrameRect, false);
            captionRoot.anchorMin = new Vector2(0.5f, 0f);
            captionRoot.anchorMax = new Vector2(0.5f, 0f);
            captionRoot.pivot = new Vector2(0.5f, 0f);
            captionRoot.anchoredPosition = new Vector2(0f, 16f);
            captionRoot.sizeDelta = new Vector2(520f, 76f);

            snapshotCaptionPrimary = CreateLabel(
                "CaptionPrimary",
                captionRoot,
                "COUNTRYSIDE  •  0 m",
                font,
                25f,
                new Color(0.10f, 0.14f, 0.22f, 1f),
                TextAlignmentOptions.Center,
                FontStyles.Bold);
            snapshotCaptionPrimary.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            snapshotCaptionPrimary.rectTransform.anchorMax = new Vector2(1f, 1f);
            snapshotCaptionPrimary.rectTransform.offsetMin = new Vector2(8f, 0f);
            snapshotCaptionPrimary.rectTransform.offsetMax = new Vector2(-8f, -2f);
            snapshotCaptionPrimary.enableAutoSizing = true;
            snapshotCaptionPrimary.fontSizeMin = 17f;
            snapshotCaptionPrimary.fontSizeMax = 25f;

            snapshotCaptionSecondary = CreateLabel(
                "CaptionSecondary",
                captionRoot,
                "HILL JEEP  •  CRASH SNAPSHOT",
                font,
                17f,
                new Color(0.36f, 0.42f, 0.52f, 1f),
                TextAlignmentOptions.Center,
                FontStyles.Bold);
            snapshotCaptionSecondary.rectTransform.anchorMin = new Vector2(0f, 0f);
            snapshotCaptionSecondary.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            snapshotCaptionSecondary.rectTransform.offsetMin = new Vector2(8f, 2f);
            snapshotCaptionSecondary.rectTransform.offsetMax = new Vector2(-8f, 0f);
            snapshotCaptionSecondary.enableAutoSizing = true;
            snapshotCaptionSecondary.fontSizeMin = 13f;
            snapshotCaptionSecondary.fontSizeMax = 17f;
        }

        private void ConfigureRightResultsCard(RectTransform card, TMP_FontAsset font)
        {
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = new Vector2(332f, 0f);
            card.sizeDelta = new Vector2(690f, 650f);

            // Sleek crimson-navy header band & gold hairline divider behind title
            RectTransform headerBand = CreateColorRect("HeaderBand", card, new Color(0.24f, 0.08f, 0.12f, 0.72f));
            headerBand.anchorMin = new Vector2(0.5f, 1f);
            headerBand.anchorMax = new Vector2(0.5f, 1f);
            headerBand.pivot = new Vector2(0.5f, 0.5f);
            headerBand.anchoredPosition = new Vector2(0f, -64f);
            headerBand.sizeDelta = new Vector2(588f, 58f);
            headerBand.SetAsFirstSibling();

            RectTransform headerRule = CreateColorRect("HeaderGoldRule", headerBand, new Color(1.0f, 0.78f, 0.24f, 0.75f));
            headerRule.anchorMin = new Vector2(0f, 0f);
            headerRule.anchorMax = new Vector2(1f, 0f);
            headerRule.pivot = new Vector2(0.5f, 0f);
            headerRule.anchoredPosition = Vector2.zero;
            headerRule.sizeDelta = new Vector2(0f, 3f);

            // Title banner safely centered inside HeaderBand
            if (titleReasonText != null)
            {
                RectTransform rt = titleReasonText.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, -62f);
                rt.sizeDelta = new Vector2(588f, 54f);
                titleReasonText.fontSize = 42f;
                titleReasonText.enableAutoSizing = true;
                titleReasonText.fontSizeMin = 28f;
                titleReasonText.fontSizeMax = 42f;
                titleReasonText.alignment = TextAlignmentOptions.Center;
                titleReasonText.horizontalAlignment = HorizontalAlignmentOptions.Center;
            }

            // Crisp emerald-gold flat banner for NEW BEST DISTANCE! (never squished by button sprite padding!)
            if (newRecordBanner != null)
            {
                RectTransform badgeRt = newRecordBanner.GetComponent<RectTransform>();
                if (badgeRt != null)
                {
                    badgeRt.anchorMin = new Vector2(0.5f, 1f);
                    badgeRt.anchorMax = new Vector2(0.5f, 1f);
                    badgeRt.pivot = new Vector2(0.5f, 0.5f);
                    badgeRt.anchoredPosition = new Vector2(0f, -124f);
                    badgeRt.sizeDelta = new Vector2(436f, 42f);
                }

                Image badgeImg = newRecordBanner.GetComponent<Image>();
                if (badgeImg != null)
                {
                    badgeImg.sprite = null;
                    badgeImg.type = Image.Type.Simple;
                    badgeImg.color = new Color(0.11f, 0.64f, 0.28f, 0.96f);
                }

                RectTransform badgeBorderTop = CreateColorRect("BadgeGoldTop", badgeRt, new Color(0.68f, 1.0f, 0.56f, 0.90f));
                badgeBorderTop.anchorMin = new Vector2(0f, 1f);
                badgeBorderTop.anchorMax = new Vector2(1f, 1f);
                badgeBorderTop.pivot = new Vector2(0.5f, 1f);
                badgeBorderTop.anchoredPosition = Vector2.zero;
                badgeBorderTop.sizeDelta = new Vector2(0f, 3f);

                RectTransform badgeBorderBot = CreateColorRect("BadgeGoldBot", badgeRt, new Color(0.05f, 0.36f, 0.14f, 0.95f));
                badgeBorderBot.anchorMin = new Vector2(0f, 0f);
                badgeBorderBot.anchorMax = new Vector2(1f, 0f);
                badgeBorderBot.pivot = new Vector2(0.5f, 0f);
                badgeBorderBot.anchoredPosition = Vector2.zero;
                badgeBorderBot.sizeDelta = new Vector2(0f, 3f);

                TMP_Text badgeText = newRecordBanner.GetComponentInChildren<TMP_Text>(includeInactive: true);
                if (badgeText != null)
                {
                    badgeText.text = "NEW BEST DISTANCE!";
                    badgeText.color = Color.white;
                    badgeText.alignment = TextAlignmentOptions.Center;
                    badgeText.horizontalAlignment = HorizontalAlignmentOptions.Center;
                    badgeText.verticalAlignment = VerticalAlignmentOptions.Middle;
                    badgeText.enableAutoSizing = true;
                    badgeText.fontSizeMin = 16f;
                    badgeText.fontSizeMax = 21f;
                    badgeText.fontStyle = FontStyles.Bold;
                    badgeText.textWrappingMode = TextWrappingModes.NoWrap;
                    StretchFill(badgeText.rectTransform, 16f, 4f);
                }
            }

            // Build 4 clean stat row strips + 1 gold Total Earned highlight bar safely inside the card rim
            ConfigureStatRow(card, font, "Row_Distance", "DISTANCE", distanceValueText, -186f, 52f,
                new Color(0.07f, 0.12f, 0.21f, 0.88f), new Color(0.75f, 0.84f, 0.95f, 1f), Color.white, 21f, 30f, false);

            ConfigureStatRow(card, font, "Row_Best", "BEST DISTANCE", bestDistanceValueText, -246f, 52f,
                new Color(0.05f, 0.09f, 0.17f, 0.88f), new Color(0.75f, 0.84f, 0.95f, 1f), new Color(1.0f, 0.86f, 0.30f, 1f), 21f, 30f, false);

            ConfigureStatRow(card, font, "Row_Coins", "COINS COLLECTED", collectedCoinsText, -306f, 52f,
                new Color(0.07f, 0.12f, 0.21f, 0.88f), new Color(0.75f, 0.84f, 0.95f, 1f), new Color(1.0f, 0.86f, 0.30f, 1f), 21f, 28f, false);

            ConfigureStatRow(card, font, "Row_Bonus", "STUNT & BONUS", stuntBonusText, -366f, 52f,
                new Color(0.05f, 0.09f, 0.17f, 0.88f), new Color(0.75f, 0.84f, 0.95f, 1f), new Color(0.38f, 0.96f, 0.58f, 1f), 21f, 28f, false);

            ConfigureStatRow(card, font, "Row_Total", "TOTAL EARNED", totalRewardText, -446f, 74f,
                new Color(0.26f, 0.19f, 0.05f, 0.94f), new Color(1.0f, 0.88f, 0.38f, 1f), new Color(1.0f, 0.88f, 0.22f, 1f), 24f, 40f, true);

            // Evenly spaced tactile action buttons safely inside bottom rounded border
            ConfigureActionButton(retryButton, new Vector2(-198f, 78f), new Vector2(184f, 76f));
            ConfigureActionButton(garageButton, new Vector2(0f, 78f), new Vector2(184f, 76f));
            ConfigureActionButton(mainMenuButton, new Vector2(198f, 78f), new Vector2(184f, 76f));
        }

        private static void ConfigureStatRow(
            RectTransform card,
            TMP_FontAsset font,
            string rowName,
            string leftTitle,
            TMP_Text valueText,
            float topOffsetY,
            float rowHeight,
            Color rowColor,
            Color labelColor,
            Color valueColor,
            float labelFontSize,
            float valueFontSize,
            bool addGoldAccent)
        {
            RectTransform rowRt = CreateColorRect(rowName, card, rowColor);
            rowRt.anchorMin = new Vector2(0.5f, 1f);
            rowRt.anchorMax = new Vector2(0.5f, 1f);
            rowRt.pivot = new Vector2(0.5f, 0.5f);
            rowRt.anchoredPosition = new Vector2(0f, topOffsetY);
            rowRt.sizeDelta = new Vector2(588f, rowHeight);

            // Thin subtle bottom separator line on normal rows or bright gold top/bottom rim on Total row
            if (addGoldAccent)
            {
                RectTransform topBar = CreateColorRect("GoldAccentTop", rowRt, new Color(1.0f, 0.82f, 0.22f, 0.90f));
                topBar.anchorMin = new Vector2(0f, 1f);
                topBar.anchorMax = new Vector2(1f, 1f);
                topBar.pivot = new Vector2(0.5f, 1f);
                topBar.anchoredPosition = Vector2.zero;
                topBar.sizeDelta = new Vector2(0f, 3f);

                RectTransform botBar = CreateColorRect("GoldAccentBottom", rowRt, new Color(1.0f, 0.82f, 0.22f, 0.90f));
                botBar.anchorMin = new Vector2(0f, 0f);
                botBar.anchorMax = new Vector2(1f, 0f);
                botBar.pivot = new Vector2(0.5f, 0f);
                botBar.anchoredPosition = Vector2.zero;
                botBar.sizeDelta = new Vector2(0f, 3f);
            }
            else
            {
                RectTransform hair = CreateColorRect("Hairline", rowRt, new Color(0.28f, 0.40f, 0.58f, 0.32f));
                hair.anchorMin = new Vector2(0f, 0f);
                hair.anchorMax = new Vector2(1f, 0f);
                hair.pivot = new Vector2(0.5f, 0f);
                hair.anchoredPosition = Vector2.zero;
                hair.sizeDelta = new Vector2(0f, 1.5f);
            }

            TMP_Text leftLabel = CreateLabel("Label", rowRt, leftTitle, font, labelFontSize, labelColor, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            leftLabel.horizontalAlignment = HorizontalAlignmentOptions.Left;
            leftLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
            leftLabel.rectTransform.anchorMin = new Vector2(0f, 0f);
            leftLabel.rectTransform.anchorMax = new Vector2(0.56f, 1f);
            leftLabel.rectTransform.offsetMin = new Vector2(24f, 0f);
            leftLabel.rectTransform.offsetMax = Vector2.zero;

            if (valueText != null)
            {
                // Reparent valueText directly inside rowRt so right-edge alignment is 100% flush!
                RectTransform valRt = valueText.rectTransform;
                valRt.SetParent(rowRt, false);
                valRt.anchorMin = new Vector2(0.46f, 0f);
                valRt.anchorMax = new Vector2(1f, 1f);
                valRt.pivot = new Vector2(1f, 0.5f);
                valRt.offsetMin = Vector2.zero;
                valRt.offsetMax = new Vector2(-24f, 0f);

                valueText.alignment = TextAlignmentOptions.MidlineRight;
                valueText.horizontalAlignment = HorizontalAlignmentOptions.Right;
                valueText.verticalAlignment = VerticalAlignmentOptions.Middle;
                valueText.margin = Vector4.zero;
                valueText.color = valueColor;
                valueText.fontSize = valueFontSize;
                valueText.enableAutoSizing = true;
                valueText.fontSizeMin = 18f;
                valueText.fontSizeMax = valueFontSize;
                valueText.fontStyle = FontStyles.Bold;
                valueText.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        private static void ConfigureActionButton(Button button, Vector2 anchoredPos, Vector2 size)
        {
            if (button == null)
            {
                return;
            }

            RectTransform rt = button.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = anchoredPos;
                rt.sizeDelta = size;
            }

            TMP_Text lbl = button.GetComponentInChildren<TMP_Text>(includeInactive: true);
            if (lbl != null)
            {
                lbl.alignment = TextAlignmentOptions.Center;
                lbl.horizontalAlignment = HorizontalAlignmentOptions.Center;
                lbl.verticalAlignment = VerticalAlignmentOptions.Middle;
                lbl.enableAutoSizing = true;
                lbl.fontSizeMin = 20f;
                lbl.fontSizeMax = 27f;
                // Visually lift label +4px onto the bright glossy upper face of the 3D oval button
                lbl.rectTransform.anchorMin = Vector2.zero;
                lbl.rectTransform.anchorMax = Vector2.one;
                lbl.rectTransform.offsetMin = new Vector2(8f, 10f);
                lbl.rectTransform.offsetMax = new Vector2(-8f, -2f);
            }
        }

        private void BuildShutterFlashOverlay(RectTransform parent)
        {
            GameObject flashGo = new GameObject("ShutterFlashOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            flashGo.transform.SetParent(parent, false);
            RectTransform rt = flashGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-360f, -180f);
            rt.offsetMax = new Vector2(360f, 180f);
            rt.SetAsLastSibling();

            Image img = flashGo.GetComponent<Image>();
            img.color = Color.white;
            img.raycastTarget = false;

            shutterFlashGroup = flashGo.GetComponent<CanvasGroup>();
            shutterFlashGroup.alpha = 0f;
            shutterFlashGroup.blocksRaycasts = false;
            shutterFlashGroup.interactable = false;
            flashGo.SetActive(false);
        }

        private static RectTransform CreateColorRect(string name, RectTransform parent, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return go.GetComponent<RectTransform>();
        }

        private static TMP_Text CreateLabel(
            string name,
            RectTransform parent,
            string text,
            TMP_FontAsset font,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment,
            FontStyles style)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null)
            {
                tmp.font = font;
            }

            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.fontStyle = style;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void StretchFill(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        private void HandleRetry()
        {
            if (actionConsumed)
            {
                return;
            }

            actionConsumed = true;
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            RetryClicked?.Invoke();
        }

        private void HandleGarage()
        {
            if (actionConsumed)
            {
                return;
            }

            actionConsumed = true;
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            GarageClicked?.Invoke();
        }

        private void HandleMainMenu()
        {
            if (actionConsumed)
            {
                return;
            }

            actionConsumed = true;
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            MainMenuClicked?.Invoke();
        }
    }
}
