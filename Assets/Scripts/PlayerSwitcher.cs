using System;
using System.Collections;
using System.Collections.Generic;
using Blocks.Attack;
using Blocks.Audio;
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
        [SerializeField] Key restartKey = Key.R;
        [SerializeField] float secondCharacterJumpMultiplier = 1.35f;
        [SerializeField] float restartDelayOnDeath = 3f;
        [SerializeField] float menuReturnDelayOnWin = 1.5f;
        [SerializeField] string cratePusherName = "Watermelon";
        [SerializeField] AudioClip switchCharacterClip;
        [SerializeField] AudioClip musicClip;
        [SerializeField] AudioClip deathClip;
        [SerializeField] AudioClip winClip;
        [SerializeField, Range(0f, 1f)] float sfxVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] float musicVolume = 0.6f;
        [SerializeField] GameObject switchVfxPrefab;
        [SerializeField] GameObject deathVfxPrefab;
        [SerializeField] GameObject exitVfxPrefab;

        struct CrateState
        {
            public Rigidbody2D Body;
            public RigidbodyConstraints2D DefaultConstraints;
        }

        int m_CurrentIndex = -1;
        bool m_IsRestarting;
        bool m_HasCompletedLevel;
        Sprite[] m_Avatars;
        AudioSource m_SfxSource;
        AudioSource m_MusicSource;
        OneShotVfx m_DefaultPuffVfx;
        int m_CollectedFruits;
        int m_TotalFruits;
        readonly List<FruitCollectible> m_Collectibles = new();
        readonly List<CrateState> m_Crates = new();

        void Awake()
        {
            ResolveCharacters();
            if (characters == null || characters.Count == 0) return;

            m_Avatars = new Sprite[characters.Count];
            for (int i = 0; i < characters.Count; i++)
            {
                BuildingBlocksCharacter c = characters[i];
                if (c == null) continue;

                if (m_DefaultPuffVfx == null)
                {
                    PlayerMovementAbility move = c.GetComponentInChildren<PlayerMovementAbility>(true);
                    if (move != null) m_DefaultPuffVfx = move.JumpVfxPrefab;
                }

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
            SetupAudio();
            FruitExit.AllReached += HandleExitsReached;
            CachePushableCrates();
            SetupFruitCollectibles();

            if (characters == null || characters.Count == 0) return;

            m_CurrentIndex = FindFirstValidIndex();
            if (m_CurrentIndex < 0) return;

            float baseJumpHeight = GetJumpHeight(characters[m_CurrentIndex]);

            for (int i = 0; i < characters.Count; i++)
            {
                BuildingBlocksCharacter c = characters[i];
                if (c == null) continue;

                if (m_DefaultPuffVfx == null)
                {
                    PlayerMovementAbility move = c.GetComponentInChildren<PlayerMovementAbility>(true);
                    if (move != null) m_DefaultPuffVfx = move.JumpVfxPrefab;
                }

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
                if (restartKey != Key.None)
                {
                    playerHud.SetRestartShortcut("Recommencer", restartKey.ToString());
                }
                playerHud.SwitchCharacterRequested += SwitchToNext;
                playerHud.RestartRequested += RestartLevel;
                playerHud.SetFruitCount(m_CollectedFruits, m_TotalFruits);
            }
        }

        void Update()
        {
            if (m_IsRestarting || m_HasCompletedLevel || m_CurrentIndex < 0) return;

            if (switchKey != Key.None && Keyboard.current != null && Keyboard.current[switchKey].wasPressedThisFrame)
            {
                SwitchToNext();
            }

            if (restartKey != Key.None && Keyboard.current != null && Keyboard.current[restartKey].wasPressedThisFrame &&
                (playerHud == null || !playerHud.IsPaused))
            {
                RestartLevel();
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
                playerHud.RestartRequested -= RestartLevel;
            }

            foreach (FruitCollectible collectible in m_Collectibles)
            {
                if (collectible != null) collectible.Collected -= HandleFruitCollected;
            }

            FruitExit.AllReached -= HandleExitsReached;
        }

        public void RestartLevel()
        {
            if (m_IsRestarting || m_HasCompletedLevel) return;
            m_IsRestarting = true;
            Time.timeScale = 1f;
            HitStop.IsSuspended = false;

            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.buildIndex >= 0) SceneManager.LoadScene(activeScene.buildIndex);
            else SceneManager.LoadScene(activeScene.name);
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
            if (current != null) SpawnPuffVfx(switchVfxPrefab, current.transform.position, 0.7f);
            SpawnPuffVfx(switchVfxPrefab, next.transform.position, 1.15f);
            if (m_SfxSource != null && switchCharacterClip != null)
            {
                m_SfxSource.PlayOneShot(switchCharacterClip, sfxVolume);
            }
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
            UpdateCratePushAccess(null);

            if (levelAudio == null)
            {
                if (m_MusicSource != null && m_MusicSource.isPlaying) m_MusicSource.Stop();
                if (m_SfxSource != null && deathClip != null) m_SfxSource.PlayOneShot(deathClip, sfxVolume);
            }

            if (characters != null)
            {
                foreach (BuildingBlocksCharacter c in characters)
                {
                    if (c == null) continue;
                    if (c.IsEliminated) SpawnPuffVfx(deathVfxPrefab, c.transform.position, 1.8f);
                    PauseCharacter(c);
                }
            }

            StartCoroutine(RestartLevelRoutine());
        }

        void HandleExitsReached()
        {
            if (m_IsRestarting || m_HasCompletedLevel) return;
            m_HasCompletedLevel = true;
            UpdateCratePushAccess(null);

            if (m_SfxSource != null && winClip != null)
            {
                AudioHelper.WarmUp(winClip);
                m_SfxSource.PlayOneShot(winClip, sfxVolume);
            }

            if (characters != null)
            {
                foreach (BuildingBlocksCharacter c in characters)
                {
                    if (c == null) continue;
                    PauseCharacter(c);
                    c.NotifyVictory();
                    SpawnPuffVfx(exitVfxPrefab, c.transform.position, 1.5f);
                }
            }

            string sceneName = SceneManager.GetActiveScene().name;
            string subtitle = sceneName == "Map1_Room10_GrandFinal3"
                ? "Felicitations ! Jeu termine !"
                : "Niveau suivant debloque !";
            if (m_TotalFruits > 0)
            {
                subtitle += $"  ({m_CollectedFruits}/{m_TotalFruits} fruits)";
            }
            if (playerHud != null)
            {
                playerHud.ShowVictory("NIVEAU REUSSI !", subtitle);
            }

            LevelProgress.CompleteScene(sceneName);
            LevelProgress.RecordCollectedFruits(sceneName, m_CollectedFruits);
            StartCoroutine(CompleteLevelRoutine());
        }

        void SpawnPuffVfx(GameObject customPrefab, Vector3 position, float scale = 1f)
        {
            GameObject prefab = customPrefab != null
                ? customPrefab
                : (m_DefaultPuffVfx != null ? m_DefaultPuffVfx.gameObject : null);
            if (prefab == null) return;

            GameObject instance = Instantiate(prefab, position, prefab.transform.rotation);
            if (!Mathf.Approximately(scale, 1f))
            {
                instance.transform.localScale = prefab.transform.localScale * scale;
            }
        }

        IEnumerator CompleteLevelRoutine()
        {
            float duration = Mathf.Max(menuReturnDelayOnWin, 2.2f, winClip != null ? winClip.length : 0f);
            var visuals = new List<(Transform target, Vector3 basePos, Vector3 baseScale, Quaternion baseRot, float tiltSign)>();

            if (characters != null)
            {
                for (int i = 0; i < characters.Count; i++)
                {
                    BuildingBlocksCharacter c = characters[i];
                    if (c == null) continue;
                    SpriteRenderer sr = c.GetComponentInChildren<SpriteRenderer>(true);
                    Transform visualTransform = sr != null ? sr.transform : c.transform;
                    visuals.Add((
                        visualTransform,
                        visualTransform.localPosition,
                        visualTransform.localScale,
                        visualTransform.localRotation,
                        i % 2 == 0 ? 1f : -1f));
                }
            }

            Camera mainCam = Camera.main;
            float baseOrtho = mainCam != null && mainCam.orthographic ? mainCam.orthographicSize : 0f;
            float targetOrtho = baseOrtho * 0.9f;
            bool burst2Done = false;
            bool burst3Done = false;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float danceT = Mathf.Clamp01(elapsed / 1.5f);
                float bounce = Mathf.Abs(Mathf.Sin(danceT * Mathf.PI * 2.5f)) * (1f - danceT * 0.35f);
                float tilt = Mathf.Sin(danceT * Mathf.PI * 5f) * 9f * (1f - danceT * 0.4f);

                for (int i = 0; i < visuals.Count; i++)
                {
                    var v = visuals[i];
                    if (v.target == null) continue;

                    float yOffset = bounce * 0.45f;
                    float stretch = bounce * 0.14f;
                    v.target.localPosition = v.basePos + new Vector3(0f, yOffset, 0f);
                    v.target.localScale = new Vector3(
                        v.baseScale.x * (1f - stretch * 0.5f),
                        v.baseScale.y * (1f + stretch),
                        v.baseScale.z);
                    v.target.localRotation = v.baseRot * Quaternion.Euler(0f, 0f, tilt * v.tiltSign);
                }

                if (mainCam != null && mainCam.orthographic && baseOrtho > 0f)
                {
                    float zoomT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.65f));
                    mainCam.orthographicSize = Mathf.Lerp(baseOrtho, targetOrtho, zoomT);
                }

                if (!burst2Done && elapsed >= 0.35f)
                {
                    burst2Done = true;
                    TriggerCelebrationBursts(1.25f);
                }
                if (!burst3Done && elapsed >= 0.8f)
                {
                    burst3Done = true;
                    TriggerCelebrationBursts(1.4f);
                }

                yield return null;
            }

            Time.timeScale = 1f;
            HitStop.IsSuspended = false;
            SceneManager.LoadScene("MainMenu");
        }

        void TriggerCelebrationBursts(float scale)
        {
            if (characters == null) return;
            foreach (BuildingBlocksCharacter c in characters)
            {
                if (c != null) SpawnPuffVfx(exitVfxPrefab, c.transform.position, scale);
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
            UpdateCratePushAccess(target);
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

        void SetupFruitCollectibles()
        {
            m_Collectibles.Clear();
            m_CollectedFruits = 0;

            FruitCollectible[] existing = FindObjectsByType<FruitCollectible>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);

            if (existing.Length > 0)
            {
                m_Collectibles.AddRange(existing);
            }
            else if (TryGetDefaultCollectiblePositions(SceneManager.GetActiveScene().name, out Vector3[] positions))
            {
                FruitCollectible prefab = Resources.Load<FruitCollectible>("FruitCollectible");
                if (prefab != null)
                {
                    for (int i = 0; i < positions.Length; i++)
                    {
                        FruitCollectible spawned = Instantiate(prefab, positions[i], Quaternion.identity);
                        spawned.Configure(i % 2 == 0);
                        m_Collectibles.Add(spawned);
                    }
                }
            }

            m_TotalFruits = m_Collectibles.Count;
            foreach (FruitCollectible collectible in m_Collectibles)
            {
                if (collectible != null) collectible.Collected += HandleFruitCollected;
            }
        }

        void HandleFruitCollected(FruitCollectible collectible)
        {
            m_CollectedFruits++;
            if (playerHud != null)
            {
                playerHud.SetFruitCount(m_CollectedFruits, m_TotalFruits);
            }
        }

        static bool TryGetDefaultCollectiblePositions(string sceneName, out Vector3[] positions)
        {
            switch (sceneName)
            {
                case "Map1_Room01_PressurePlate":
                    positions = new[] { new Vector3(4.5f, 3.2f, 0f), new Vector3(16.0f, 4.8f, 0f), new Vector3(25.0f, 3.2f, 0f) };
                    return true;
                case "Map1_Room02_ElevatorCombo":
                    positions = new[] { new Vector3(3.5f, 3.2f, 0f), new Vector3(15.5f, 5.2f, 0f), new Vector3(25.0f, 9.2f, 0f) };
                    return true;
                case "Map1_Room03_TimedPlatform":
                    positions = new[] { new Vector3(12.5f, 2.2f, 0f), new Vector3(16.5f, 6.2f, 0f), new Vector3(26.0f, 6.2f, 0f) };
                    return true;
                case "Map1_Room04_Crate":
                    positions = new[] { new Vector3(8.5f, 3.2f, 0f), new Vector3(3.5f, 11.2f, 0f), new Vector3(26.5f, 8.2f, 0f) };
                    return true;
                case "Map1_Room05_Lever":
                    positions = new[] { new Vector3(3.0f, 3.2f, 0f), new Vector3(3.5f, 8.2f, 0f), new Vector3(27.5f, 7.2f, 0f) };
                    return true;
                case "Map1_Room06_Fan":
                    positions = new[] { new Vector3(9.5f, 7.5f, 0f), new Vector3(16.5f, 14.2f, 0f), new Vector3(26.5f, 3.2f, 0f) };
                    return true;
                case "Map1_Room07_Counterweight":
                    positions = new[] { new Vector3(9.0f, 2.5f, 0f), new Vector3(16.0f, 7.2f, 0f), new Vector3(29.5f, 10.2f, 0f) };
                    return true;
                case "Map1_Room08_GrandFinal":
                    positions = new[] { new Vector3(3.0f, 3.2f, 0f), new Vector3(18.0f, 13.2f, 0f), new Vector3(45.0f, 22.2f, 0f) };
                    return true;
                case "Map1_Room09_GrandFinal2":
                    positions = new[] { new Vector3(12.5f, 9.2f, 0f), new Vector3(28.5f, 14.2f, 0f), new Vector3(11.5f, 21.2f, 0f) };
                    return true;
                case "Map1_Room10_GrandFinal3":
                    positions = new[] { new Vector3(20.5f, 8.2f, 0f), new Vector3(45.0f, 14.2f, 0f), new Vector3(11.5f, 21.2f, 0f) };
                    return true;
                default:
                    positions = null;
                    return false;
            }
        }

        void SetupAudio()
        {
            if (switchCharacterClip == null) switchCharacterClip = Resources.Load<AudioClip>("Audio/Switch");
            if (musicClip == null) musicClip = Resources.Load<AudioClip>("Audio/Music");
            if (deathClip == null) deathClip = Resources.Load<AudioClip>("Audio/Death");
            if (winClip == null) winClip = Resources.Load<AudioClip>("Audio/Win");

            if (switchCharacterClip != null || deathClip != null || winClip != null)
            {
                m_SfxSource = gameObject.AddComponent<AudioSource>();
                m_SfxSource.playOnAwake = false;
                m_SfxSource.spatialBlend = 0f;
            }

            if (levelAudio == null && musicClip != null)
            {
                m_MusicSource = gameObject.AddComponent<AudioSource>();
                m_MusicSource.clip = musicClip;
                m_MusicSource.volume = musicVolume;
                m_MusicSource.loop = true;
                m_MusicSource.spatialBlend = 0f;
                m_MusicSource.Play();
            }
        }

        void CachePushableCrates()
        {
            m_Crates.Clear();
            Rigidbody2D[] bodies = FindObjectsByType<Rigidbody2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Rigidbody2D body in bodies)
            {
                if (body == null || body.bodyType != RigidbodyType2D.Dynamic) continue;
                if (body.name.IndexOf("Crate", StringComparison.OrdinalIgnoreCase) < 0) continue;

                m_Crates.Add(new CrateState
                {
                    Body = body,
                    DefaultConstraints = body.constraints & ~RigidbodyConstraints2D.FreezePositionX
                });
            }
        }

        void UpdateCratePushAccess(BuildingBlocksCharacter activeCharacter)
        {
            bool canPush = activeCharacter != null &&
                           string.Equals(activeCharacter.name, cratePusherName, StringComparison.OrdinalIgnoreCase);

            for (int i = 0; i < m_Crates.Count; i++)
            {
                CrateState state = m_Crates[i];
                if (state.Body == null) continue;

                if (canPush)
                {
                    state.Body.constraints = state.DefaultConstraints;
                }
                else
                {
                    Vector2 v = state.Body.linearVelocity;
                    if (!Mathf.Approximately(v.x, 0f))
                    {
                        state.Body.linearVelocity = new Vector2(0f, v.y);
                    }
                    state.Body.constraints = state.DefaultConstraints | RigidbodyConstraints2D.FreezePositionX;
                }
            }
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
