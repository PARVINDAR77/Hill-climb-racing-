using System;
using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.UI.Animation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HillRacing.UI.Gameplay
{
    public sealed class PauseMenuController : MonoBehaviour
    {
        [Header("Panel & Controls")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private UIAnimatorUtility panelAnimator;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Inline Quick Settings (Optional)")]
        [SerializeField] private GameObject quickSettingsRoot;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;

        private const float CollapsedCardHeight = 508f;
        private const float ExpandedCardHeight = 674f;

        private float lastNonZeroMusicVolume = 0.65f;
        private float lastNonZeroSfxVolume = 0.85f;
        private bool layoutPolished;
        private RectTransform pauseCardRect;
        private TMP_Text audioToggleLabel;
        private TMP_Text musicPercentText;
        private TMP_Text sfxPercentText;

        public event Action ResumeClicked;
        public event Action RestartClicked;
        public event Action MainMenuClicked;

        public bool IsVisible => panelRoot != null && panelRoot.activeSelf;
        public bool IsMusicMuted => AppServices.Audio != null && AppServices.Audio.MusicVolume <= 0.001f;
        public bool IsSoundMuted => AppServices.Audio != null && AppServices.Audio.SfxVolume <= 0.001f;

        private void Awake()
        {
            EnsurePauseMenuPolish();

            if (resumeButton != null)
            {
                resumeButton.onClick.AddListener(HandleResume);
            }

            if (restartButton != null)
            {
                restartButton.onClick.AddListener(HandleRestart);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.AddListener(HandleToggleQuickSettings);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.AddListener(HandleMainMenu);
            }

            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.onValueChanged.AddListener(HandleMusicChanged);
            }

            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.onValueChanged.AddListener(HandleSfxChanged);
            }

            Hide();
        }

        public void Show()
        {
            EnsurePauseMenuPolish();

            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            SetQuickSettingsExpanded(false);
            SyncSlidersFromSave();
            panelAnimator?.PlayFadeIn(0.18f);
        }

        public void Hide()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }

            SetQuickSettingsExpanded(false);
        }

        private void SyncSlidersFromSave()
        {
            if (AppServices.Save != null && AppServices.Save.Data != null && AppServices.Save.Data.settings != null)
            {
                float music = Mathf.Clamp01(AppServices.Save.Data.settings.musicVolume);
                float sfx = Mathf.Clamp01(AppServices.Save.Data.settings.sfxVolume);

                if (musicVolumeSlider != null)
                {
                    musicVolumeSlider.SetValueWithoutNotify(music);
                }

                if (sfxVolumeSlider != null)
                {
                    sfxVolumeSlider.SetValueWithoutNotify(sfx);
                }

                UpdateVolumeReadouts(music, sfx);
            }
        }

        private void HandleResume()
        {
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            ResumeClicked?.Invoke();
        }

        private void HandleRestart()
        {
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            RestartClicked?.Invoke();
        }

        private void HandleToggleQuickSettings()
        {
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            if (quickSettingsRoot != null)
            {
                bool next = !quickSettingsRoot.activeSelf;
                SetQuickSettingsExpanded(next);
                if (next)
                {
                    SyncSlidersFromSave();
                }
            }
        }

        private void SetQuickSettingsExpanded(bool expanded)
        {
            if (quickSettingsRoot != null)
            {
                quickSettingsRoot.SetActive(expanded);
            }

            if (pauseCardRect != null)
            {
                pauseCardRect.sizeDelta = new Vector2(548f, expanded ? ExpandedCardHeight : CollapsedCardHeight);
            }

            if (audioToggleLabel != null)
            {
                audioToggleLabel.text = expanded ? "HIDE AUDIO" : "AUDIO";
            }
        }

        private void HandleMainMenu()
        {
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            MainMenuClicked?.Invoke();
        }

        public void ToggleMusicMute()
        {
            float current = AppServices.Audio != null ? AppServices.Audio.MusicVolume : 0.65f;
            if (current > 0.001f)
            {
                lastNonZeroMusicVolume = current;
                HandleMusicChanged(0f);
            }
            else
            {
                HandleMusicChanged(lastNonZeroMusicVolume > 0.05f ? lastNonZeroMusicVolume : 0.65f);
            }

            SyncSlidersFromSave();
        }

        public void ToggleSoundMute()
        {
            float current = AppServices.Audio != null ? AppServices.Audio.SfxVolume : 0.85f;
            if (current > 0.001f)
            {
                lastNonZeroSfxVolume = current;
                HandleSfxChanged(0f);
            }
            else
            {
                HandleSfxChanged(lastNonZeroSfxVolume > 0.05f ? lastNonZeroSfxVolume : 0.85f);
            }

            SyncSlidersFromSave();
        }

        private void HandleMusicChanged(float value)
        {
            float clamped = Mathf.Clamp01(value);
            if (clamped > 0.05f)
            {
                lastNonZeroMusicVolume = clamped;
            }

            AppServices.Audio?.SetMusicVolume(clamped);
            if (AppServices.Save != null && AppServices.Save.Data != null)
            {
                AppServices.Save.Data.settings.musicVolume = clamped;
                AppServices.Save.SaveNow();
            }

            UpdateVolumeReadouts(clamped, sfxVolumeSlider != null ? sfxVolumeSlider.value : lastNonZeroSfxVolume);
        }

        private void HandleSfxChanged(float value)
        {
            float clamped = Mathf.Clamp01(value);
            if (clamped > 0.05f)
            {
                lastNonZeroSfxVolume = clamped;
            }

            AppServices.Audio?.SetSfxVolume(clamped);
            if (AppServices.Save != null && AppServices.Save.Data != null)
            {
                AppServices.Save.Data.settings.sfxVolume = clamped;
                AppServices.Save.SaveNow();
            }

            UpdateVolumeReadouts(musicVolumeSlider != null ? musicVolumeSlider.value : lastNonZeroMusicVolume, clamped);
        }

        private void UpdateVolumeReadouts(float music01, float sfx01)
        {
            if (musicPercentText != null)
            {
                musicPercentText.text = $"{Mathf.RoundToInt(Mathf.Clamp01(music01) * 100f)}%";
            }

            if (sfxPercentText != null)
            {
                sfxPercentText.text = $"{Mathf.RoundToInt(Mathf.Clamp01(sfx01) * 100f)}%";
            }
        }

        /// <summary>
        /// Upgrades the Pause dialog into a crisp, properly proportioned arcade modal:
        /// header accent ribbon, optically centered 3D button labels, and stacked
        /// labeled MUSIC / SFX sliders with live percentage readouts inside an inset audio box.
        /// </summary>
        private void EnsurePauseMenuPolish()
        {
            if (layoutPolished)
            {
                return;
            }

            layoutPolished = true;

            if (panelRoot != null)
            {
                Image scrim = panelRoot.GetComponent<Image>();
                if (scrim != null)
                {
                    scrim.color = new Color(0.02f, 0.04f, 0.09f, 0.76f);
                }
            }

            Transform cardTransform = resumeButton != null ? resumeButton.transform.parent : null;
            pauseCardRect = cardTransform as RectTransform;
            if (pauseCardRect == null)
            {
                return;
            }

            pauseCardRect.anchoredPosition = Vector2.zero;
            pauseCardRect.sizeDelta = new Vector2(548f, CollapsedCardHeight);

            TMP_Text templateFontSource = resumeButton != null ? resumeButton.GetComponentInChildren<TMP_Text>(true) : null;
            TMP_FontAsset fontAsset = templateFontSource != null ? templateFontSource.font : null;

            // Header band + crisp divider accent cleanly inside rounded card bevel
            GameObject headerBand = new GameObject("PauseHeaderRibbon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            headerBand.transform.SetParent(pauseCardRect, false);
            headerBand.transform.SetAsFirstSibling();
            RectTransform headerRt = headerBand.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0.5f, 1f);
            headerRt.anchorMax = new Vector2(0.5f, 1f);
            headerRt.anchoredPosition = new Vector2(0f, -60f);
            headerRt.sizeDelta = new Vector2(486f, 68f);
            Image headerImg = headerBand.GetComponent<Image>();
            headerImg.color = new Color(0.04f, 0.12f, 0.28f, 0.78f);
            headerImg.raycastTarget = false;

            GameObject divider = new GameObject("HeaderAccentLine", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            divider.transform.SetParent(headerRt, false);
            RectTransform divRt = divider.GetComponent<RectTransform>();
            divRt.anchorMin = new Vector2(0f, 0f);
            divRt.anchorMax = new Vector2(1f, 0f);
            divRt.anchoredPosition = new Vector2(0f, 0f);
            divRt.sizeDelta = new Vector2(0f, 3f);
            Image divImg = divider.GetComponent<Image>();
            divImg.color = new Color(0.38f, 0.84f, 1.0f, 0.92f);
            divImg.raycastTarget = false;

            // Style PauseTitle cleanly inside the header ribbon
            Transform titleTf = pauseCardRect.Find("PauseTitle");
            if (titleTf != null)
            {
                RectTransform titleRt = titleTf as RectTransform;
                if (titleRt != null)
                {
                    titleRt.anchorMin = new Vector2(0.5f, 1f);
                    titleRt.anchorMax = new Vector2(0.5f, 1f);
                    titleRt.anchoredPosition = new Vector2(0f, -60f);
                    titleRt.sizeDelta = new Vector2(460f, 60f);
                }

                TMP_Text titleTxt = titleTf.GetComponent<TMP_Text>();
                if (titleTxt != null)
                {
                    titleTxt.color = new Color(0.95f, 0.98f, 1.0f, 1f);
                    titleTxt.fontSize = 38f;
                    titleTxt.fontStyle = FontStyles.Bold;
                    titleTxt.alignment = TextAlignmentOptions.Center;
                }
            }

            // Even vertical rhythm & optically centered labels (shifted +5px onto glossy upper button face)
            StylePauseButton(resumeButton, -150f, 424f, 74f);
            StylePauseButton(restartButton, -236f, 424f, 74f);
            StylePauseButton(settingsButton, -322f, 424f, 74f);
            StylePauseButton(mainMenuButton, -408f, 424f, 74f);

            audioToggleLabel = settingsButton != null ? settingsButton.GetComponentInChildren<TMP_Text>(true) : null;

            // Redesign QuickSettingsRoot into a spacious, clearly labeled 2-row Audio Drawer
            if (quickSettingsRoot != null)
            {
                RectTransform qsRt = quickSettingsRoot.GetComponent<RectTransform>();
                if (qsRt != null)
                {
                    qsRt.anchorMin = new Vector2(0.5f, 0f);
                    qsRt.anchorMax = new Vector2(0.5f, 0f);
                    qsRt.anchoredPosition = new Vector2(0f, 108f);
                    qsRt.sizeDelta = new Vector2(456f, 146f);

                    // Dark inset tray behind the two audio rows
                    Image qsBg = quickSettingsRoot.GetComponent<Image>();
                    if (qsBg == null)
                    {
                        qsBg = quickSettingsRoot.AddComponent<Image>();
                    }

                    qsBg.color = new Color(0.04f, 0.09f, 0.19f, 0.92f);
                    qsBg.raycastTarget = false;

                    GameObject topLine = new GameObject("AudioTrayAccent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    topLine.transform.SetParent(qsRt, false);
                    topLine.transform.SetAsFirstSibling();
                    RectTransform tlRt = topLine.GetComponent<RectTransform>();
                    tlRt.anchorMin = new Vector2(0f, 1f);
                    tlRt.anchorMax = new Vector2(1f, 1f);
                    tlRt.anchoredPosition = new Vector2(0f, -1f);
                    tlRt.sizeDelta = new Vector2(0f, 2.5f);
                    Image tlImg = topLine.GetComponent<Image>();
                    tlImg.color = new Color(0.32f, 0.78f, 1.0f, 0.65f);
                    tlImg.raycastTarget = false;

                    musicPercentText = ConfigureAudioSliderRow(
                        qsRt,
                        musicVolumeSlider,
                        "MUSIC",
                        34f,
                        new Color(0.46f, 0.92f, 1.0f, 1f),
                        new Color(0.18f, 0.84f, 1.0f, 1f),
                        fontAsset);

                    sfxPercentText = ConfigureAudioSliderRow(
                        qsRt,
                        sfxVolumeSlider,
                        "SFX",
                        -34f,
                        new Color(0.46f, 1.0f, 0.62f, 1f),
                        new Color(0.20f, 0.94f, 0.44f, 1f),
                        fontAsset);
                }
            }
        }

        private static void StylePauseButton(Button btn, float anchoredY, float width, float height)
        {
            if (btn == null)
            {
                return;
            }

            RectTransform rt = btn.transform as RectTransform;
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, anchoredY);
                rt.sizeDelta = new Vector2(width, height);
            }

            TMP_Text txt = btn.GetComponentInChildren<TMP_Text>(true);
            if (txt != null)
            {
                RectTransform txtRt = txt.rectTransform;
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.anchoredPosition = new Vector2(0f, 5f);
                txtRt.sizeDelta = Vector2.zero;
                txt.fontSize = 28f;
                txt.fontStyle = FontStyles.Bold;
                txt.alignment = TextAlignmentOptions.Center;
                txt.color = Color.white;
            }
        }

        private static TMP_Text ConfigureAudioSliderRow(
            RectTransform container,
            Slider slider,
            string labelText,
            float rowY,
            Color labelColor,
            Color fillTint,
            TMP_FontAsset fontAsset)
        {
            if (container == null || slider == null)
            {
                return null;
            }

            // Left channel label ("MUSIC" / "SFX")
            TMP_Text leftLabel = CreateRowText(
                container,
                $"{labelText}_Label",
                labelText,
                new Vector2(-162f, rowY),
                new Vector2(96f, 40f),
                labelColor,
                21f,
                TextAlignmentOptions.MidlineLeft,
                fontAsset);
            if (leftLabel != null)
            {
                leftLabel.fontStyle = FontStyles.Bold;
            }

            // Right percentage readout ("85%")
            TMP_Text rightPercent = CreateRowText(
                container,
                $"{labelText}_Percent",
                "100%",
                new Vector2(180f, rowY),
                new Vector2(68f, 40f),
                Color.white,
                20f,
                TextAlignmentOptions.MidlineRight,
                fontAsset);
            if (rightPercent != null)
            {
                rightPercent.fontStyle = FontStyles.Bold;
            }

            // Centered sleek full-width slider between left label and right readout
            RectTransform sRt = slider.transform as RectTransform;
            if (sRt != null)
            {
                sRt.anchorMin = new Vector2(0.5f, 0.5f);
                sRt.anchorMax = new Vector2(0.5f, 0.5f);
                sRt.anchoredPosition = new Vector2(18f, rowY);
                sRt.sizeDelta = new Vector2(236f, 38f);
            }

            // Smooth horizontal 3-slice pill track (24px tall) + inset glossy fill (17px tall) + crisp round chrome knob
            Transform bgTf = slider.transform.childCount > 0 ? slider.transform.GetChild(0) : null;
            if (bgTf is RectTransform bgRt)
            {
                bgRt.anchorMin = new Vector2(0f, 0.18f);
                bgRt.anchorMax = new Vector2(1f, 0.82f);
                bgRt.anchoredPosition = Vector2.zero;
                bgRt.sizeDelta = Vector2.zero;
            }

            if (slider.fillRect != null)
            {
                RectTransform fillArea = slider.fillRect.parent as RectTransform;
                if (fillArea != null)
                {
                    fillArea.anchorMin = new Vector2(0f, 0.28f);
                    fillArea.anchorMax = new Vector2(1f, 0.72f);
                    fillArea.anchoredPosition = Vector2.zero;
                    fillArea.sizeDelta = new Vector2(-10f, 0f);
                }

                Image fillImg = slider.fillRect.GetComponent<Image>();
                if (fillImg != null)
                {
                    fillImg.color = fillTint;
                    fillImg.type = Image.Type.Sliced;
                }
            }

            if (slider.handleRect != null)
            {
                RectTransform handleArea = slider.handleRect.parent as RectTransform;
                if (handleArea != null)
                {
                    handleArea.anchorMin = Vector2.zero;
                    handleArea.anchorMax = Vector2.one;
                    handleArea.anchoredPosition = Vector2.zero;
                    handleArea.sizeDelta = new Vector2(-24f, 0f);
                }

                slider.handleRect.sizeDelta = new Vector2(38f, 0f);
                Image handleImg = slider.handleRect.GetComponent<Image>();
                if (handleImg != null)
                {
                    handleImg.color = Color.white;
                    handleImg.type = Image.Type.Simple;
                    handleImg.preserveAspect = true;
                }
            }

            return rightPercent;
        }

        private static TMP_Text CreateRowText(
            RectTransform parent,
            string objectName,
            string text,
            Vector2 anchoredPos,
            Vector2 size,
            Color color,
            float fontSize,
            TextAlignmentOptions alignment,
            TMP_FontAsset fontAsset)
        {
            GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (fontAsset != null)
            {
                tmp.font = fontAsset;
            }

            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.enableAutoSizing = false;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
