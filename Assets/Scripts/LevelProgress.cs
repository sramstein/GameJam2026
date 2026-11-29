using System;
using UnityEngine;

namespace Game
{
    public static class LevelProgress
    {
        const string PrefKey = "Game.MaxUnlockedLevel";

        public static readonly string[] OrderedLevelScenes =
        {
            "Map1_Room01_PressurePlate",
            "Map1_Room02_ElevatorCombo",
            "Map1_Room03_TimedPlatform",
            "Map1_Room04_Crate",
            "Map1_Room05_Lever",
            "Map1_Room06_Fan",
            "Map1_Room07_Counterweight",
            "Map1_Room08_GrandFinal",
            "Map1_Room09_GrandFinal2",
            "Map1_Room10_GrandFinal3"
        };

        public static int GetUnlockedIndex()
        {
            return Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, OrderedLevelScenes.Length - 1);
        }

        public static int GetSceneIndex(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName)) return -1;

            for (int i = 0; i < OrderedLevelScenes.Length; i++)
            {
                if (string.Equals(OrderedLevelScenes[i], sceneName, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        public static bool IsSceneUnlocked(string sceneName)
        {
            int index = GetSceneIndex(sceneName);
            return index < 0 || index <= GetUnlockedIndex();
        }

        public static void CompleteScene(string sceneName)
        {
            int index = GetSceneIndex(sceneName);
            if (index < 0) return;

            int nextIndex = Mathf.Min(index + 1, OrderedLevelScenes.Length - 1);
            if (nextIndex > GetUnlockedIndex())
            {
                PlayerPrefs.SetInt(PrefKey, nextIndex);
                PlayerPrefs.Save();
            }
        }

        public static void ResetProgress()
        {
            PlayerPrefs.DeleteKey(PrefKey);
            PlayerPrefs.Save();
        }
    }
}
