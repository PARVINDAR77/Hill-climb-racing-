using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace HillRacing.Input
{
    /// <summary>
    /// Guarantees every active InputSystemUIInputModule has valid, enabled default UI actions
    /// (point, click, touch, submit, cancel) even when scenes serialize null action references
    /// or when Enter Play Mode runs with Domain Reload disabled.
    /// </summary>
    public static class InputSystemUIAutoBinder
    {
        private static bool isHooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            if (isHooked)
            {
                SceneManager.sceneLoaded -= HandleSceneLoaded;
                isHooked = false;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializeAfterSceneLoad()
        {
            if (!isHooked)
            {
                SceneManager.sceneLoaded -= HandleSceneLoaded;
                SceneManager.sceneLoaded += HandleSceneLoaded;
                isHooked = true;
            }

            EnsureActiveUIModulesBound();
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureActiveUIModulesBound();
        }

        public static void EnsureActiveUIModulesBound()
        {
            InputSystemUIInputModule[] modules = Object.FindObjectsByType<InputSystemUIInputModule>();
            if (modules == null || modules.Length == 0)
            {
                return;
            }

            for (int i = 0; i < modules.Length; i++)
            {
                InputSystemUIInputModule module = modules[i];
                if (module == null || !module.isActiveAndEnabled)
                {
                    continue;
                }

                bool missingActions =
                    module.actionsAsset == null ||
                    module.point == null ||
                    module.point.action == null ||
                    module.leftClick == null ||
                    module.leftClick.action == null;

                if (missingActions)
                {
                    module.AssignDefaultActions();
                }

                if (module.actionsAsset != null && !module.actionsAsset.enabled)
                {
                    module.actionsAsset.Enable();
                }
            }
        }
    }
}
