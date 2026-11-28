using System.Collections;
using System.Collections.Generic;
using Blocks.Attack;
using Blocks.Character;
using Blocks.Extras;
using Blocks.GameFeel;
using Blocks.HUD;
using Blocks.Movement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace Game
{
    [DisallowMultipleComponent]
    public class PlayerSwitcher : MonoBehaviour
    {
        [SerializeField] List<BuildingBlocksCharacter> characters = new();
        [SerializeField] List<BuildingBlocksCharacter> standableCharacters = new();
        [SerializeField] PlayerHUD playerHud;
        [SerializeField] CameraFeedback cameraFeedback;
        [SerializeField] LevelAudio levelAudio;
        [SerializeField] Key switchKey = Key.Tab;
        [SerializeField] float secondCharacterJumpMultiplier = 2f;
        [SerializeField] float restartDelayOnDeath = 3f;
        [SerializeField] float menuReturnDelayOnWin = 1.5f;

        int m_CurrentIndex = -1;
        bool m_IsRestarting;
        bool m_HasCompletedLevel;
        Sprite[] m_Avatars;
        WinDoor m_WinDoor;

        void Awake()
        {
            ResolveCharacters();
            if (characters == null || characters.Count == 0) return;

            m_Avatars = new Sprite[characters.Count];
            for (int i = 0; i < characters.Count; i++)
            {
                BuildingBlocksCharacter c = characters[i];
                if (c == null) continue;

                SpriteRenderer sr = c.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null) m_Avatars[i] = sr.sprite;

                bool isStandable = standableCharacters != null && standableCharacters.Count > 0
                    ? standableCharacters.Contains(c)
                    : i == 0;
                ConfigureAsNonCombatPlatformer(c, isStandable);
            }
        }

        void Start()
        {
            EnsureEventSystem();
            if (playerHud == null) playerHud = FindAnyObjectByType<PlayerHUD>();
            if (playerHud == null)
            {
                PlayerHUD hudPrefab = Resources.Load<PlayerHUD>("PlayerHUD");
                if (hudPrefab != null) playerHud = Instantiate(hudPrefab);
            }
            if (cameraFeedback == null) cameraFeedback = FindAnyObjectByType<CameraFeedback>();
            if (levelAudio == null) levelAudio = FindAnyObjectByType<LevelAudio>();
            SetupWinDoor();

            if (characters == null || characters.Count == 0) return;

            m_CurrentIndex = FindFirstValidIndex();
            if (m_CurrentIndex < 0) return;

            float baseJumpHeight = GetJumpHeight(characters[m_CurrentIndex]);

            for (int i = 0; i < characters.Count; i++)
            {
                BuildingBlocksCharacter c = characters[i];
                if (c == null) continue;

                if (!c.gameObject.activeSelf) c.gameObject.SetActive(true);

                if (i == 1 && baseJumpHeight > 0f && secondCharacterJumpMultiplier > 0f)
                {
                    SetJumpHeight(c, baseJumpHeight * secondCharacterJumpMultiplier);
                }

                if (i == m_CurrentIndex)
                {
                    c.Resume();
                }
                else
                {
                    PauseCharacter(c);
                }

                c.OnEliminated += HandleCharacterEliminated;
            }

            ApplyActiveCharacter(characters[m_CurrentIndex]);

            if (playerHud != null)
            {
                if (switchKey != Key.None)
                {
                    playerHud.SetSwitchShortcut("Switch Player", switchKey.ToString());
                }
                playerHud.SwitchCharacterRequested += SwitchToNext;
            }
        }

        void Update()
        {
            if (m_IsRestarting || m_HasCompletedLevel || m_CurrentIndex < 0) return;

            if (switchKey != Key.None && Keyboard.current != null && Keyboard.current[switchKey].wasPressedThisFrame)
            {
                SwitchToNext();
            }
        }

        void OnDestroy()
        {
            if (characters != null)
            {
                foreach (BuildingBlocksCharacter c in characters)
                {
                    if (c != null) c.OnEliminated -= HandleCharacterEliminated;
                }
            }

            if (playerHud != null)
            {
                playerHud.SwitchCharacterRequested -= SwitchToNext;
            }

            if (m_WinDoor != null)
            {
                m_WinDoor.Opened -= HandleWinDoorOpened;
            }
        }

        public void SwitchToNext()
        {
            if (m_IsRestarting || m_HasCompletedLevel) return;
            if (characters == null || characters.Count < 2) return;
            if (m_CurrentIndex < 0 || m_CurrentIndex >= characters.Count) return;
            if (playerHud != null && playerHud.IsPaused) return;

            BuildingBlocksCharacter current = characters[m_CurrentIndex];
            if (current != null && current.IsEliminated) return;

            int nextIndex = FindNextValidIndex(m_CurrentIndex);
            if (nextIndex < 0 || nextIndex == m_CurrentIndex) return;

            BuildingBlocksCharacter next = characters[nextIndex];
            if (next.IsEliminated) return;

            if (current != null) PauseCharacter(current);

            if (!next.gameObject.activeSelf) next.gameObject.SetActive(true);
            next.Resume();

            m_CurrentIndex = nextIndex;
            ApplyActiveCharacter(next);
        }

        void ResolveCharacters()
        {
            if (standableCharacters != null) standableCharacters.RemoveAll(s => s == null);

            if (characters == null) characters = new List<BuildingBlocksCharacter>();
            characters.RemoveAll(c => c == null);
            if (characters.Count > 0) return;

            BuildingBlocksCharacter[] found = FindObjectsByType<BuildingBlocksCharacter>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            BuildingBlocksCharacter watermelon = null;
            BuildingBlocksCharacter strawberry = null;
            var others = new List<BuildingBlocksCharacter>();

            foreach (BuildingBlocksCharacter c in found)
            {
                if (c == null || !c.CompareTag("Player")) continue;
                if (c.name == "Watermelon" && watermelon == null) watermelon = c;
                else if (c.name == "Strawberry" && strawberry == null) strawberry = c;
                else others.Add(c);
            }

            if (watermelon != null) characters.Add(watermelon);
            if (strawberry != null) characters.Add(strawberry);
            characters.AddRange(others);
        }

        void HandleCharacterEliminated()
        {
            if (m_IsRestarting || m_HasCompletedLevel) return;
            m_IsRestarting = true;

            if (characters != null)
            {
                foreach (BuildingBlocksCharacter c in characters)
                {
                    if (c != null) PauseCharacter(c);
                }
            }

            StartCoroutine(RestartLevelRoutine());
        }

        void SetupWinDoor()
        {
            m_WinDoor = FindAnyObjectByType<WinDoor>();
            if (m_WinDoor == null && TryGetDefaultWinDoorPosition(SceneManager.GetActiveScene().name, out Vector3 exitPos))
            {
                WinDoor prefab = Resources.Load<WinDoor>("WinDoor");
                if (prefab != null)
                {
                    m_WinDoor = Instantiate(prefab, exitPos, Quaternion.identity);
                }
            }

            if (m_WinDoor != null)
            {
                m_WinDoor.Opened += HandleWinDoorOpened;
            }
        }

        void HandleWinDoorOpened()
        {
            if (m_IsRestarting || m_HasCompletedLevel) return;
            m_HasCompletedLevel = true;

            LevelProgress.CompleteScene(SceneManager.GetActiveScene().name);
            StartCoroutine(CompleteLevelRoutine());
        }

        IEnumerator CompleteLevelRoutine()
        {
            if (menuReturnDelayOnWin > 0f)
            {
                yield return new WaitForSeconds(menuReturnDelayOnWin);
            }

            Time.timeScale = 1f;
            HitStop.IsSuspended = false;
            SceneManager.LoadScene("MainMenu");
        }

        static bool TryGetDefaultWinDoorPosition(string sceneName, out Vector3 position)
        {
            switch (sceneName)
            {
                case "Map1_Room01_PressurePlate":
                case "Map1_Room06_Fan":
                    position = new Vector3(29.7f, 2f, 0f);
                    return true;
                case "Map1_Room02_ElevatorCombo":
                    position = new Vector3(29.7f, 8f, 0f);
                    return true;
                case "Map1_Room03_TimedPlatform":
                    position = new Vector3(29.7f, 5f, 0f);
                    return true;
                case "Map1_Room04_Crate":
                case "Map1_Room05_Lever":
                    position = new Vector3(29.7f, 6f, 0f);
                    return true;
                case "Map1_Room07_Counterweight":
                    position = new Vector3(29.7f, 9f, 0f);
                    return true;
                default:
                    position = default;
                    return false;
            }
        }

        IEnumerator RestartLevelRoutine()
        {
            if (restartDelayOnDeath > 0f)
            {
                yield return new WaitForSeconds(restartDelayOnDeath);
            }

            Time.timeScale = 1f;
            HitStop.IsSuspended = false;

            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.buildIndex >= 0) SceneManager.LoadScene(activeScene.buildIndex);
            else SceneManager.LoadScene(activeScene.name);
        }

        void PauseCharacter(BuildingBlocksCharacter c)
        {
            c.Pause();
            foreach (PlayerMovementAbility movement in c.GetComponentsInChildren<PlayerMovementAbility>(true))
            {
                movement.ResetHorizontalSpeed();
            }
        }

        void ConfigureAsNonCombatPlatformer(BuildingBlocksCharacter c, bool isStandable)
        {
            c.IsAttackEnabled = false;
            c.IgnoreCombatDamage = true;
            c.CanBeStoodOn = isStandable;
            if (isStandable) EnsureFlatHeadPlatform(c);

            foreach (PlayerAttackAbility attack in c.GetComponentsInChildren<PlayerAttackAbility>(true))
            {
                attack.enabled = false;
            }

            foreach (AttackFeedback feedback in c.GetComponentsInChildren<AttackFeedback>(true))
            {
                feedback.enabled = false;
            }

            foreach (PlayerMovementAbility movement in c.GetComponentsInChildren<PlayerMovementAbility>(true))
            {
                movement.DisableStaminaCost();
            }
        }

        static float GetJumpHeight(BuildingBlocksCharacter c)
        {
            if (c == null) return 0f;
            PlayerMovementAbility movement = c.GetComponentInChildren<PlayerMovementAbility>(true);
            return movement != null ? movement.JumpHeight : 0f;
        }

        static void SetJumpHeight(BuildingBlocksCharacter c, float height)
        {
            if (c == null) return;
            foreach (PlayerMovementAbility movement in c.GetComponentsInChildren<PlayerMovementAbility>(true))
            {
                movement.JumpHeight = height;
            }
        }

        static void EnsureFlatHeadPlatform(BuildingBlocksCharacter c)
        {
            if (c.transform.Find("HeadPlatform") != null) return;

            CapsuleCollider2D capsule = c.GetComponent<CapsuleCollider2D>();
            if (capsule == null) return;

            var platform = new GameObject("HeadPlatform");
            platform.layer = c.gameObject.layer;
            platform.transform.SetParent(c.transform, false);

            var box = platform.AddComponent<BoxCollider2D>();
            float width = Mathf.Max(0.2f, capsule.size.x);
            float height = Mathf.Min(0.2f, capsule.size.y * 0.25f);
            float topY = capsule.offset.y + capsule.size.y * 0.5f + 0.01f;
            box.size = new Vector2(width, height);
            box.offset = new Vector2(capsule.offset.x, topY - height * 0.5f);
        }

        void ApplyActiveCharacter(BuildingBlocksCharacter target)
        {
            if (cameraFeedback != null) cameraFeedback.SetTarget(target.transform);
            if (playerHud != null)
            {
                playerHud.SetCharacter(target);
                if (m_Avatars != null && m_CurrentIndex >= 0 && m_CurrentIndex < m_Avatars.Length)
                {
                    playerHud.SetAvatar(m_Avatars[m_CurrentIndex]);
                }
                UpdateButtonLabel();
            }
            if (levelAudio != null) levelAudio.SetPlayer(target);
        }

        void UpdateButtonLabel()
        {
            if (playerHud == null) return;

            int nextIndex = FindNextValidIndex(m_CurrentIndex);
            if (nextIndex < 0 || nextIndex == m_CurrentIndex)
            {
                playerHud.SetSwitchButtonLabel("Changer de perso");
                return;
            }

            playerHud.SetSwitchButtonLabel($"Changer -> {characters[nextIndex].name}");
        }

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;

            GameObject prefab = Resources.Load<GameObject>("EventSystem");
            if (prefab != null)
            {
                Instantiate(prefab);
                return;
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        int FindFirstValidIndex()
        {
            for (int i = 0; i < characters.Count; i++)
            {
                if (characters[i] != null) return i;
            }
            return -1;
        }

        int FindNextValidIndex(int fromIndex)
        {
            for (int offset = 1; offset <= characters.Count; offset++)
            {
                int candidate = (fromIndex + offset) % characters.Count;
                if (characters[candidate] != null) return candidate;
            }
            return -1;
        }
    }
}
