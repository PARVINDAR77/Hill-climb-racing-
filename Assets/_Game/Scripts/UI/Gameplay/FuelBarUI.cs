using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HillRacing.UI.Gameplay
{
    public sealed class FuelBarUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Image fillImage;
        [SerializeField] private RectTransform fillRect;
        [SerializeField] private TMP_Text lowFuelWarningText;
        [SerializeField] private Color fullColor = new Color(0.20f, 0.96f, 0.36f, 1f);
        [SerializeField] private Color midColor = new Color(1.00f, 0.84f, 0.14f, 1f);
        [SerializeField] private Color lowColor = new Color(1.00f, 0.22f, 0.22f, 1f);
        [SerializeField] [Range(0.1f, 0.45f)] private float lowThreshold = 0.25f;

        private float currentNormalized = 1f;
        private bool isWarningActive;

        public float DisplayedNormalizedFuel => currentNormalized;

        public void SetFuelNormalized(float normalized01)
        {
            currentNormalized = Mathf.Clamp01(normalized01);

            if (fillImage != null)
            {
                if (fillImage.type == Image.Type.Filled)
                {
                    fillImage.fillAmount = currentNormalized;
                }
                else if (fillRect != null)
                {
                    Vector2 anchorMax = fillRect.anchorMax;
                    anchorMax.x = currentNormalized;
                    fillRect.anchorMax = anchorMax;
                }

                fillImage.color = EvaluateFuelColor(currentNormalized);
            }

            isWarningActive = currentNormalized <= lowThreshold;
            if (lowFuelWarningText != null)
            {
                lowFuelWarningText.gameObject.SetActive(isWarningActive);
                if (isWarningActive)
                {
                    lowFuelWarningText.text = currentNormalized <= 0.001f ? "OUT OF FUEL!" : "LOW FUEL!";
                }
            }
        }

        private void Update()
        {
            if (isWarningActive && lowFuelWarningText != null)
            {
                float alpha = 0.45f + (0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 7f)));
                Color c = lowFuelWarningText.color;
                c.a = alpha;
                lowFuelWarningText.color = c;
            }
        }

        private Color EvaluateFuelColor(float t)
        {
            if (t >= 0.5f)
            {
                return Color.Lerp(midColor, fullColor, (t - 0.5f) * 2f);
            }

            return Color.Lerp(lowColor, midColor, t * 2f);
        }
    }
}
