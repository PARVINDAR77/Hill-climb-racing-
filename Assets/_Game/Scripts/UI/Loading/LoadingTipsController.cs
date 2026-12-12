using HillRacing.Configuration;
using TMPro;
using UnityEngine;

namespace HillRacing.UI.Loading
{
    public sealed class LoadingTipsController : MonoBehaviour
    {
        [SerializeField] private TMP_Text tipText;
        [SerializeField] private CanvasGroup tipCanvasGroup;

        private GameplayTipEntry[] tips;
        private float displayDuration = 3.5f;
        private float fadeDuration = 0.25f;
        private int currentIndex;
        private float timer;
        private bool isActive;
        private bool isFadingOut;

        public string CurrentTipKey =>
            tips != null && currentIndex >= 0 && currentIndex < tips.Length
                ? tips[currentIndex].localizationKey
                : string.Empty;

        public void ConfigureForTests(TMP_Text textComponent, CanvasGroup canvasGroup)
        {
            tipText = textComponent;
            tipCanvasGroup = canvasGroup;
        }

        public void Initialize(LoadingScreenConfig config)
        {
            if (config == null || config.GameplayTips == null || config.GameplayTips.Length == 0)
            {
                tips = null;
                isActive = false;
                if (tipText != null)
                {
                    tipText.text = string.Empty;
                }

                return;
            }

            tips = config.GameplayTips;
            displayDuration = Mathf.Max(0.5f, config.TipDisplayDuration);
            fadeDuration = Mathf.Clamp(config.TipFadeDuration, 0.05f, displayDuration * 0.4f);
            currentIndex = 0;
            timer = 0f;
            isFadingOut = false;
            isActive = true;

            ApplyCurrentTipText();
            SetAlpha(1f);
        }

        public void StopTips()
        {
            isActive = false;
        }

        private void Update()
        {
            if (!isActive || tips == null || tips.Length <= 1)
            {
                return;
            }

            timer += Time.unscaledDeltaTime;

            if (!isFadingOut)
            {
                if (timer >= displayDuration)
                {
                    isFadingOut = true;
                    timer = 0f;
                }
            }
            else
            {
                float halfFade = fadeDuration;
                if (timer < halfFade)
                {
                    SetAlpha(1f - Mathf.Clamp01(timer / halfFade));
                }
                else if (timer < halfFade * 2f)
                {
                    if (tipCanvasGroup != null && tipCanvasGroup.alpha <= 0.02f)
                    {
                        AdvanceTip();
                    }

                    float fadeInT = (timer - halfFade) / halfFade;
                    SetAlpha(Mathf.Clamp01(fadeInT));
                }
                else
                {
                    SetAlpha(1f);
                    isFadingOut = false;
                    timer = 0f;
                }
            }
        }

        private void AdvanceTip()
        {
            if (tips == null || tips.Length == 0)
            {
                return;
            }

            int nextIndex = (currentIndex + 1) % tips.Length;
            if (nextIndex == currentIndex)
            {
                return;
            }

            currentIndex = nextIndex;
            ApplyCurrentTipText();
        }

        private void ApplyCurrentTipText()
        {
            if (tipText == null || tips == null || currentIndex < 0 || currentIndex >= tips.Length)
            {
                return;
            }

            tipText.text = tips[currentIndex].defaultText ?? string.Empty;
        }

        private void SetAlpha(float alpha)
        {
            if (tipCanvasGroup != null)
            {
                tipCanvasGroup.alpha = alpha;
            }
            else if (tipText != null)
            {
                Color c = tipText.color;
                c.a = alpha;
                tipText.color = c;
            }
        }
    }
}
