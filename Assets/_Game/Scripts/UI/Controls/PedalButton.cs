using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HillRacing.UI.Controls
{
    public sealed class PedalButton : MonoBehaviour,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerExitHandler,
        ICancelHandler
    {
        private const int NoPointer = int.MinValue;

        [Header("Visual Feedback")]
        [SerializeField] private Image targetImage;
        [SerializeField] private Sprite normalSprite;
        [SerializeField] private Sprite pressedSprite;
        [SerializeField] private RectTransform visualTransform;
        [SerializeField] [Range(0.85f, 1f)] private float pressedScale = 0.94f;
        [SerializeField] [Range(0.70f, 0.96f)] private float pressedScaleY = 0.80f;
        [SerializeField] [Range(0f, 36f)] private float pressedOffsetY = 16f;
        [SerializeField] [Range(6f, 40f)] private float animationSpeed = 26f;
        [SerializeField] private Color pressedTint = new Color(0.86f, 0.88f, 0.90f, 1f);
        [SerializeField] private bool releaseOnPointerExit = false;

        private int activePointerId = NoPointer;
        private bool externalVisualPressed;
        private Vector3 normalScale = Vector3.one;
        private Vector2 normalAnchoredPosition;
        private Color normalColor = Color.white;
        private bool transformCached;
        private float currentPressBlend;

        public bool IsPressed => activePointerId != NoPointer;
        public bool IsVisuallyPressed => IsPressed || externalVisualPressed;
        public float Value => IsPressed ? 1f : 0f;

        public void ConfigureForTests(Image image, Sprite normal, Sprite pressed)
        {
            targetImage = image;
            normalSprite = normal;
            pressedSprite = pressed;
            if (targetImage != null)
            {
                normalColor = targetImage.color;
            }

            ApplyVisualState(IsVisuallyPressed, immediate: true);
        }

        /// <summary>
        /// Mirrors external driving input (e.g., keyboard D/A or Arrow keys) onto the pedal's
        /// visual push-down animation without modifying touch/pointer press state.
        /// </summary>
        public void SetExternalVisualPressed(bool pressed)
        {
            if (externalVisualPressed == pressed)
            {
                return;
            }

            externalVisualPressed = pressed;
            ApplySpriteState(IsVisuallyPressed);
        }

        private void Awake()
        {
            if (targetImage == null)
            {
                targetImage = GetComponent<Image>();
            }

            if (visualTransform == null)
            {
                visualTransform = GetComponent<RectTransform>();
            }

            CacheBaseTransform();
            ApplyVisualState(IsVisuallyPressed, immediate: true);
        }

        private void Update()
        {
            float targetBlend = IsVisuallyPressed ? 1f : 0f;
            if (Mathf.Abs(currentPressBlend - targetBlend) <= 0.001f)
            {
                return;
            }

            float step = Mathf.Clamp01(Time.unscaledDeltaTime * animationSpeed);
            currentPressBlend = Mathf.MoveTowards(currentPressBlend, targetBlend, Mathf.Max(step, 0.12f));
            ApplyTransformAndTint(currentPressBlend);
        }

        private void OnDisable()
        {
            externalVisualPressed = false;
            ForceRelease();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                externalVisualPressed = false;
                ForceRelease();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                externalVisualPressed = false;
                ForceRelease();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData == null || activePointerId != NoPointer)
            {
                return;
            }

            activePointerId = eventData.pointerId;
            ApplyVisualState(IsVisuallyPressed, immediate: false);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData == null || eventData.pointerId != activePointerId)
            {
                return;
            }

            ForceRelease();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!releaseOnPointerExit || eventData == null || eventData.pointerId != activePointerId)
            {
                return;
            }

            ForceRelease();
        }

        public void OnCancel(BaseEventData eventData)
        {
            ForceRelease();
        }

        public void ForceRelease()
        {
            activePointerId = NoPointer;
            ApplyVisualState(IsVisuallyPressed, immediate: !isActiveAndEnabled);
        }

        private void CacheBaseTransform()
        {
            if (transformCached)
            {
                return;
            }

            if (visualTransform != null)
            {
                normalScale = visualTransform.localScale;
                normalAnchoredPosition = visualTransform.anchoredPosition;
            }

            if (targetImage != null)
            {
                normalColor = targetImage.color;
            }

            transformCached = true;
        }

        private void ApplyVisualState(bool pressed, bool immediate)
        {
            CacheBaseTransform();
            ApplySpriteState(pressed);

            if (immediate)
            {
                currentPressBlend = pressed ? 1f : 0f;
                ApplyTransformAndTint(currentPressBlend);
            }
            else
            {
                // Immediate tactile kick on first frame of press/release, then smooth settle in Update().
                currentPressBlend = pressed ? Mathf.Max(currentPressBlend, 0.55f) : Mathf.Min(currentPressBlend, 0.45f);
                ApplyTransformAndTint(currentPressBlend);
            }
        }

        private void ApplySpriteState(bool pressed)
        {
            if (targetImage != null)
            {
                Sprite target = pressed && pressedSprite != null ? pressedSprite : normalSprite;
                if (target != null)
                {
                    targetImage.sprite = target;
                }
            }
        }

        private void ApplyTransformAndTint(float blend)
        {
            if (visualTransform != null)
            {
                float sx = Mathf.Lerp(1f, pressedScale, blend);
                float sy = Mathf.Lerp(1f, pressedScaleY, blend);
                visualTransform.localScale = new Vector3(normalScale.x * sx, normalScale.y * sy, normalScale.z);
                visualTransform.anchoredPosition = normalAnchoredPosition + new Vector2(0f, -pressedOffsetY * blend);
            }

            if (targetImage != null)
            {
                Color targetPressed = new Color(
                    normalColor.r * pressedTint.r,
                    normalColor.g * pressedTint.g,
                    normalColor.b * pressedTint.b,
                    Mathf.Max(normalColor.a, pressedTint.a));
                targetImage.color = Color.Lerp(normalColor, targetPressed, blend);
            }
        }
    }
}
