using HillRacing.UI.Animation;
using TMPro;
using UnityEngine;

namespace HillRacing.UI.Gameplay
{
    public sealed class StuntToastUI : MonoBehaviour
    {
        [SerializeField] private GameObject toastRoot;
        [SerializeField] private TMP_Text toastText;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private UIAnimatorUtility punchAnimator;
        [SerializeField] [Range(0.6f, 3.0f)] private float displayDuration = 1.65f;

        private float remainingTimer;
        private int lastToastFrame = -1;

        private void Awake()
        {
            HideImmediate();
        }

        public void ShowToast(string message, Color color)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            if (toastRoot != null)
            {
                toastRoot.SetActive(true);
            }

            if (toastText != null)
            {
                // Stack multiple stunts committed on the same landing frame (e.g., Back Flip + Air Time).
                if (lastToastFrame == Time.frameCount && !string.IsNullOrWhiteSpace(toastText.text))
                {
                    if (!toastText.text.Contains(message))
                    {
                        toastText.text = toastText.text + "\n" + message;
                    }
                }
                else
                {
                    toastText.text = message;
                    toastText.color = color;
                }
            }

            lastToastFrame = Time.frameCount;

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
            }

            remainingTimer = displayDuration;
            punchAnimator?.PlayPunch(1.20f, 0.24f);
        }

        public void ShowToastIfIdle(string message, Color color)
        {
            if (remainingTimer > 0.35f)
            {
                return;
            }

            ShowToast(message, color);
        }

        public void HideImmediate()
        {
            remainingTimer = 0f;
            lastToastFrame = -1;
            if (toastRoot != null)
            {
                toastRoot.SetActive(false);
            }
        }

        private void Update()
        {
            if (remainingTimer <= 0f)
            {
                return;
            }

            remainingTimer -= Time.unscaledDeltaTime;
            if (canvasGroup != null && remainingTimer < 0.35f)
            {
                canvasGroup.alpha = Mathf.Clamp01(remainingTimer / 0.35f);
            }

            if (remainingTimer <= 0f)
            {
                HideImmediate();
            }
        }
    }
}
