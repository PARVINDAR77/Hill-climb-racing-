using System;
using HillRacing.Audio;
using HillRacing.Configuration;
using HillRacing.Economy;
using HillRacing.Effects;
using HillRacing.SaveSystem;
using HillRacing.Upgrades;
using UnityEngine;

namespace HillRacing.Core
{
    public static class AppServices
    {
        public static bool IsInitialized { get; private set; }
        public static bool AreProgressionServicesReady { get; private set; }
        public static GameConfig Config { get; private set; }
        public static IGameStateService GameState { get; private set; }
        public static ISceneLoader SceneLoader { get; private set; }

        public static ContentCatalog Catalog { get; private set; }
        public static SaveManager Save { get; private set; }
        public static EconomyManager Economy { get; private set; }
        public static UpgradeManager Upgrades { get; private set; }
        public static VehicleUnlockService VehicleUnlocks { get; private set; }
        public static StageUnlockService StageUnlocks { get; private set; }
        public static AudioManager Audio { get; private set; }
        public static QualitySettingsController Quality { get; private set; }
        public static AppSessionState Session { get; private set; } = new AppSessionState();

        public static void Initialize(GameConfig config, IGameStateService gameState, ISceneLoader sceneLoader)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            if (gameState == null)
            {
                throw new ArgumentNullException(nameof(gameState));
            }

            if (sceneLoader == null)
            {
                throw new ArgumentNullException(nameof(sceneLoader));
            }

            if (IsInitialized)
            {
                throw new InvalidOperationException("AppServices is already initialized. Call Reset() before re-initializing.");
            }

            Config = config;
            GameState = gameState;
            SceneLoader = sceneLoader;
            Session = new AppSessionState();
            IsInitialized = true;
        }

        public static void RegisterProgressionServices(
            ContentCatalog catalog,
            SaveManager save,
            EconomyManager economy,
            UpgradeManager upgrades,
            VehicleUnlockService vehicleUnlocks,
            StageUnlockService stageUnlocks,
            AudioManager audio,
            QualitySettingsController quality)
        {
            Catalog = catalog;
            Save = save;
            Economy = economy;
            Upgrades = upgrades;
            VehicleUnlocks = vehicleUnlocks;
            StageUnlocks = stageUnlocks;
            Audio = audio;
            Quality = quality;
            AreProgressionServicesReady = catalog != null && save != null && economy != null;
        }

        /// <summary>
        /// Ensures Save, Economy, Upgrades, Unlocks, Audio, and Quality services are initialized
        /// even when launching MainMenu.unity or Gameplay.unity directly inside the Unity Editor.
        /// </summary>
        public static bool EnsureProgressionServices(ContentCatalog fallbackCatalog, Transform audioHost = null)
        {
            if (AreProgressionServicesReady)
            {
                return true;
            }

            if (fallbackCatalog == null)
            {
                return false;
            }

            if (!IsInitialized)
            {
                GameConfig runtimeCfg = GameConfig.CreateRuntimeInstance();
                Initialize(runtimeCfg, new GameStateManager(Core.GameState.MainMenu), new SceneLoaderService());
            }

            SaveManager save = new SaveManager(fallbackCatalog);
            EconomyManager economy = new EconomyManager(save, fallbackCatalog.EconomyConfig);
            UpgradeConfig upgCfg = fallbackCatalog.UpgradeConfig ?? UpgradeConfig.CreateRuntimeInstance();
            UpgradeManager upgrades = new UpgradeManager(fallbackCatalog, upgCfg, save, economy);
            VehicleUnlockService vehicleUnlocks = new VehicleUnlockService(fallbackCatalog, save, economy);
            StageUnlockService stageUnlocks = new StageUnlockService(fallbackCatalog, save, economy);
            QualitySettingsController quality = new QualitySettingsController(fallbackCatalog.QualityConfig);
            quality.ApplyFromSettings(save.Data != null ? save.Data.settings : null);

            AudioManager audio = Audio;
            if (audio == null)
            {
                GameObject audioGo = new GameObject("AudioManager");
                if (audioHost != null)
                {
                    audioGo.transform.SetParent(audioHost, false);
                }
                else
                {
                    UnityEngine.Object.DontDestroyOnLoad(audioGo);
                }

                audio = audioGo.AddComponent<AudioManager>();
            }

            audio.Initialize(fallbackCatalog.AudioConfig, save.Data != null ? save.Data.settings : null);

            RegisterProgressionServices(
                fallbackCatalog,
                save,
                economy,
                upgrades,
                vehicleUnlocks,
                stageUnlocks,
                audio,
                quality);

            return true;
        }

        public static void Reset()
        {
            IsInitialized = false;
            AreProgressionServicesReady = false;
            Config = null;
            GameState = null;
            SceneLoader = null;
            Catalog = null;
            Save = null;
            Economy = null;
            Upgrades = null;
            VehicleUnlocks = null;
            StageUnlocks = null;
            Audio = null;
            Quality = null;
            Session = new AppSessionState();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Reset();
        }
    }
}
