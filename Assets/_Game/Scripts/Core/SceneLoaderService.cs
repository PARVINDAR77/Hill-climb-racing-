using UnityEngine;
using UnityEngine.SceneManagement;

namespace HillRacing.Core
{
    public sealed class SceneLoaderService : ISceneLoader
    {
        public string ActiveSceneName => SceneManager.GetActiveScene().name;

        public bool CanLoadScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                return false;
            }

            return Application.CanStreamedLevelBeLoaded(sceneName);
        }

        public bool LoadScene(string sceneName)
        {
            if (!CanLoadScene(sceneName))
            {
                GameLogger.Error($"Cannot load scene '{sceneName}'. Ensure the scene name is valid and enabled in Build Settings.");
                return false;
            }

            GameLogger.Info($"Loading scene '{sceneName}'.");
            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            return true;
        }

        public AsyncOperation LoadSceneAsync(string sceneName)
        {
            if (!CanLoadScene(sceneName))
            {
                GameLogger.Error($"Cannot load scene asynchronously: '{sceneName}'. Ensure the scene name is valid and enabled in Build Settings.");
                return null;
            }

            GameLogger.Info($"Loading scene asynchronously: '{sceneName}'.");
            return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        }
    }
}
