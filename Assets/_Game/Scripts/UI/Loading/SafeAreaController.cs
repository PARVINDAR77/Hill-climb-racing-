using UnityEngine;

namespace HillRacing.UI.Loading
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaController : MonoBehaviour
    {
        private RectTransform panelRectTransform;
        private Rect lastSafeArea = Rect.zero;
        private int lastScreenWidth = -1;
        private int lastScreenHeight = -1;
        private ScreenOrientation lastOrientation = ScreenOrientation.AutoRotation;

        private void Awake()
        {
            panelRectTransform = GetComponent<RectTransform>();
            ApplySafeAreaIfChanged(force: true);
        }

        private void OnEnable()
        {
            if (panelRectTransform == null)
            {
                panelRectTransform = GetComponent<RectTransform>();
            }

            ApplySafeAreaIfChanged(force: true);
        }

        private void OnRectTransformDimensionsChange()
        {
            ApplySafeAreaIfChanged(force: false);
        }

        private void Update()
        {
            ApplySafeAreaIfChanged(force: false);
        }

        public void ApplySafeAreaIfChanged(bool force)
        {
            if (panelRectTransform == null)
            {
                return;
            }

            int width = Screen.width;
            int height = Screen.height;
            if (width <= 0 || height <= 0)
            {
                return;
            }

            Rect safeArea = Screen.safeArea;
            ScreenOrientation orientation = Screen.orientation;

            if (!force &&
                safeArea == lastSafeArea &&
                width == lastScreenWidth &&
                height == lastScreenHeight &&
                orientation == lastOrientation)
            {
                return;
            }

            lastSafeArea = safeArea;
            lastScreenWidth = width;
            lastScreenHeight = height;
            lastOrientation = orientation;

            Vector2 anchorMin = new Vector2(
                Mathf.Clamp01(safeArea.x / width),
                Mathf.Clamp01(safeArea.y / height));

            Vector2 anchorMax = new Vector2(
                Mathf.Clamp01((safeArea.x + safeArea.width) / width),
                Mathf.Clamp01((safeArea.y + safeArea.height) / height));

            panelRectTransform.anchorMin = anchorMin;
            panelRectTransform.anchorMax = anchorMax;
            panelRectTransform.offsetMin = Vector2.zero;
            panelRectTransform.offsetMax = Vector2.zero;
        }
    }
}
