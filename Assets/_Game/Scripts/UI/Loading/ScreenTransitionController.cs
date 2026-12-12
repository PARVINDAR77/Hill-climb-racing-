using System.Collections;
using UnityEngine;

namespace HillRacing.UI.Loading
{
    public sealed class ScreenTransitionController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup overlayCanvasGroup;

        public bool IsTransitioning { get; private set; }
        public float CurrentAlpha => overlayCanvasGroup != null ? overlayCanvasGroup.alpha : 0f;

        public void ConfigureForTests(CanvasGroup canvasGroup)
        {
            overlayCanvasGroup = canvasGroup;
        }

        private void Awake()
        {
            if (overlayCanvasGroup == null)
            {
                overlayCanvasGroup = GetComponent<CanvasGroup>();
            }
        }

        public void SetImmediate(float alpha, bool blockInput)
        {
            if (overlayCanvasGroup == null)
            {
                return;
            }

            float clamped = Mathf.Clamp01(alpha);
            overlayCanvasGroup.alpha = clamped;
            overlayCanvasGroup.blocksRaycasts = blockInput || clamped > 0.01f;
            overlayCanvasGroup.interactable = false;
            gameObject.SetActive(clamped > 0.001f || blockInput);
        }

        public IEnumerator FadeToBlack(float duration)
        {
            yield return FadeRoutine(1f, duration, blockInputAfter: true);
        }

        public IEnumerator FadeFromBlack(float duration)
        {
            yield return FadeRoutine(0f, duration, blockInputAfter: false);
        }

        private IEnumerator FadeRoutine(float targetAlpha, float duration, bool blockInputAfter)
        {
            if (overlayCanvasGroup == null)
            {
                yield break;
            }

            IsTransitioning = true;
            gameObject.SetActive(true);
            overlayCanvasGroup.blocksRaycasts = true;
            overlayCanvasGroup.interactable = false;

            float startAlpha = overlayCanvasGroup.alpha;
            if (duration <= 0.001f)
            {
                overlayCanvasGroup.alpha = targetAlpha;
            }
            else
            {
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    float smooth = t * t * (3f - (2f * t));
                    overlayCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, smooth);
                    yield return null;
                }

                overlayCanvasGroup.alpha = targetAlpha;
            }

            overlayCanvasGroup.blocksRaycasts = blockInputAfter;
            if (!blockInputAfter && targetAlpha <= 0.001f)
            {
                gameObject.SetActive(false);
            }

            IsTransitioning = false;
        }
    }
}
