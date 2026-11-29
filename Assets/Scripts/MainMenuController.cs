using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Game
{
    [RequireComponent(typeof(UIDocument))]
    public class MainMenuController : MonoBehaviour
    {
        [Serializable]
        public class LevelEntry
        {
            public string displayName;
            public string sceneName;
        }

        [SerializeField] string gameTitle = "Insert game name";
        [SerializeField] List<LevelEntry> levels = new();
        [SerializeField] AudioClip menuMusicClip;
        [SerializeField, Range(0f, 1f)] float musicVolume = 0.6f;

        UIDocument m_UIDocument;

        void Awake()
        {
            Time.timeScale = 1f;
            m_UIDocument = GetComponent<UIDocument>();
            SetupMusic();
        }

        void OnEnable()
        {
            BuildMenu();
        }

        void BuildMenu()
        {
            if (m_UIDocument == null) return;
            VisualElement root = m_UIDocument.rootVisualElement;
            if (root == null) return;

            Label titleLabel = root.Q<Label>("game-title");
            if (titleLabel != null && !string.IsNullOrEmpty(gameTitle))
            {
                titleLabel.text = gameTitle;
            }

            VisualElement levelList = root.Q<VisualElement>("level-list");
            if (levelList != null)
            {
                levelList.Clear();
                VisualElement currentRow = null;
                int columnCount = 0;

                foreach (LevelEntry entry in levels)
                {
                    if (entry == null || string.IsNullOrWhiteSpace(entry.sceneName)) continue;

                    if (currentRow == null || columnCount >= 2)
                    {
                        currentRow = new VisualElement();
                        currentRow.AddToClassList("main-menu__level-row");
                        levelList.Add(currentRow);
                        columnCount = 0;
                    }

                    string targetScene = entry.sceneName;
                    bool unlocked = LevelProgress.IsSceneUnlocked(targetScene);
                    string label = string.IsNullOrWhiteSpace(entry.displayName) ? targetScene : entry.displayName;
                    int bestFruits = LevelProgress.GetBestFruits(targetScene);
                    if (bestFruits > 0) label += $"  [{bestFruits}/3]";
                    if (!unlocked) label += "  (Verrouille)";

                    var btn = new Button(() => LoadLevel(targetScene))
                    {
                        text = label
                    };
                    btn.SetEnabled(unlocked);
                    btn.AddToClassList("blocks-button");
                    btn.AddToClassList("main-menu__level-button");
                    currentRow.Add(btn);
                    columnCount++;
                }
            }

            Button quitButton = root.Q<Button>("quit-button");
            if (quitButton != null)
            {
                quitButton.clicked -= QuitGame;
                quitButton.clicked += QuitGame;
            }
        }

        void LoadLevel(string sceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        void QuitGame()
        {
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void SetupMusic()
        {
            if (menuMusicClip == null) menuMusicClip = Resources.Load<AudioClip>("Audio/Music");
            if (menuMusicClip == null) return;

            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.clip = menuMusicClip;
            source.volume = musicVolume;
            source.loop = true;
            source.spatialBlend = 0f;
            source.Play();
        }
    }
}
