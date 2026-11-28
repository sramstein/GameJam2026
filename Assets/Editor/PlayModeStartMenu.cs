using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor
{
    [InitializeOnLoad]
    public static class PlayModeStartMenu
    {
        const string StartMenuScenePath = "Assets/Scenes/MainMenu.unity";
        const string PrefKey = "Game.AlwaysStartOnMainMenu";
        const string MenuPath = "Game/Always Start On Main Menu";
        const string ResetProgressMenuPath = "Game/Reset Level Progression";

        static PlayModeStartMenu()
        {
            ApplyStartScene();
            EditorApplication.projectChanged += ApplyStartScene;
        }

        static void ApplyStartScene()
        {
            bool enabled = EditorPrefs.GetBool(PrefKey, true);
            Menu.SetChecked(MenuPath, enabled);

            if (!enabled)
            {
                EditorSceneManager.playModeStartScene = null;
                return;
            }

            SceneAsset startScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(StartMenuScenePath);
            EditorSceneManager.playModeStartScene = startScene;
        }

        [MenuItem(MenuPath)]
        static void ToggleStartOnMainMenu()
        {
            bool next = !EditorPrefs.GetBool(PrefKey, true);
            EditorPrefs.SetBool(PrefKey, next);
            ApplyStartScene();
        }

        [MenuItem(MenuPath, true)]
        static bool ValidateToggleStartOnMainMenu()
        {
            Menu.SetChecked(MenuPath, EditorPrefs.GetBool(PrefKey, true));
            return true;
        }

        [MenuItem(ResetProgressMenuPath)]
        static void ResetProgression()
        {
            PlayerPrefs.DeleteKey("Game.MaxUnlockedLevel");
            PlayerPrefs.Save();
        }
    }
}
