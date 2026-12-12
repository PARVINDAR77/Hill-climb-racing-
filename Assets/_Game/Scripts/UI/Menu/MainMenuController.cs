using System.Collections;
using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.UI.Animation;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HillRacing.UI.Menu
{
    public sealed class MainMenuController : MonoBehaviour
    {
        private static readonly string[] RaceLoadingTips =
        {
            "TIP: Feather Gas & Brake mid-air to stick smooth landings!",
            "TIP: Collect fuel cans before the gauge hits red!",
            "TIP: Upgrade Suspension & Tires for steep hill grip!",
            "TIP: Land front and back flips cleanly for huge coin bonuses!",
            "TIP: Ease off the gas at hill crests to keep both wheels planted!"
        };

        [Header("Catalog Fallback (Direct Scene Play)")]
        [SerializeField] private ContentCatalog fallbackCatalog;

        [Header("Persistent Top Bar")]
        [SerializeField] private TMP_Text totalCoinsText;
        [SerializeField] private UIAnimatorUtility coinCounterAnimator;

        [Header("Home Panel")]
        [SerializeField] private GameObject homePanel;
        [SerializeField] private Image selectedVehiclePreview;
        [SerializeField] private TMP_Text selectedVehicleNameText;
        [SerializeField] private Button selectedVehicleCardButton;
        [SerializeField] private Image selectedStagePreview;
        [SerializeField] private TMP_Text selectedStageNameText;
        [SerializeField] private TMP_Text selectedStageBestText;
        [SerializeField] private TMP_Text selectedStageDifficultyText;
        [SerializeField] private Button selectedStageCardButton;
        [SerializeField] private Button playButton;
        [SerializeField] private Button vehiclesButton;
        [SerializeField] private Button stagesButton;
        [SerializeField] private Button garageButton;
        [SerializeField] private Button settingsButton;

        [Header("Sub-Panels")]
        [SerializeField] private VehicleSelectionUI vehicleSelectionUI;
        [SerializeField] private StageSelectionUI stageSelectionUI;
        [SerializeField] private GarageUI garageUI;
        [SerializeField] private SettingsUI settingsUI;

        [Header("Async Scene Transition Overlay")]
        [SerializeField] private GameObject loadingOverlayRoot;
        [SerializeField] private Image loadingProgressFill;
        [SerializeField] private TMP_Text loadingProgressText;
        [SerializeField] private Image loadingStagePreview;
        [SerializeField] private Image loadingVehiclePreview;
        [SerializeField] private TMP_Text loadingStageTitleText;
        [SerializeField] private TMP_Text loadingTipText;
        [SerializeField] [Range(0.2f, 2.5f)] private float minimumRaceLoadDuration = 1.15f;

        private bool isLoadingGameplay;
        private MenuScreenTab activeTab = MenuScreenTab.Home;
        private Vector3 playButtonBaseScale = Vector3.one;
        private bool playButtonScaleCached;
        private int tipCursor;

        public MenuScreenTab ActiveTab => activeTab;

        private void Awake()
        {
            if (playButton != null)
            {
                playButton.onClick.AddListener(HandlePlayClicked);
                playButtonBaseScale = playButton.transform.localScale;
                playButtonScaleCached = true;
            }

            if (selectedVehicleCardButton != null)
            {
                selectedVehicleCardButton.onClick.AddListener(() => ShowTab(MenuScreenTab.Vehicles));
            }

            if (selectedStageCardButton != null)
            {
                selectedStageCardButton.onClick.AddListener(() => ShowTab(MenuScreenTab.Stages));
            }

            if (vehiclesButton != null)
            {
                vehiclesButton.onClick.AddListener(() => ShowTab(MenuScreenTab.Vehicles));
            }

            if (stagesButton != null)
            {
                stagesButton.onClick.AddListener(() => ShowTab(MenuScreenTab.Stages));
            }

            if (garageButton != null)
            {
                garageButton.onClick.AddListener(() => ShowTab(MenuScreenTab.Garage));
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.AddListener(() => ShowTab(MenuScreenTab.Settings));
            }

            if (vehicleSelectionUI != null)
            {
                vehicleSelectionUI.BackClicked += () => ShowTab(MenuScreenTab.Home);
                vehicleSelectionUI.SelectionChanged += RefreshHeaderAndHome;
            }

            if (stageSelectionUI != null)
            {
                stageSelectionUI.BackClicked += () => ShowTab(MenuScreenTab.Home);
                stageSelectionUI.SelectionChanged += RefreshHeaderAndHome;
            }

            if (garageUI != null)
            {
                garageUI.BackClicked += () => ShowTab(MenuScreenTab.Home);
                garageUI.RaceNowClicked += HandlePlayClicked;
                garageUI.GarageStateChanged += RefreshHeaderAndHome;
            }

            if (settingsUI != null)
            {
                settingsUI.BackClicked += () => ShowTab(MenuScreenTab.Home);
                settingsUI.ProgressWasReset += RefreshHeaderAndHome;
            }

            if (loadingOverlayRoot != null)
            {
                loadingOverlayRoot.SetActive(false);
            }
        }

        private void Start()
        {
            Time.timeScale = 1f;
            AppServices.EnsureProgressionServices(fallbackCatalog);
            AppServices.GameState?.SetState(GameState.MainMenu);
            AppServices.Audio?.SetGameplayPaused(false);
            AppServices.Audio?.PlayMusic("music_menu");

            if (AppServices.Economy != null)
            {
                AppServices.Economy.CoinBalanceChanged += HandleCoinBalanceChanged;
            }

            MenuScreenTab initialTab = AppServices.Session != null
                ? AppServices.Session.ConsumeRequestedMenuTab()
                : MenuScreenTab.Home;

            RefreshHeaderAndHome();
            ShowTab(initialTab);
        }

        private void Update()
        {
            if (playButton != null && playButtonScaleCached && activeTab == MenuScreenTab.Home && !isLoadingGameplay)
            {
                float pulse = 1f + (Mathf.Sin(Time.unscaledTime * 3.6f) * 0.028f);
                playButton.transform.localScale = playButtonBaseScale * pulse;
            }
        }

        private void OnDestroy()
        {
            if (AppServices.Economy != null)
            {
                AppServices.Economy.CoinBalanceChanged -= HandleCoinBalanceChanged;
            }
        }

        public void ShowTab(MenuScreenTab tab)
        {
            activeTab = tab;

            if (homePanel != null)
            {
                homePanel.SetActive(tab == MenuScreenTab.Home);
            }

            if (vehicleSelectionUI != null)
            {
                vehicleSelectionUI.gameObject.SetActive(tab == MenuScreenTab.Vehicles);
                if (tab == MenuScreenTab.Vehicles)
                {
                    vehicleSelectionUI.Refresh();
                }
            }

            if (stageSelectionUI != null)
            {
                stageSelectionUI.gameObject.SetActive(tab == MenuScreenTab.Stages);
                if (tab == MenuScreenTab.Stages)
                {
                    stageSelectionUI.Refresh();
                }
            }

            if (garageUI != null)
            {
                garageUI.gameObject.SetActive(tab == MenuScreenTab.Garage);
                if (tab == MenuScreenTab.Garage)
                {
                    garageUI.Refresh();
                }
            }

            if (settingsUI != null)
            {
                settingsUI.gameObject.SetActive(tab == MenuScreenTab.Settings);
                if (tab == MenuScreenTab.Settings)
                {
                    settingsUI.Refresh();
                }
            }

            RefreshHeaderAndHome();
        }

        public void RefreshHeaderAndHome()
        {
            long coins = AppServices.Economy != null ? AppServices.Economy.CoinBalance : 0L;
            if (totalCoinsText != null)
            {
                totalCoinsText.text = coins.ToString("N0");
            }

            VehicleConfig vehicle = AppServices.VehicleUnlocks?.GetSelectedVehicle();
            if (vehicle != null)
            {
                if (selectedVehiclePreview != null)
                {
                    selectedVehiclePreview.sprite = vehicle.PreviewSprite;
                    selectedVehiclePreview.preserveAspect = true;
                }

                if (selectedVehicleNameText != null)
                {
                    selectedVehicleNameText.text = vehicle.DisplayName;
                }
            }

            StageConfig stage = AppServices.StageUnlocks?.GetSelectedStage();
            if (stage != null)
            {
                if (selectedStagePreview != null)
                {
                    selectedStagePreview.sprite = stage.PreviewSprite;
                }

                if (selectedStageNameText != null)
                {
                    selectedStageNameText.text = stage.DisplayName;
                }

                if (selectedStageDifficultyText != null)
                {
                    selectedStageDifficultyText.text = string.IsNullOrWhiteSpace(stage.DifficultyLabel)
                        ? "CLASSIC"
                        : stage.DifficultyLabel.ToUpperInvariant();
                }

                int best = AppServices.Save != null ? AppServices.Save.GetStageBestDistance(stage.StageId) : 0;
                if (selectedStageBestText != null)
                {
                    selectedStageBestText.text = $"BEST: {best} m";
                }
            }
        }

        public void HandlePlayClicked()
        {
            if (isLoadingGameplay)
            {
                return;
            }

            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            StartCoroutine(LoadGameplayAsyncRoutine());
        }

        private IEnumerator LoadGameplayAsyncRoutine()
        {
            isLoadingGameplay = true;
            string gameplayScene = AppServices.Config != null ? AppServices.Config.GameplaySceneName : "Gameplay";

            PopulateRaceLoadingOverlay();
            if (loadingOverlayRoot != null)
            {
                loadingOverlayRoot.SetActive(true);
            }

            AppServices.GameState?.SetState(GameState.Loading);

            if (AppServices.SceneLoader != null && !AppServices.SceneLoader.CanLoadScene(gameplayScene))
            {
                GameLogger.Error($"Gameplay scene '{gameplayScene}' is not in Build Settings.");
                isLoadingGameplay = false;
                if (loadingOverlayRoot != null)
                {
                    loadingOverlayRoot.SetActive(false);
                }

                yield break;
            }

            AsyncOperation op = SceneManager.LoadSceneAsync(gameplayScene, LoadSceneMode.Single);
            if (op == null)
            {
                isLoadingGameplay = false;
                yield break;
            }

            op.allowSceneActivation = false;
            float displayed = 0f;
            float elapsed = 0f;
            float minDuration = Mathf.Max(0.25f, minimumRaceLoadDuration);

            while (!op.isDone)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;

                float sceneTarget = Mathf.Clamp01(op.progress / 0.9f);
                float timeTarget = Mathf.Clamp01(elapsed / minDuration);
                float combinedTarget = Mathf.Min(sceneTarget, timeTarget);

                displayed = Mathf.MoveTowards(displayed, combinedTarget, dt * 1.85f);

                if (loadingProgressFill != null)
                {
                    loadingProgressFill.fillAmount = displayed;
                }

                if (loadingProgressText != null)
                {
                    loadingProgressText.text = displayed >= 0.98f
                        ? "READY TO RACE! 100%"
                        : $"LOADING TRACK... {Mathf.RoundToInt(displayed * 100f)}%";
                }

                if (loadingVehiclePreview != null)
                {
                    float bounce = Mathf.Abs(Mathf.Sin(elapsed * 8.5f)) * 8f;
                    loadingVehiclePreview.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(elapsed * 5.2f) * 3.5f);
                    loadingVehiclePreview.rectTransform.anchoredPosition = new Vector2(loadingVehiclePreview.rectTransform.anchoredPosition.x, -42f + bounce);
                }

                if (op.progress >= 0.9f && elapsed >= minDuration && displayed >= 0.99f)
                {
                    op.allowSceneActivation = true;
                }

                yield return null;
            }
        }

        private void PopulateRaceLoadingOverlay()
        {
            StageConfig stage = AppServices.StageUnlocks?.GetSelectedStage();
            VehicleConfig vehicle = AppServices.VehicleUnlocks?.GetSelectedVehicle();

            if (loadingStagePreview != null && stage != null && stage.PreviewSprite != null)
            {
                loadingStagePreview.sprite = stage.PreviewSprite;
            }

            if (loadingVehiclePreview != null && vehicle != null && vehicle.PreviewSprite != null)
            {
                loadingVehiclePreview.sprite = vehicle.PreviewSprite;
                loadingVehiclePreview.preserveAspect = true;
            }

            if (loadingStageTitleText != null)
            {
                string stageName = stage != null ? stage.DisplayName.ToUpperInvariant() : "COUNTRYSIDE";
                string vehicleName = vehicle != null ? vehicle.DisplayName.ToUpperInvariant() : "HILL JEEP";
                loadingStageTitleText.text = $"{stageName}  •  {vehicleName}";
            }

            if (loadingTipText != null && RaceLoadingTips.Length > 0)
            {
                loadingTipText.text = RaceLoadingTips[tipCursor % RaceLoadingTips.Length];
                tipCursor++;
            }

            if (loadingProgressFill != null)
            {
                loadingProgressFill.fillAmount = 0f;
            }

            if (loadingProgressText != null)
            {
                loadingProgressText.text = "LOADING TRACK... 0%";
            }
        }

        private void HandleCoinBalanceChanged(long previous, long current)
        {
            if (totalCoinsText != null)
            {
                totalCoinsText.text = current.ToString("N0");
            }

            coinCounterAnimator?.PlayPunch(1.15f, 0.18f);
        }
    }
}
