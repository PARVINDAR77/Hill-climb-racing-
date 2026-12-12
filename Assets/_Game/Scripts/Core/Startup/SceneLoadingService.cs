using System;
using UnityEngine;

namespace HillRacing.Core.Startup
{
    public sealed class SceneLoadingService
    {
        private readonly Func<string, bool> canLoadSceneCheck;
        private readonly Func<string, IAsyncSceneOperation> asyncLoadFactory;

        private IAsyncSceneOperation activeOperation;

        public bool IsLoading => activeOperation != null && !activeOperation.IsDone;
        public string TargetSceneName { get; private set; }
        public float RawProgress => activeOperation != null ? activeOperation.Progress : 0f;
        public float NormalizedProgress => StartupProgressCalculator.NormalizeUnitySceneProgress(RawProgress);
        public bool IsReadyToActivate => activeOperation != null && (activeOperation.IsDone || activeOperation.Progress >= StartupProgressCalculator.UnitySceneActivationThreshold);
        public bool IsCompleted => activeOperation != null && activeOperation.IsDone;
        public bool HasError { get; private set; }
        public string LastError { get; private set; }

        public SceneLoadingService(ISceneLoader sceneLoader)
        {
            if (sceneLoader == null)
            {
                throw new ArgumentNullException(nameof(sceneLoader));
            }

            canLoadSceneCheck = sceneLoader.CanLoadScene;
            asyncLoadFactory = sceneName =>
            {
                AsyncOperation op = sceneLoader.LoadSceneAsync(sceneName);
                return op != null ? new UnityAsyncSceneOperation(op) : null;
            };
        }

        public SceneLoadingService(
            Func<string, bool> canLoadSceneCheck,
            Func<string, IAsyncSceneOperation> asyncLoadFactory)
        {
            this.canLoadSceneCheck = canLoadSceneCheck ?? throw new ArgumentNullException(nameof(canLoadSceneCheck));
            this.asyncLoadFactory = asyncLoadFactory ?? throw new ArgumentNullException(nameof(asyncLoadFactory));
        }

        public bool ValidateTargetScene(string sceneName, out string errorMessage)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                errorMessage = "Target scene name is empty or whitespace.";
                return false;
            }

            if (!canLoadSceneCheck(sceneName))
            {
                errorMessage = $"Scene '{sceneName}' is not registered or enabled in Build Settings.";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        public bool BeginLoadAsync(string sceneName, bool holdActivation)
        {
            if (IsLoading)
            {
                string duplicateMessage = $"Scene loading operation already in progress for '{TargetSceneName}'. Ignoring duplicate request for '{sceneName}'.";
                GameLogger.Warning(duplicateMessage);
                return false;
            }

            ClearError();

            if (!ValidateTargetScene(sceneName, out string validationError))
            {
                SetError(validationError);
                return false;
            }

            IAsyncSceneOperation operation;
            try
            {
                operation = asyncLoadFactory(sceneName);
            }
            catch (Exception ex)
            {
                SetError($"Exception while starting async load for '{sceneName}': {ex.Message}");
                return false;
            }

            if (operation == null)
            {
                SetError($"Failed to create async load operation for scene '{sceneName}'.");
                return false;
            }

            TargetSceneName = sceneName;
            operation.AllowSceneActivation = !holdActivation;
            activeOperation = operation;

            GameLogger.Info($"Started async load for scene '{sceneName}' (holdActivation={holdActivation}).");
            return true;
        }

        public bool ActivateLoadedScene()
        {
            if (activeOperation == null)
            {
                SetError("Cannot activate scene because no loading operation is active.");
                return false;
            }

            if (!IsReadyToActivate)
            {
                GameLogger.Warning($"ActivateLoadedScene called before scene '{TargetSceneName}' reached activation readiness (progress={RawProgress:F2}).");
            }

            activeOperation.AllowSceneActivation = true;
            GameLogger.Info($"Activating loaded scene '{TargetSceneName}'.");
            return true;
        }

        public void Reset()
        {
            if (activeOperation != null && !activeOperation.IsDone)
            {
                // Avoid stranding an unactivated Unity AsyncOperation in the background loading queue.
                activeOperation.AllowSceneActivation = true;
            }

            activeOperation = null;
            TargetSceneName = string.Empty;
            ClearError();
        }

        private void SetError(string message)
        {
            HasError = true;
            LastError = message;
            GameLogger.Error(message);
        }

        private void ClearError()
        {
            HasError = false;
            LastError = string.Empty;
        }
    }
}
