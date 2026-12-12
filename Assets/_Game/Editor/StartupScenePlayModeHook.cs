using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HillRacing.Editor
{
    /// <summary>
    /// Ensures pressing Play in Unity Editor launches through Bootstrap.unity (Splash + Animated Loading Screen
    /// -> MainMenu) regardless of which scene is currently open, while allowing developers to toggle direct
    /// single-scene Play Mode testing via Tools/Hill Racing/Start Play Mode From Bootstrap.
    /// </summary>
    [InitializeOnLoad]
    public static class StartupScenePlayModeHook
    {
        private const string PrefKey = "HillRacing_StartPlayModeFromBootstrap";
        private const string MenuPath = "Tools/Hill Racing/Start Play Mode From Bootstrap";
        private const string BootstrapScenePath = "Assets/_Game/Scenes/Bootstrap.unity";

        static StartupScenePlayModeHook()
        {
            EditorApplication.delayCall += ApplyPlayModeStartScene;
        }

        private static bool IsEnabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        [MenuItem(MenuPath, priority = 5)]
        private static void TogglePlayFromBootstrap()
        {
            IsEnabled = !IsEnabled;
            ApplyPlayModeStartScene();
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateTogglePlayFromBootstrap()
        {
            Menu.SetChecked(MenuPath, IsEnabled);
            return true;
        }

        [MenuItem("Tools/Hill Racing/Open Bootstrap Scene", priority = 6)]
        private static void OpenBootstrapScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);
            }
        }

        public static void ApplyPlayModeStartScene()
        {
            Menu.SetChecked(MenuPath, IsEnabled);

            if (Application.isBatchMode)
            {
                return;
            }

            if (!IsEnabled)
            {
                EditorSceneManager.playModeStartScene = null;
                return;
            }

            SceneAsset bootstrapAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapScenePath);
            if (bootstrapAsset != null)
            {
                EditorSceneManager.playModeStartScene = bootstrapAsset;
            }
        }
    }
}
