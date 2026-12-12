using UnityEngine;

namespace HillRacing.UI.Animation
{
    /// <summary>
    /// Lightweight unscaled-time UI scale/alpha punch component for crisp mobile feedback
    /// without external tweening dependencies or coroutine garbage allocations.
    /// </summary>
    public sealed class UIAnimatorUtility : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] [Range(1.02f, 1.4f)] private float defaultPunchScale = 1.14f;
        [SerializeField] [Range(0.08f, 0.5f)] private float defaultPunchDuration = 0.20f;

        private Vector3 baseScale = Vector3.one;
        private float punchElapsed;
        private float punchDuration;
        private float punchAmplitude;
        private bool isPunching;

        private float fadeElapsed;
        private float fadeDuration;
        private float fadeStart;
        private float fadeTarget;
        private bool isFading;

        private void Awake()
        {
            baseScale = transform.localScale;
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
            }
        }

        public void PlayPunch(float scaleMultiplier = -1f, float duration = -1f)
        {
            punchAmplitude = scaleMultiplier > 1f ? scaleMultiplier : defaultPunchScale;
            punchDuration = duration > 0.02f ? duration : defaultPunchDuration;
            punchElapsed = 0f;
            isPunching = true;
        }

        public void PlayFadeIn(float duration = 0.22f)
        {
            if (canvasGroup == null)
            {
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            canvasGroup.alpha = 0f;
            fadeStart = 0f;
            fadeTarget = 1f;
            fadeDuration = Mathf.Max(0.04f, duration);
            fadeElapsed = 0f;
            isFading = true;
            PlayPunch(1.06f, fadeDuration);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (isPunching)
            {
                punchElapsed += dt;
                float t = Mathf.Clamp01(punchElapsed / Mathf.Max(0.02f, punchDuration));
                float wave = Mathf.Sin(t * Mathf.PI);
                float scale = Mathf.Lerp(1f, punchAmplitude, wave);
                transform.localScale = baseScale * scale;
                if (t >= 1f)
                {
                    transform.localScale = baseScale;
                    isPunching = false;
                }
            }

            if (isFading && canvasGroup != null)
            {
                fadeElapsed += dt;
                float t = Mathf.Clamp01(fadeElapsed / Mathf.Max(0.02f, fadeDuration));
                canvasGroup.alpha = Mathf.Lerp(fadeStart, fadeTarget, t);
                if (t >= 1f)
                {
                    canvasGroup.alpha = fadeTarget;
                    isFading = false;
                }
            }
        }
    }
}
