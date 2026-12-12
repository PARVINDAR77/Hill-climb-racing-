using System;
using HillRacing.Configuration;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HillRacing.UI.Loading
{
    public sealed class LoadingScreenController : MonoBehaviour
    {
        private static readonly string[] DotSuffixes = { "", ".", "..", "..." };

        [Header("Root & Branding")]
        [SerializeField] private CanvasGroup rootCanvasGroup;
        [SerializeField] private Image gameLogoImage;
        [SerializeField] private RectTransform gameLogoRectTransform;
        [SerializeField] private CanvasGroup gameLogoCanvasGroup;
        [SerializeField] private TMP_Text loadingStatusText;
        [SerializeField] private TMP_Text versionText;

        [Header("Child Controllers")]
        [SerializeField] private LoadingProgressPresenter progressPresenter;
        [SerializeField] private LoadingTipsController tipsController;
        [SerializeField] private LoadingBackgroundAnimator backgroundAnimator;
        [SerializeField] private LoadingVehicleAnimator vehicleAnimator;

        [Header("Error Panel")]
        [SerializeField] private GameObject errorPanelRoot;
        [SerializeField] private TMP_Text errorMessageText;
        [SerializeField] private Button retryButton;
        [SerializeField] private TMP_Text retryButtonLabel;

        private Action retryCallback;
        private string currentBaseStatusMessage = "Loading";
        private bool animateStatusDots = true;
        private float dotTimer;
        private int dotIndex;

        private bool animateLogoEntrance;
        private float logoEntranceTimer;
        private Vector2 logoBaseAnchoredPosition;
        private bool logoBaseCached;

        public LoadingProgressPresenter ProgressPresenter => progressPresenter;
        public bool IsErrorVisible => errorPanelRoot != null && errorPanelRoot.activeSelf;

        public void ConfigureForTests(
            CanvasGroup rootGroup,
            LoadingProgressPresenter presenter,
            TMP_Text statusText,
            GameObject errorRoot,
            TMP_Text errorText,
            Button retryBtn)
        {
            rootCanvasGroup = rootGroup;
            progressPresenter = presenter;
            loadingStatusText = statusText;
            errorPanelRoot = errorRoot;
            errorMessageText = errorText;
            retryButton = retryBtn;
        }

        private void Awake()
        {
            if (rootCanvasGroup == null)
            {
                rootCanvasGroup = GetComponent<CanvasGroup>();
            }

            if (gameLogoRectTransform != null)
            {
                logoBaseAnchoredPosition = gameLogoRectTransform.anchoredPosition;
                logoBaseCached = true;
            }

            if (retryButton != null)
            {
                retryButton.onClick.AddListener(HandleRetryClicked);
            }
        }

        private void OnDestroy()
        {
            if (retryButton != null)
            {
                retryButton.onClick.RemoveListener(HandleRetryClicked);
            }
        }

        public void Initialize(LoadingScreenConfig config, Action onRetryRequested)
        {
            retryCallback = onRetryRequested;

            if (config != null)
            {
                if (gameLogoImage != null && config.GameLogo != null)
                {
                    gameLogoImage.sprite = config.GameLogo;
                    gameLogoImage.preserveAspect = true;
                }

                if (retryButtonLabel != null && !string.IsNullOrWhiteSpace(config.RetryButtonLabel))
                {
                    retryButtonLabel.text = config.RetryButtonLabel;
                }
            }

            if (versionText != null)
            {
                versionText.text = "v" + Application.version;
            }

            progressPresenter?.Initialize(config);
            tipsController?.Initialize(config);
            backgroundAnimator?.Configure(config);
            vehicleAnimator?.Configure(config);

            HideError();
        }

        public void Show()
        {
            gameObject.SetActive(true);

            if (rootCanvasGroup != null)
            {
                rootCanvasGroup.alpha = 1f;
                rootCanvasGroup.blocksRaycasts = true;
                rootCanvasGroup.interactable = true;
            }

            backgroundAnimator?.SetAnimating(true);
            vehicleAnimator?.SetAnimating(true);

            StartLogoEntrance();
        }

        public void HideImmediate()
        {
            backgroundAnimator?.SetAnimating(false);
            vehicleAnimator?.SetAnimating(false);
            tipsController?.StopTips();
            animateLogoEntrance = false;

            if (rootCanvasGroup != null)
            {
                rootCanvasGroup.alpha = 0f;
                rootCanvasGroup.blocksRaycasts = false;
                rootCanvasGroup.interactable = false;
            }

            gameObject.SetActive(false);
        }

        public void SetStatusMessage(string message, bool animateDots)
        {
            currentBaseStatusMessage = message ?? string.Empty;
            animateStatusDots = animateDots;
            dotTimer = 0f;
            dotIndex = 0;

            if (loadingStatusText != null)
            {
                loadingStatusText.text = currentBaseStatusMessage;
            }
        }

        public void ReportProgress(
            float appInitFraction,
            float servicesFraction,
            float normalizedSceneFraction,
            float finalizationFraction,
            bool allWorkComplete)
        {
            progressPresenter?.ReportStageProgress(
                appInitFraction,
                servicesFraction,
                normalizedSceneFraction,
                finalizationFraction,
                allWorkComplete);
        }

        public void TickProgress(float unscaledDeltaTime)
        {
            progressPresenter?.Tick(unscaledDeltaTime);
        }

        public void ShowError(string playerFacingMessage, bool allowRetry)
        {
            gameObject.SetActive(true);
            if (rootCanvasGroup != null)
            {
                rootCanvasGroup.alpha = 1f;
                rootCanvasGroup.blocksRaycasts = true;
                rootCanvasGroup.interactable = true;
            }

            backgroundAnimator?.SetAnimating(false);
            vehicleAnimator?.SetAnimating(false);
            tipsController?.StopTips();
            animateStatusDots = false;

            if (errorPanelRoot != null)
            {
                errorPanelRoot.SetActive(true);
            }

            if (errorMessageText != null)
            {
                errorMessageText.text = string.IsNullOrWhiteSpace(playerFacingMessage)
                    ? "Unable to start the game. Please try again."
                    : playerFacingMessage;
            }

            if (retryButton != null)
            {
                retryButton.gameObject.SetActive(allowRetry);
                retryButton.interactable = allowRetry;
            }
        }

        public void HideError()
        {
            if (errorPanelRoot != null)
            {
                errorPanelRoot.SetActive(false);
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f)
            {
                return;
            }

            TickStatusDots(dt);
            TickLogoEntrance(dt);
        }

        private void StartLogoEntrance()
        {
            if (gameLogoRectTransform == null)
            {
                return;
            }

            if (!logoBaseCached)
            {
                logoBaseAnchoredPosition = gameLogoRectTransform.anchoredPosition;
                logoBaseCached = true;
            }

            animateLogoEntrance = true;
            logoEntranceTimer = 0f;
            gameLogoRectTransform.localScale = new Vector3(0.86f, 0.86f, 1f);
            gameLogoRectTransform.anchoredPosition = new Vector2(logoBaseAnchoredPosition.x, logoBaseAnchoredPosition.y + 18f);

            if (gameLogoCanvasGroup != null)
            {
                gameLogoCanvasGroup.alpha = 0f;
            }
        }

        private void TickLogoEntrance(float dt)
        {
            if (!animateLogoEntrance || gameLogoRectTransform == null)
            {
                return;
            }

            const float duration = 0.5f;
            logoEntranceTimer += dt;
            float t = Mathf.Clamp01(logoEntranceTimer / duration);
            float easeOut = 1f - ((1f - t) * (1f - t) * (1f - t));

            float scale = Mathf.Lerp(0.86f, 1f, easeOut);
            gameLogoRectTransform.localScale = new Vector3(scale, scale, 1f);
            gameLogoRectTransform.anchoredPosition = new Vector2(
                logoBaseAnchoredPosition.x,
                Mathf.Lerp(logoBaseAnchoredPosition.y + 18f, logoBaseAnchoredPosition.y, easeOut));

            if (gameLogoCanvasGroup != null)
            {
                gameLogoCanvasGroup.alpha = easeOut;
            }

            if (t >= 1f)
            {
                animateLogoEntrance = false;
            }
        }

        private void TickStatusDots(float dt)
        {
            if (!animateStatusDots || loadingStatusText == null)
            {
                return;
            }

            dotTimer += dt;
            if (dotTimer < 0.35f)
            {
                return;
            }

            dotTimer = 0f;
            dotIndex = (dotIndex + 1) % DotSuffixes.Length;
            loadingStatusText.text = currentBaseStatusMessage + DotSuffixes[dotIndex];
        }

        private void HandleRetryClicked()
        {
            retryCallback?.Invoke();
        }
    }
}
