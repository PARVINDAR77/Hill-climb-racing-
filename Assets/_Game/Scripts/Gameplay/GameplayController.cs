using System;
using HillRacing.Audio;
using HillRacing.Configuration;
using HillRacing.Collectibles;
using HillRacing.Core;
using HillRacing.Effects;
using HillRacing.Input;
using HillRacing.Terrain.Streaming;
using HillRacing.Upgrades;
using HillRacing.Vehicles;
using UnityEngine;

namespace HillRacing.Gameplay
{
    /// <summary>
    /// Master runtime gameplay loop coordinator integrating Vehicle, Terrain, Collectibles,
    /// Distance, Fuel, Driver, Stunts, Crash Detection, Game Over, Audio, Effects, and Pause/Restart.
    /// </summary>
    public sealed class GameplayController : MonoBehaviour
    {
        [Header("Scene Systems")]
        [SerializeField] private ContentCatalog fallbackCatalog;
        [SerializeField] private GameplayTerrainBootstrap terrainBootstrap;
        [SerializeField] private CollectibleSpawner collectibleSpawner;
        [SerializeField] private VehicleInputRouter inputRouter;
        [SerializeField] private ParticlePool particlePool;
        [SerializeField] private VehicleEffectsController vehicleEffects;
        [SerializeField] private EngineAudioController engineAudio;

        [Header("Crash & Game Over Timing")]
        [SerializeField] [Range(0.2f, 2.5f)] private float crashToGameOverDelay = 1.45f;

        private readonly GameplayStateMachine stateMachine = new GameplayStateMachine(GameplayRunState.Initializing);
        private readonly DistanceTracker distanceTracker = new DistanceTracker();
        private readonly FuelController fuelController = new FuelController();
        private readonly CrashDetector crashDetector = new CrashDetector();

        private StuntController stuntController;
        private GameOverController gameOverController;
        private RunStatistics currentRunStats;
        private VehicleController boundVehicle;
        private DriverController boundDriver;
        private StageConfig activeStage;
        private VehicleConfig activeVehicleConfig;
        private VehicleRuntimeStats activeRuntimeStats;
        private float savedGravityY = -9.81f;
        private bool gravityApplied;
        private float crashDelayRemaining;
        private CrashReason pendingCrashReason;
        private GameplayRunState stateBeforePause = GameplayRunState.Playing;
        private Texture2D lastCrashSnapshot;
        private int announcedDifficultyBand;
        private bool isInitialized;

        public GameplayStateMachine StateMachine => stateMachine;
        public GameplayRunState CurrentState => stateMachine.CurrentState;
        public DistanceTracker DistanceTracker => distanceTracker;
        public FuelController FuelController => fuelController;
        public StuntController StuntController => stuntController;
        public CrashDetector CrashDetector => crashDetector;
        public RunStatistics CurrentRunStats => currentRunStats;
        public StageConfig ActiveStage => activeStage;
        public VehicleConfig ActiveVehicleConfig => activeVehicleConfig;
        public VehicleController ActiveVehicle => boundVehicle;
        public VehicleInputRouter InputRouter => inputRouter;
        public Texture2D LastCrashSnapshot => lastCrashSnapshot;
        public bool IsPaused => stateMachine.CurrentState == GameplayRunState.Paused;

        public event Action<GameplayRunState, GameplayRunState> RunStateChanged;
        public event Action<RunStatistics> RunStarted;
        public event Action<long> RunCoinsChanged;
        public event Action<float, float> FuelChanged;
        public event Action LowFuelWarning;
        public event Action<int, int, bool> DistanceUpdated;
        public event Action<int> NewBestDistanceReached;
        public event Action<StuntAward> StuntAwarded;
        public event Action<StuntType, int> MidAirFlipCompleted;
        public event Action<string, Color> DifficultyZoneEntered;
        public event Action<RunStatistics> GameOverPresented;

        public void ConfigureForTests(
            ContentCatalog catalog,
            GameplayTerrainBootstrap bootstrap,
            CollectibleSpawner spawner = null,
            VehicleInputRouter router = null,
            float crashDelay = 0.05f)
        {
            fallbackCatalog = catalog;
            terrainBootstrap = bootstrap;
            collectibleSpawner = spawner;
            inputRouter = router;
            crashToGameOverDelay = Mathf.Clamp(crashDelay, 0.01f, 2.5f);
        }

        private void Awake()
        {
            stateMachine.StateChanged += HandleStateChanged;
            fuelController.FuelChanged += HandleFuelChanged;
            fuelController.LowFuelWarningTriggered += HandleLowFuelWarning;
            fuelController.FuelExhausted += HandleFuelExhausted;
            distanceTracker.DistanceChanged += HandleDistanceChanged;
            distanceTracker.NewBestDistanceReached += HandleNewBestDistance;
            crashDetector.CrashDetected += HandleCrashDetected;
        }

        private void Start()
        {
            if (!isInitialized)
            {
                InitializeAndStartRun();
            }
        }

        private void OnDisable()
        {
            RestoreDefaultGravity();
            Time.timeScale = 1f;
            UnbindActiveVehicle();
            UnbindCollectibleSpawner();
        }

        private void OnDestroy()
        {
            RestoreDefaultGravity();
            Time.timeScale = 1f;
            UnbindActiveVehicle();
            UnbindCollectibleSpawner();
            DisposeCrashSnapshot();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                inputRouter?.ClearAllInputs();
                if (stateMachine.IsRunActive)
                {
                    PauseRun();
                }
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                inputRouter?.ClearAllInputs();
                if (stateMachine.IsRunActive)
                {
                    PauseRun();
                }
            }
        }

        public bool InitializeAndStartRun()
        {
            Time.timeScale = 1f;
            stateMachine.ForceReset(GameplayRunState.Initializing);
            stateMachine.TryTransitionTo(GameplayRunState.Loading);

            AppServices.EnsureProgressionServices(fallbackCatalog);

            ContentCatalog catalog = AppServices.Catalog ?? fallbackCatalog;
            EconomyConfig economyCfg = catalog != null ? catalog.EconomyConfig : null;

            stuntController = new StuntController(economyCfg, minAirtime: 0.65f, flipDegrees: 300f);
            stuntController.StuntAwarded += HandleStuntAwarded;
            stuntController.MidAirFlipCompleted += HandleMidAirFlipCompleted;

            gameOverController = new GameOverController(economyCfg, AppServices.Economy, AppServices.Save);

            activeStage = AppServices.StageUnlocks != null
                ? AppServices.StageUnlocks.GetSelectedStage()
                : (catalog != null ? catalog.FindStageById(catalog.DefaultStageId) : null);

            activeVehicleConfig = AppServices.VehicleUnlocks != null
                ? AppServices.VehicleUnlocks.GetSelectedVehicle()
                : (catalog != null ? catalog.FindVehicleById(catalog.DefaultVehicleId) : null);

            activeRuntimeStats = AppServices.Upgrades != null && activeVehicleConfig != null
                ? AppServices.Upgrades.ComputeRuntimeStats(activeVehicleConfig)
                : VehicleRuntimeStats.FromBaseConfig(activeVehicleConfig);

            ApplyStageGravity(activeStage);

            if (terrainBootstrap != null)
            {
                terrainBootstrap.ApplySelectedContent(activeStage, activeVehicleConfig, activeRuntimeStats);
                if (!terrainBootstrap.BootstrapRun(seedOverride: null))
                {
                    GameLogger.Error("GameplayController failed to bootstrap terrain and vehicle.");
                    return false;
                }
            }

            SetupRunSystems();
            isInitialized = true;
            return true;
        }

        public bool RestartRun()
        {
            Time.timeScale = 1f;
            stateMachine.TryTransitionTo(GameplayRunState.Restarting);
            AppServices.Audio?.SetGameplayPaused(false);
            engineAudio?.SetMutedOrPaused(false);
            particlePool?.ClearAll();

            if (activeVehicleConfig != null && AppServices.Upgrades != null)
            {
                activeRuntimeStats = AppServices.Upgrades.ComputeRuntimeStats(activeVehicleConfig);
            }

            if (terrainBootstrap != null)
            {
                terrainBootstrap.ApplySelectedContent(activeStage, activeVehicleConfig, activeRuntimeStats);
                if (!terrainBootstrap.ResetRun(newSeed: null))
                {
                    return false;
                }
            }

            SetupRunSystems();
            return true;
        }

        public void PauseRun()
        {
            if (!stateMachine.IsRunActive)
            {
                return;
            }

            stateBeforePause = stateMachine.CurrentState;
            if (stateMachine.TryTransitionTo(GameplayRunState.Paused))
            {
                Time.timeScale = 0f;
                inputRouter?.ClearAllInputs();
                boundVehicle?.SetControlsEnabled(false);
                AppServices.Audio?.SetGameplayPaused(true);
                engineAudio?.SetMutedOrPaused(true);
                AppServices.GameState?.SetState(GameState.Paused);
            }
        }

        public void ResumeRun()
        {
            if (stateMachine.CurrentState != GameplayRunState.Paused)
            {
                return;
            }

            GameplayRunState targetState = stateBeforePause == GameplayRunState.OutOfFuel && fuelController.IsEmpty
                ? GameplayRunState.OutOfFuel
                : GameplayRunState.Playing;

            if (stateMachine.TryTransitionTo(targetState))
            {
                Time.timeScale = 1f;
                boundVehicle?.SetControlsEnabled(true);
                boundVehicle?.SetEngineFuelAvailable(targetState != GameplayRunState.OutOfFuel);
                AppServices.Audio?.SetGameplayPaused(false);
                engineAudio?.SetMutedOrPaused(false);
                engineAudio?.SetEngineStalled(targetState == GameplayRunState.OutOfFuel);
                AppServices.GameState?.SetState(GameState.Gameplay);
            }
        }

        public void TogglePause()
        {
            if (stateMachine.IsRunActive)
            {
                PauseRun();
            }
            else if (stateMachine.CurrentState == GameplayRunState.Paused)
            {
                ResumeRun();
            }
        }

        public void ReturnToMainMenu(MenuScreenTab requestedTab = MenuScreenTab.Home)
        {
            Time.timeScale = 1f;
            RestoreDefaultGravity();
            AppServices.Audio?.SetGameplayPaused(false);
            engineAudio?.SetMutedOrPaused(true);

            if (AppServices.Session != null)
            {
                AppServices.Session.RequestedMenuTab = requestedTab;
            }

            AppServices.Save?.SaveNow();

            string menuScene = AppServices.Config != null ? AppServices.Config.DefaultSceneName : "MainMenu";
            AppServices.GameState?.SetState(GameState.MainMenu);
            if (AppServices.SceneLoader != null && AppServices.SceneLoader.CanLoadScene(menuScene))
            {
                AppServices.SceneLoader.LoadScene(menuScene);
            }
        }

        public void ForceTriggerCrashForTests(CrashReason reason)
        {
            crashDetector.TriggerCrash(reason);
        }

        private void SetupRunSystems()
        {
            UnbindActiveVehicle();
            UnbindCollectibleSpawner();
            DisposeCrashSnapshot();
            terrainBootstrap?.GameplayCamera?.EndCrashFocus();
            inputRouter?.SetTouchPedalsVisible(true);

            boundVehicle = terrainBootstrap != null ? terrainBootstrap.ActiveVehicle : null;
            string stageId = activeStage != null ? activeStage.StageId : "countryside";
            string vehicleId = activeVehicleConfig != null ? activeVehicleConfig.VehicleId : "jeep_default";
            int prevBest = AppServices.Save != null ? AppServices.Save.GetStageBestDistance(stageId) : 0;

            currentRunStats = new RunStatistics(stageId, vehicleId, prevBest);
            crashDetector.Reset();
            pendingCrashReason = CrashReason.None;
            crashDelayRemaining = 0f;
            announcedDifficultyBand = 0;

            float unitsPerMeter = terrainBootstrap != null && terrainBootstrap.TerrainGenerator != null && terrainBootstrap.TerrainGenerator.Config != null
                ? terrainBootstrap.TerrainGenerator.Config.WorldUnitsPerMeter
                : 1.0f;

            double initialX = boundVehicle != null && boundVehicle.ChassisRigidbody != null
                ? boundVehicle.ChassisRigidbody.position.x
                : 0.0;
            distanceTracker.Initialize(initialX, unitsPerMeter, prevBest);

            float fuelCap = activeRuntimeStats.FuelCapacity > 10f
                ? activeRuntimeStats.FuelCapacity
                : (activeVehicleConfig != null ? activeVehicleConfig.FuelCapacity : 100f);
            float baseDrain = activeVehicleConfig != null ? activeVehicleConfig.BaseFuelDrainPerSecond : 2.4f;
            float throttleDrain = activeVehicleConfig != null ? activeVehicleConfig.ThrottleFuelDrainPerSecond : 2.6f;
            fuelController.Initialize(fuelCap, baseDrain, throttleDrain);

            float initialAngle = boundVehicle != null ? boundVehicle.ChassisAngleDegrees : 0f;
            stuntController?.Reset(initialAngle);

            if (boundVehicle != null)
            {
                boundVehicle.ApplyRuntimeStats(activeRuntimeStats);
                boundVehicle.SetEngineFuelAvailable(true);
                boundDriver = boundVehicle.GetComponent<DriverController>();
                if (boundDriver == null)
                {
                    boundDriver = boundVehicle.gameObject.AddComponent<DriverController>();
                }

                LayerMask groundMask = activeVehicleConfig != null ? activeVehicleConfig.GroundLayerMask : (LayerMask)(1 << 6);
                boundDriver.Initialize(boundVehicle.ChassisRigidbody, groundMask);
                boundDriver.SignificantHeadImpact += HandleDriverHeadImpact;

                Color dustTint = activeStage != null ? activeStage.SurfaceDustTint : new Color(0.70f, 0.50f, 0.30f, 0.72f);
                vehicleEffects?.Bind(boundVehicle, particlePool, dustTint);
                engineAudio?.BindVehicle(boundVehicle);
                engineAudio?.SetEngineStalled(false);
                engineAudio?.SetMutedOrPaused(false);
            }

            if (collectibleSpawner != null && terrainBootstrap != null && terrainBootstrap.TerrainGenerator != null)
            {
                CollectibleSpawnConfig spawnCfg = activeStage != null && activeStage.CollectibleConfig != null
                    ? activeStage.CollectibleConfig
                    : (AppServices.Catalog != null ? AppServices.Catalog.DefaultCollectibleConfig : null);

                collectibleSpawner.Initialize(spawnCfg, terrainBootstrap.TerrainGenerator);
                collectibleSpawner.CoinCollected += HandleCoinCollected;
                collectibleSpawner.FuelCollected += HandleFuelCollected;
            }

            if (AppServices.Audio != null)
            {
                string musicId = activeStage != null && !string.IsNullOrWhiteSpace(activeStage.MusicTrackId)
                    ? activeStage.MusicTrackId
                    : "music_countryside";
                AppServices.Audio.PlayMusic(musicId);
                AppServices.Audio.PlaySfx(SoundEffectId.EngineStart, 0.85f);
            }

            stateMachine.TryTransitionTo(GameplayRunState.Ready);
            stateMachine.TryTransitionTo(GameplayRunState.Playing);
            boundVehicle?.SetControlsEnabled(true);
            AppServices.GameState?.SetState(GameState.Gameplay);

            RunStarted?.Invoke(currentRunStats);
            RunCoinsChanged?.Invoke(currentRunStats.LiveRunCoins);
            DistanceUpdated?.Invoke(0, 0, false);
        }

        private void Update()
        {
            if (!isInitialized)
            {
                return;
            }

            // Support Escape key pause toggle via New Input System Keyboard without requiring legacy Input.
            if (UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (stateMachine.IsRunActive || stateMachine.CurrentState == GameplayRunState.Paused)
                {
                    TogglePause();
                }
            }

            if (stateMachine.CurrentState == GameplayRunState.Crashing)
            {
                crashDelayRemaining -= Time.deltaTime;
                if (crashDelayRemaining <= 0f)
                {
                    FinalizeGameOver();
                }

                return;
            }

            if (!stateMachine.IsRunActive || boundVehicle == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            currentRunStats?.AddRunDuration(dt);

            float chassisX = boundVehicle.ChassisRigidbody != null ? boundVehicle.ChassisRigidbody.position.x : boundVehicle.transform.position.x;
            float chassisY = boundVehicle.ChassisRigidbody != null ? boundVehicle.ChassisRigidbody.position.y : boundVehicle.transform.position.y;
            float speedMag = boundVehicle.ChassisRigidbody != null ? boundVehicle.ChassisRigidbody.linearVelocity.magnitude : 0f;
            float gasInput = boundVehicle.HasFuel ? boundVehicle.CurrentInput.Throttle : 0f;
            bool isAirborne = boundVehicle.GroundState != null && boundVehicle.GroundState.IsAirborne;
            bool anyGrounded = boundVehicle.GroundState != null && boundVehicle.GroundState.IsAnyWheelGrounded;

            distanceTracker.UpdateFromUnityX(chassisX);
            fuelController.Step(dt, gasInput, speedMag, isPlaying: true);

            if (fuelController.IsEmpty && stateMachine.CurrentState == GameplayRunState.Playing)
            {
                boundVehicle.SetEngineFuelAvailable(false);
                engineAudio?.SetEngineStalled(true);
                stateMachine.TryTransitionTo(GameplayRunState.OutOfFuel);
            }

            stuntController?.Step(isAirborne, boundVehicle.ChassisAngleDegrees, dt, isPlaying: true);
            crashDetector.Step(boundVehicle.ChassisAngleDegrees, speedMag, chassisY, anyGrounded, dt, isPlaying: true);

            // Keep collectibles synced with streaming terrain chunks
            collectibleSpawner?.SyncWithActiveChunks();

            // Announce Easy -> Medium -> Hard terrain zone progression once per run
            if (terrainBootstrap != null &&
                terrainBootstrap.TerrainGenerator != null &&
                terrainBootstrap.TerrainGenerator.HeightGenerator != null)
            {
                double logicalX = chassisX + terrainBootstrap.TerrainGenerator.WorldOriginOffsetX;
                float diff01 = terrainBootstrap.TerrainGenerator.HeightGenerator.EvaluateDifficulty(logicalX).Difficulty01;
                if (announcedDifficultyBand < 1 && diff01 >= 0.28f)
                {
                    announcedDifficultyBand = 1;
                    DifficultyZoneEntered?.Invoke("MEDIUM TERRAIN!", new Color(1.0f, 0.72f, 0.18f, 1f));
                }
                else if (announcedDifficultyBand < 2 && diff01 >= 0.62f)
                {
                    announcedDifficultyBand = 2;
                    DifficultyZoneEntered?.Invoke("HARD TERRAIN!", new Color(1.0f, 0.32f, 0.24f, 1f));
                }
            }
        }

        private void ApplyStageGravity(StageConfig stage)
        {
            if (!gravityApplied)
            {
                savedGravityY = Physics2D.gravity.y;
                gravityApplied = true;
            }

            float targetGravity = stage != null ? stage.GravityY : -9.81f;
            Physics2D.gravity = new Vector2(0f, targetGravity);
        }

        private void RestoreDefaultGravity()
        {
            if (gravityApplied)
            {
                Physics2D.gravity = new Vector2(0f, savedGravityY);
                gravityApplied = false;
            }
        }

        private void HandleStateChanged(GameplayRunState prev, GameplayRunState next)
        {
            RunStateChanged?.Invoke(prev, next);
        }

        private void HandleCoinCollected(int value, Vector3 worldPos)
        {
            if (!stateMachine.IsRunActive || currentRunStats == null)
            {
                return;
            }

            currentRunStats.AddCollectedCoins(value);
            RunCoinsChanged?.Invoke(currentRunStats.LiveRunCoins);
            vehicleEffects?.EmitCoinPickup(worldPos);
            AppServices.Audio?.PlaySfx(SoundEffectId.CoinCollect);
        }

        private void HandleFuelCollected(float refillAmount, Vector3 worldPos)
        {
            if (!stateMachine.IsRunActive || currentRunStats == null)
            {
                return;
            }

            bool recoveringFromOutOfFuel = stateMachine.CurrentState == GameplayRunState.OutOfFuel;
            fuelController.Refill(refillAmount);
            currentRunStats.RecordFuelPickup();
            vehicleEffects?.EmitFuelPickup(worldPos);
            AppServices.Audio?.PlaySfx(SoundEffectId.FuelCollect);

            if (recoveringFromOutOfFuel && !fuelController.IsEmpty)
            {
                boundVehicle?.SetEngineFuelAvailable(true);
                engineAudio?.SetEngineStalled(false);
                stateMachine.TryTransitionTo(GameplayRunState.Playing);
            }
        }

        private void HandleFuelChanged(float current, float normalized)
        {
            FuelChanged?.Invoke(current, normalized);
        }

        private void HandleLowFuelWarning()
        {
            LowFuelWarning?.Invoke();
            AppServices.Audio?.PlaySfx(SoundEffectId.LowFuelWarning);
        }

        private void HandleFuelExhausted()
        {
            crashDetector.ReportFuelExhausted();
        }

        private void HandleDistanceChanged(int currentMeters, int maxMeters, bool isNewBest)
        {
            currentRunStats?.UpdateDistance(currentMeters, maxMeters, isNewBest);
            DistanceUpdated?.Invoke(currentMeters, maxMeters, isNewBest);
        }

        private void HandleNewBestDistance(int meters)
        {
            NewBestDistanceReached?.Invoke(meters);
            AppServices.Audio?.PlaySfx(SoundEffectId.NewRecord);
        }

        private void HandleStuntAwarded(StuntAward award)
        {
            if (currentRunStats == null)
            {
                return;
            }

            currentRunStats.AddStuntBonus(award.BonusCoins);
            if (award.Type == StuntType.FrontFlip)
            {
                currentRunStats.RecordFrontFlip();
            }
            else if (award.Type == StuntType.BackFlip)
            {
                currentRunStats.RecordBackFlip();
            }
            else if (award.Type == StuntType.Airtime)
            {
                currentRunStats.RecordAirtime(award.MetricValue);
            }

            RunCoinsChanged?.Invoke(currentRunStats.LiveRunCoins);
            StuntAwarded?.Invoke(award);
            AppServices.Audio?.PlaySfx(SoundEffectId.StuntBonus);
        }

        private void HandleMidAirFlipCompleted(StuntType type, int flipCount)
        {
            if (!stateMachine.IsRunActive)
            {
                return;
            }

            MidAirFlipCompleted?.Invoke(type, flipCount);
            AppServices.Audio?.PlaySfx(SoundEffectId.CoinCollect, 0.9f);
        }

        private void HandleDriverHeadImpact(float impactSpeed, Vector3 worldPos)
        {
            if (!stateMachine.IsRunActive)
            {
                return;
            }

            float threshold = boundDriver != null ? boundDriver.FatalHeadImpactSpeed : 2.6f;
            if (crashDetector.ReportHeadImpact(impactSpeed, threshold))
            {
                vehicleEffects?.EmitCrashBurst(worldPos);
            }
        }

        private void HandleCrashDetected(CrashReason reason)
        {
            if (!stateMachine.IsRunActive)
            {
                return;
            }

            pendingCrashReason = reason;
            stuntController?.CancelActiveStunts();
            boundVehicle?.SetControlsEnabled(false);
            inputRouter?.ClearAllInputs();
            inputRouter?.SetTouchPedalsVisible(false);

            if (reason == CrashReason.DriverHeadImpact || reason == CrashReason.Overturned)
            {
                boundDriver?.TriggerCrashPose();
                AppServices.Audio?.PlaySfx(SoundEffectId.Crash);
            }

            // Smoothly zoom camera in on the crashed car & driver for 1.2-1.5s before snapping the crash photo.
            terrainBootstrap?.GameplayCamera?.BeginCrashFocus(targetOrthoSize: 3.15f, smoothTime: 0.42f);

            stateMachine.TryTransitionTo(GameplayRunState.Crashing);
            crashDelayRemaining = reason == CrashReason.OutOfFuel
                ? crashToGameOverDelay * 0.80f
                : crashToGameOverDelay;
        }

        private void FinalizeGameOver()
        {
            if (stateMachine.CurrentState == GameplayRunState.GameOver || stateMachine.CurrentState == GameplayRunState.Results)
            {
                return;
            }

            // Capture the live zoomed-in crash photo right before opening Game Over!
            DisposeCrashSnapshot();
            if (terrainBootstrap != null && terrainBootstrap.GameplayCamera != null)
            {
                lastCrashSnapshot = terrainBootstrap.GameplayCamera.CaptureCrashSnapshotTexture(560, 376);
            }

            stateMachine.TryTransitionTo(GameplayRunState.GameOver);
            engineAudio?.SetMutedOrPaused(true);
            AppServices.GameState?.SetState(GameState.GameOver);

            gameOverController?.FinalizeRun(currentRunStats, pendingCrashReason);
            AppServices.Audio?.PlaySfx(SoundEffectId.ButtonPress, 0.9f);
            AppServices.Audio?.PlaySfx(SoundEffectId.GameOver);
            stateMachine.TryTransitionTo(GameplayRunState.Results);
            GameOverPresented?.Invoke(currentRunStats);
        }

        private void DisposeCrashSnapshot()
        {
            if (lastCrashSnapshot != null)
            {
                Destroy(lastCrashSnapshot);
                lastCrashSnapshot = null;
            }
        }

        private void UnbindActiveVehicle()
        {
            if (boundDriver != null)
            {
                boundDriver.SignificantHeadImpact -= HandleDriverHeadImpact;
                boundDriver = null;
            }
        }

        private void UnbindCollectibleSpawner()
        {
            if (collectibleSpawner != null)
            {
                collectibleSpawner.CoinCollected -= HandleCoinCollected;
                collectibleSpawner.FuelCollected -= HandleFuelCollected;
            }
        }
    }
}
