using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Blocks.Extras
{
    [RequireComponent(typeof(BoxCollider2D))]
    [DisallowMultipleComponent]
    public sealed class Lever : MonoBehaviour
    {
        [Header("Interaction")]
        [SerializeField, Min(0f)] float maximumMass = 1f;

        [Header("State")]
        [SerializeField] bool startsActivated;
        [SerializeField] UnityEvent<bool> onStateChanged = new UnityEvent<bool>();

        [Header("Visual")]
        [SerializeField] SpriteRenderer leverSprite;
        [SerializeField] Sprite releasedSprite;
        [SerializeField] Sprite pulledSprite;

        [Header("Audio")]
        [SerializeField] AudioClip activateClip;
        [SerializeField, Range(0f, 1f)] float activateVolume = 0.8f;

        [Header("VFX")]
        [SerializeField] GameObject activateVfxPrefab;

        readonly HashSet<Collider2D> m_InteractorsInRange = new HashSet<Collider2D>();
        bool m_IsActivated;
        AudioSource m_AudioSource;

        public bool IsActivated => m_IsActivated;
        public UnityEvent<bool> StateChanged => onStateChanged;

        void Awake()
        {
            if (activateClip == null) activateClip = Resources.Load<AudioClip>("Audio/Mechanism");
            if (activateClip != null)
            {
                m_AudioSource = GetComponent<AudioSource>();
                if (m_AudioSource == null) m_AudioSource = gameObject.AddComponent<AudioSource>();
                m_AudioSource.playOnAwake = false;
                m_AudioSource.spatialBlend = 0f;
            }
            m_IsActivated = startsActivated;
            UpdateVisual();
        }

        void Start()
        {
            onStateChanged?.Invoke(m_IsActivated);
        }

        void Reset()
        {
            BoxCollider2D range = GetComponent<BoxCollider2D>();
            range.isTrigger = true;
            range.offset = new Vector2(0f, -0.2f);
            range.size = new Vector2(1.5f, 1.2f);
        }

        void OnDisable()
        {
            m_InteractorsInRange.Clear();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.attachedRigidbody != null) m_InteractorsInRange.Add(other);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (other.attachedRigidbody != null) m_InteractorsInRange.Add(other);
        }

        void OnTriggerExit2D(Collider2D other)
        {
            m_InteractorsInRange.Remove(other);
        }

        public bool TryInteract(Rigidbody2D interactor)
        {
            if (interactor == null || interactor.mass > maximumMass || !IsInRange(interactor)) return false;

            m_IsActivated = !m_IsActivated;
            UpdateVisual();
            if (m_AudioSource != null && activateClip != null)
            {
                m_AudioSource.PlayOneShot(activateClip, activateVolume);
            }
            SpawnActivateVfx(interactor);
            onStateChanged?.Invoke(m_IsActivated);
            return true;
        }

        void SpawnActivateVfx(Rigidbody2D interactor)
        {
            if (activateVfxPrefab != null)
            {
                Instantiate(activateVfxPrefab, transform.position, activateVfxPrefab.transform.rotation);
                return;
            }

            Blocks.Movement.PlayerMovementAbility move = interactor != null
                ? interactor.GetComponentInChildren<Blocks.Movement.PlayerMovementAbility>(true)
                : FindAnyObjectByType<Blocks.Movement.PlayerMovementAbility>();
            if (move != null && move.JumpVfxPrefab != null)
            {
                Instantiate(move.JumpVfxPrefab, transform.position, move.JumpVfxPrefab.transform.rotation);
            }
        }

        bool IsInRange(Rigidbody2D interactor)
        {
            foreach (Collider2D nearby in m_InteractorsInRange)
            {
                if (nearby != null && nearby.attachedRigidbody == interactor) return true;
            }

            return false;
        }

        void UpdateVisual()
        {
            if (leverSprite != null) leverSprite.sprite = m_IsActivated ? pulledSprite : releasedSprite;
        }
    }
}
