using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace HillRacing.UI.Gameplay
{
    public sealed class GameplayHUD : MonoBehaviour
    {
        [Header("Controller Binding")]
        [SerializeField] private GameplayController gameplayController;

        [Header("HUD Widgets")]
        [SerializeField] private FuelBarUI fuelBarUI;
        [SerializeField] private CoinCounterUI coinCounterUI;
        [SerializeField] private DistanceDisplayUI distanceDisplayUI;
        [SerializeField] private StuntToastUI stuntToastUI;
        [SerializeField] private VehicleDashboardGaugesUI dashboardGauges;
        [SerializeField] private Button pauseButton;

        [Header("Modal Panels")]
        [SerializeField] private PauseMenuController pauseMenu;
        [SerializeField] private GameOverUI gameOverUI;

        private void Awake()
        {
            if (pauseButton != null)
            {
                pauseButton.onClick.AddListener(HandlePauseButton);
            }

            if (pauseMenu != null)
            {
                pauseMenu.ResumeClicked += HandleResume;
                pauseMenu.RestartClicked += HandleRestart;
                pauseMenu.MainMenuClicked += HandleMainMenu;
            }

            if (gameOverUI != null)
            {
                gameOverUI.RetryClicked += HandleRestart;
                gameOverUI.GarageClicked += HandleOpenGarage;
                gameOverUI.MainMenuClicked += HandleMainMenu;
            }
        }

        private void OnEnable()
        {
            BindGameplayController();
        }

        private void OnDisable()
        {
            UnbindGameplayController();
        }

        public void Bind(GameplayController controller)
        {
            UnbindGameplayController();
            gameplayController = controller;
            BindGameplayController();
        }

        private void BindGameplayController()
        {
            if (gameplayController == null)
            {
                return;
            }

            gameplayController.RunStarted += HandleRunStarted;
            gameplayController.RunStateChanged += HandleRunStateChanged;
            gameplayController.FuelChanged += HandleFuelChanged;
            gameplayController.LowFuelWarning += HandleLowFuelWarning;
            gameplayController.RunCoinsChanged += HandleRunCoinsChanged;
            gameplayController.DistanceUpdated += HandleDistanceUpdated;
            gameplayController.NewBestDistanceReached += HandleNewBestDistance;
            gameplayController.StuntAwarded += HandleStuntAwarded;
            gameplayController.MidAirFlipCompleted += HandleMidAirFlipCompleted;
            gameplayController.DifficultyZoneEntered += HandleDifficultyZoneEntered;
            gameplayController.GameOverPresented += HandleGameOverPresented;
            dashboardGauges?.Bind(gameplayController);

            if (gameplayController.CurrentRunStats != null)
            {
                HandleRunStarted(gameplayController.CurrentRunStats);
            }
        }

        private void UnbindGameplayController()
        {
            if (gameplayController == null)
            {
                return;
            }

            gameplayController.RunStarted -= HandleRunStarted;
            gameplayController.RunStateChanged -= HandleRunStateChanged;
            gameplayController.FuelChanged -= HandleFuelChanged;
            gameplayController.LowFuelWarning -= HandleLowFuelWarning;
            gameplayController.RunCoinsChanged -= HandleRunCoinsChanged;
            gameplayController.DistanceUpdated -= HandleDistanceUpdated;
            gameplayController.NewBestDistanceReached -= HandleNewBestDistance;
            gameplayController.StuntAwarded -= HandleStuntAwarded;
            gameplayController.MidAirFlipCompleted -= HandleMidAirFlipCompleted;
            gameplayController.DifficultyZoneEntered -= HandleDifficultyZoneEntered;
            gameplayController.GameOverPresented -= HandleGameOverPresented;
        }

        private void HandleRunStarted(RunStatistics stats)
        {
            pauseMenu?.Hide();
            gameOverUI?.Hide();
            stuntToastUI?.HideImmediate();
            SetDrivingHudVisible(true);
            fuelBarUI?.SetFuelNormalized(1f);
            coinCounterUI?.SetCoins(stats != null ? stats.LiveRunCoins : 0L, animatePunch: false);
            distanceDisplayUI?.ResetDisplay(stats != null ? stats.PreviousStageBestMeters : 0);
        }

        private void HandleRunStateChanged(GameplayRunState prev, GameplayRunState next)
        {
            if (next == GameplayRunState.Paused)
            {
                SetDrivingHudVisible(false);
                pauseMenu?.Show();
            }
            else if (prev == GameplayRunState.Paused)
            {
                pauseMenu?.Hide();
            }

            if (next == GameplayRunState.Crashing || next == GameplayRunState.GameOver || next == GameplayRunState.Results)
            {
                stuntToastUI?.HideImmediate();
                SetDrivingHudVisible(false);
            }
            else if (next == GameplayRunState.Playing || next == GameplayRunState.OutOfFuel)
            {
                SetDrivingHudVisible(true);
            }

            if (next == GameplayRunState.OutOfFuel && prev == GameplayRunState.Playing)
            {
                stuntToastUI?.ShowToast("OUT OF FUEL! COASTING...", new Color(1.0f, 0.45f, 0.18f, 1f));
            }
            else if (next == GameplayRunState.Playing && prev == GameplayRunState.OutOfFuel)
            {
                stuntToastUI?.ShowToast("FUEL RECOVERED!", new Color(0.32f, 0.96f, 0.45f, 1f));
            }
        }

        private void SetDrivingHudVisible(bool visible)
        {
            if (fuelBarUI != null)
            {
                fuelBarUI.gameObject.SetActive(visible);
            }

            if (coinCounterUI != null)
            {
                coinCounterUI.gameObject.SetActive(visible);
            }

            if (distanceDisplayUI != null)
            {
                distanceDisplayUI.gameObject.SetActive(visible);
            }

            if (dashboardGauges != null)
            {
                dashboardGauges.gameObject.SetActive(visible);
            }

            if (pauseButton != null)
            {
                pauseButton.gameObject.SetActive(visible);
            }

            gameplayController?.InputRouter?.SetTouchPedalsVisible(visible);
        }

        private void HandleFuelChanged(float current, float normalized)
        {
            fuelBarUI?.SetFuelNormalized(normalized);
        }

        private void HandleLowFuelWarning()
        {
            stuntToastUI?.ShowToast("LOW FUEL!", new Color(1.0f, 0.32f, 0.22f, 1f));
        }

        private void HandleRunCoinsChanged(long coins)
        {
            coinCounterUI?.SetCoins(coins, animatePunch: true);
        }

        private void HandleDistanceUpdated(int currentMeters, int maxMeters, bool isNewBest)
        {
            int best = gameplayController != null && gameplayController.CurrentRunStats != null
                ? gameplayController.CurrentRunStats.EffectiveStageBestMeters
                : maxMeters;
            distanceDisplayUI?.UpdateDistance(currentMeters, best, isNewBest);
        }

        private void HandleNewBestDistance(int meters)
        {
            stuntToastUI?.ShowToast($"NEW RECORD: {meters} m!", new Color(0.32f, 0.96f, 0.45f, 1f));
        }

        private void HandleStuntAwarded(StuntAward award)
        {
            stuntToastUI?.ShowToast(award.Label, new Color(1.0f, 0.88f, 0.22f, 1f));
        }

        private void HandleMidAirFlipCompleted(StuntType type, int flipCount)
        {
            string flipName = type == StuntType.BackFlip ? "BACK FLIP" : "FRONT FLIP";
            string prefix = flipCount >= 2 ? $"{flipCount}x " : string.Empty;
            stuntToastUI?.ShowToast($"{prefix}{flipName}! LAND IT!", new Color(0.35f, 0.95f, 1.0f, 1f));
        }

        private void HandleDifficultyZoneEntered(string zoneLabel, Color color)
        {
            stuntToastUI?.ShowToastIfIdle(zoneLabel, color);
        }

        private void HandleGameOverPresented(RunStatistics stats)
        {
            pauseMenu?.Hide();
            SetDrivingHudVisible(false);

            Texture2D snapshot = gameplayController != null ? gameplayController.LastCrashSnapshot : null;
            string stageName = gameplayController != null && gameplayController.ActiveStage != null
                ? gameplayController.ActiveStage.DisplayName
                : null;
            string vehicleName = gameplayController != null && gameplayController.ActiveVehicleConfig != null
                ? gameplayController.ActiveVehicleConfig.DisplayName
                : null;

            gameOverUI?.Show(stats, snapshot, stageName, vehicleName);
        }

        private void HandlePauseButton()
        {
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress);
            gameplayController?.TogglePause();
        }

        private void HandleResume()
        {
            gameplayController?.ResumeRun();
        }

        private void HandleRestart()
        {
            pauseMenu?.Hide();
            gameOverUI?.Hide();
            gameplayController?.RestartRun();
        }

        private void HandleOpenGarage()
        {
            gameplayController?.ReturnToMainMenu(MenuScreenTab.Garage);
        }

        private void HandleMainMenu()
        {
            gameplayController?.ReturnToMainMenu(MenuScreenTab.Home);
        }
    }
}
