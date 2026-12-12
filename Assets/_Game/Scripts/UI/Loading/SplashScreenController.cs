using System;
using System.Collections;
using HillRacing.Configuration;
using UnityEngine;
using UnityEngine.UI;

namespace HillRacing.UI.Loading
{
    public sealed class SplashScreenController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup rootCanvasGroup;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image studioLogoImage;
        [SerializeField] private RectTransform studioLogoRectTransform;

        public bool IsPlaying { get; private set; }
        public bool HasCompleted { get; private set; }

        public event Action SplashCompleted;

        public void ConfigureForTests(CanvasGroup canvasGroup, Image bgImage, Image logoImage, RectTransform logoRect)
        {
            rootCanvasGroup = canvasGroup;
            backgroundImage = bgImage;
            studioLogoImage = logoImage;
            studioLogoRectTransform = logoRect;
        }

        private void Awake()
        {
            if (rootCanvasGroup == null)
            {
                rootCanvasGroup = GetComponent<CanvasGroup>();
            }
        }

        public void HideImmediate()
        {
            IsPlaying = false;
            if (rootCanvasGroup != null)
            {
                rootCanvasGroup.alpha = 0f;
                rootCanvasGroup.blocksRaycasts = false;
                rootCanvasGroup.interactable = false;
            }

            gameObject.SetActive(false);
        }

        public IEnumerator PlaySplashRoutine(LoadingScreenConfig config, AudioSource audioSource = null)
        {
            HasCompleted = false;
            IsPlaying = true;
            gameObject.SetActive(true);

            ApplyBranding(config);

            float fadeIn = config != null ? config.SplashFadeInDuration : 0.4f;
            float visible = config != null ? config.SplashVisibleDuration : 0.8f;
            float fadeOut = config != null ? config.SplashFadeOutDuration : 0.4f;
            float startScale = config != null ? config.SplashStartScale : 0.92f;
            float endScale = config != null ? config.SplashEndScale : 1.02f;
            float totalDuration = Mathf.Max(0.001f, fadeIn + visible + fadeOut);

            if (rootCanvasGroup != null)
            {
                rootCanvasGroup.alpha = 0f;
                rootCanvasGroup.blocksRaycasts = true;
                rootCanvasGroup.interactable = false;
            }

            SetLogoScale(startScale);

            if (audioSource != null && config != null && config.StudioLogoAudioClip != null)
            {
                audioSource.PlayOneShot(config.StudioLogoAudioClip, config.StartupAudioVolume);
            }

            float totalElapsed = 0f;

            // Fade In
            if (fadeIn > 0.001f)
            {
                float elapsed = 0f;
                while (elapsed < fadeIn)
                {
                    float dt = Time.unscaledDeltaTime;
                    elapsed += dt;
                    totalElapsed += dt;
                    float t = Mathf.Clamp01(elapsed / fadeIn);
                    float smooth = t * t * (3f - (2f * t));
                    if (rootCanvasGroup != null)
                    {
                        rootCanvasGroup.alpha = smooth;
                    }

                    SetLogoScale(Mathf.Lerp(startScale, endScale, Mathf.Clamp01(totalElapsed / totalDuration)));
                    yield return null;
                }
            }

            if (rootCanvasGroup != null)
            {
                rootCanvasGroup.alpha = 1f;
            }

            // Hold visible
            if (visible > 0.001f)
            {
                float elapsed = 0f;
                while (elapsed < visible)
                {
                    float dt = Time.unscaledDeltaTime;
                    elapsed += dt;
                    totalElapsed += dt;
                    SetLogoScale(Mathf.Lerp(startScale, endScale, Mathf.Clamp01(totalElapsed / totalDuration)));
                    yield return null;
                }
            }

            // Fade Out
            if (fadeOut > 0.001f)
            {
                float elapsed = 0f;
                while (elapsed < fadeOut)
                {
                    float dt = Time.unscaledDeltaTime;
                    elapsed += dt;
                    totalElapsed += dt;
                    float t = Mathf.Clamp01(elapsed / fadeOut);
                    float smooth = t * t * (3f - (2f * t));
                    if (rootCanvasGroup != null)
                    {
                        rootCanvasGroup.alpha = 1f - smooth;
                    }

                    SetLogoScale(Mathf.Lerp(startScale, endScale, Mathf.Clamp01(totalElapsed / totalDuration)));
                    yield return null;
                }
            }

            HideImmediate();
            HasCompleted = true;
            SplashCompleted?.Invoke();
        }

        private void ApplyBranding(LoadingScreenConfig config)
        {
            if (config == null)
            {
                return;
            }

            if (backgroundImage != null)
            {
                backgroundImage.color = config.SplashBackgroundColor;
            }

            if (studioLogoImage != null && config.StudioLogo != null)
            {
                studioLogoImage.sprite = config.StudioLogo;
                studioLogoImage.preserveAspect = true;
            }
        }

        private void SetLogoScale(float uniformScale)
        {
            if (studioLogoRectTransform != null)
            {
                studioLogoRectTransform.localScale = new Vector3(uniformScale, uniformScale, 1f);
            }
        }
    }
}
