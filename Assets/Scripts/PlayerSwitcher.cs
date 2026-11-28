using System.Collections;
using System.Collections.Generic;
using Blocks.Attack;
using Blocks.Character;
using Blocks.Extras;
using Blocks.GameFeel;
using Blocks.HUD;
using Blocks.Movement;
using UnityEngine;
using UnityEngine.InputSystem;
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

        int m_CurrentIndex;
        bool m_IsRestarting;
        Sprite[] m_Avatars;

        void Awake()
        {
            if (characters == null) return;

            m_Avatars = new Sprite[characters.Count];
            for (int i = 0; i < characters.Count; i++)
            {
                if (characters[i] == null) continue;
                SpriteRenderer sr = characters[i].GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null) m_Avatars[i] = sr.sprite;
            }
        }

        void Start()
        {
            if (playerHud == null) playerHud = FindAnyObjectByType<PlayerHUD>();
            if (cameraFeedback == null) cameraFeedback = FindAnyObjectByType<CameraFeedback>();
            if (levelAudio == null) levelAudio = FindAnyObjectByType<LevelAudio>();

            if (characters == null || characters.Count == 0) return;

            m_CurrentIndex = FindFirstValidIndex();
            if (m_CurrentIndex < 0) return;

            float baseJumpHeight = GetJumpHeight(characters[m_CurrentIndex]);

            for (int i = 0; i < characters.Count; i++)
            {
                BuildingBlocksCharacter c = characters[i];
                if (c == null) continue;

                if (!c.gameObject.activeSelf) c.gameObject.SetActive(true);
                bool isStandable = standableCharacters != null && standableCharacters.Count > 0
                    ? standableCharacters.Contains(c)
                    : i == 0;
                ConfigureAsNonCombatPlatformer(c, isStandable);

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
            if (m_IsRestarting) return;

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
        }

        public void SwitchToNext()
        {
            if (m_IsRestarting) return;
            if (characters == null || characters.Count < 2) return;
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

        void HandleCharacterEliminated()
        {
            if (m_IsRestarting) return;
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

            float width = Mathf.Max(0.2f, capsule.size.x * 0.85f);
            float height = Mathf.Min(0.2f, capsule.size.y * 0.25f);
            float topY = capsule.offset.y + capsule.size.y * 0.5f - 0.02f;

            // The sample Watermelon's CapsuleCollider2D is a near-flat ground sensor. Its
            // dimensions cannot locate a standable top, so use the visible fruit bounds instead.
            if (capsule.size.y < 0.2f)
            {
                SpriteRenderer sprite = c.GetComponentInChildren<SpriteRenderer>(true);
                if (sprite != null)
                {
                    Bounds bounds = sprite.bounds;
                    Vector3 top = c.transform.InverseTransformPoint(
                        new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
                    Vector3 left = c.transform.InverseTransformPoint(
                        new Vector3(bounds.min.x, bounds.max.y, bounds.center.z));
                    Vector3 right = c.transform.InverseTransformPoint(
                        new Vector3(bounds.max.x, bounds.max.y, bounds.center.z));

                    width = Mathf.Max(0.2f, Mathf.Abs(right.x - left.x) * 0.85f);
                    height = 0.2f;
                    topY = top.y - 0.02f;
                }
            }

            var platform = new GameObject("HeadPlatform");
            platform.layer = c.gameObject.layer;
            platform.transform.SetParent(c.transform, false);

            var box = platform.AddComponent<BoxCollider2D>();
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
