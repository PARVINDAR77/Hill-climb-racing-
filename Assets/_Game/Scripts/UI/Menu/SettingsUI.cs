using System;
using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HillRacing.UI.Menu
{
    public sealed class SettingsUI : MonoBehaviour
    {
        [Header("Audio & Gameplay Controls")]
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private Toggle vibrationToggle;
        [SerializeField] private Button qualityCycleButton;
        [SerializeField] private TMP_Text qualityLabelText;
        [SerializeField] private Button fpsCycleButton;
        [SerializeField] private TMP_Text fpsLabelText;
        [SerializeField] private TMP_Text privacyInfoText;

        [Header("Reset Progress Confirmation")]
        [SerializeField] private Button requestResetButton;
        [SerializeField] private GameObject confirmResetModal;
        [SerializeField] private Button confirmResetYesButton;
        [SerializeField] private Button confirmResetCancelButton;
        [SerializeField] private TMP_Text statusMessageText;

        [Header("Navigation")]
        [SerializeField] private Button backButton;

        public event Action BackClicked;
        public event Action ProgressWasReset;

        private void Awake()
        {
            PolishSliderLayout(musicVolumeSlider, new Color(0.18f, 0.84f, 1.0f, 1f));
            PolishSliderLayout(sfxVolumeSlider, new Color(0.20f, 0.94f, 0.44f, 1f));

            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.onValueChanged.AddListener(HandleMusicChanged);
            }

            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.onValueChanged.AddListener(HandleSfxChanged);
            }

            if (vibrationToggle != null)
            {
                vibrationToggle.onValueChanged.AddListener(HandleVibrationChanged);
            }

            if (qualityCycleButton != null)
            {
                qualityCycleButton.onClick.AddListener(HandleCycleQuality);
            }

            if (fpsCycleButton != null)
            {
                fpsCycleButton.onClick.AddListener(HandleToggleFps);
            }

            if (requestResetButton != null)
            {
                requestResetButton.onClick.AddListener(HandleRequestReset);
            }

            if (confirmResetYesButton != null)
            {
                confirmResetYesButton.onClick.AddListener(HandleConfirmReset);
            }

            if (confirmResetCancelButton != null)
            {
                confirmResetCancelButton.onClick.AddListener(HandleCancelReset);
            }

            if (backButton != null)
            {
                backButton.onClick.AddListener(HandleBack);
            }

            if (confirmResetModal != null)
            {
                confirmResetModal.SetActive(false);
            }
        }

        public void Refresh()
        {
            if (confirmResetModal != null)
            {
                confirmResetModal.SetActive(false);
            }

            if (statusMessageText != null)
            {
                statusMessageText.text = string.Empty;
            }

            if (privacyInfoText != null)
            {
                privacyInfoText.text = "Offline-first game. All progress & settings are stored locally on your device. No analytics or tracking SDKs.";
            }

            PlayerSettingsSaveData s = AppServices.Save?.Data?.settings;
            if (s == null)
            {
                return;
            }

            musicVolumeSlider?.SetValueWithoutNotify(s.musicVolume);
            sfxVolumeSlider?.SetValueWithoutNotify(s.sfxVolume);
            vibrationToggle?.SetIsOnWithoutNotify(s.vibrationEnabled);
            UpdateLabels(s);
        }

        private void UpdateLabels(PlayerSettingsSaveData s)
        {
            if (qualityLabelText != null)
            {
                GraphicsQualityTier tier = (GraphicsQualityTier)Mathf.Clamp(s.qualityLevel, 0, 2);
                qualityLabelText.text = $"GRAPHICS: {tier.ToString().ToUpperInvariant()}";
            }

            if (fpsLabelText != null)
            {
                fpsLabelText.text = $"TARGET FPS: {s.targetFps}";
            }
        }

        private void HandleMusicChanged(float val)
        {
            AppServices.Audio?.SetMusicVolume(val);
            if (AppServices.Save?.Data?.settings != null)
            {
                AppServices.Save.Data.settings.musicVolume = Mathf.Clamp01(val);
                AppServices.Save.SaveNow();
            }
        }

        private void HandleSfxChanged(float val)
        {
            AppServices.Audio?.SetSfxVolume(val);
            if (AppServices.Save?.Data?.settings != null)
            {
                AppServices.Save.Data.settings.sfxVolume = Mathf.Clamp01(val);
                AppServices.Save.SaveNow();
            }
        }

        private void HandleVibrationChanged(bool enabled)
        {
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            if (AppServices.Save?.Data?.settings != null)
            {
                AppServices.Save.Data.settings.vibrationEnabled = enabled;
                AppServices.Save.SaveNow();
            }
        }

        private void HandleCycleQuality()
        {
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            PlayerSettingsSaveData s = AppServices.Save?.Data?.settings;
            if (s == null)
            {
                return;
            }

            s.qualityLevel = (s.qualityLevel + 1) % 3;
            AppServices.Quality?.ApplyFromSettings(s);
            AppServices.Save.SaveNow();
            UpdateLabels(s);
        }

        private void HandleToggleFps()
        {
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            PlayerSettingsSaveData s = AppServices.Save?.Data?.settings;
            if (s == null)
            {
                return;
            }

            s.targetFps = s.targetFps <= 35 ? 60 : 30;
            AppServices.Quality?.ApplyFromSettings(s);
            AppServices.Save.SaveNow();
            UpdateLabels(s);
        }

        private void HandleRequestReset()
        {
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            if (confirmResetModal != null)
            {
                confirmResetModal.SetActive(true);
            }
        }

        private void HandleCancelReset()
        {
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            if (confirmResetModal != null)
            {
                confirmResetModal.SetActive(false);
            }
        }

        private void HandleConfirmReset()
        {
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            AppServices.Save?.ResetProgress();
            if (confirmResetModal != null)
            {
                confirmResetModal.SetActive(false);
            }

            if (statusMessageText != null)
            {
                statusMessageText.text = "Player progression has been reset to defaults.";
            }

            ProgressWasReset?.Invoke();
        }

        private void HandleBack()
        {
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            BackClicked?.Invoke();
        }

        private static void PolishSliderLayout(Slider slider, Color fillTint)
        {
            if (slider == null)
            {
                return;
            }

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

                slider.handleRect.sizeDelta = new Vector2(44f, 0f);
                Image handleImg = slider.handleRect.GetComponent<Image>();
                if (handleImg != null)
                {
                    handleImg.color = Color.white;
                    handleImg.type = Image.Type.Simple;
                    handleImg.preserveAspect = true;
                }
            }
        }
    }
}
