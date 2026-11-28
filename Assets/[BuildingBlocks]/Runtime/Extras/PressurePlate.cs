using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Blocks.Extras
{
    [RequireComponent(typeof(BoxCollider2D))]
    [DisallowMultipleComponent]
    public sealed class PressurePlate : MonoBehaviour
    {
        [Header("Weight")]
        [SerializeField, Min(0f)] float minimumMass = 2f;

        [Header("Events")]
        [SerializeField] UnityEvent<bool> onStateChanged = new UnityEvent<bool>();

        [Header("Visual")]
        [SerializeField] SpriteRenderer plateSprite;
        [SerializeField] Sprite raisedSprite;
        [SerializeField] Sprite pressedSprite;

        readonly HashSet<Collider2D> m_OverlappingColliders = new HashSet<Collider2D>();
        bool m_IsPressed;

        public bool IsPressed => m_IsPressed;
        public UnityEvent<bool> StateChanged => onStateChanged;

        void Awake() => UpdateVisual();

        void Start()
        {
            onStateChanged?.Invoke(m_IsPressed);
        }

        void Reset()
        {
            BoxCollider2D sensor = GetComponent<BoxCollider2D>();
            sensor.isTrigger = true;
            sensor.offset = new Vector2(0f, 0.12f);
            sensor.size = new Vector2(1.2f, 0.36f);
        }

        void OnDisable()
        {
            m_OverlappingColliders.Clear();
            SetPressed(false);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            m_OverlappingColliders.Add(other);
            RefreshPressedState();
        }

        void OnTriggerStay2D(Collider2D other)
        {
            m_OverlappingColliders.Add(other);
            RefreshPressedState();
        }

        void OnTriggerExit2D(Collider2D other)
        {
            m_OverlappingColliders.Remove(other);
            RefreshPressedState();
        }

        void RefreshPressedState()
        {
            bool shouldBePressed = false;

            foreach (Collider2D actorCollider in m_OverlappingColliders)
            {
                if (actorCollider == null) continue;

                Rigidbody2D body = actorCollider.attachedRigidbody;
                if (body == null || body.mass < minimumMass) continue;

                shouldBePressed = true;
                break;
            }

            SetPressed(shouldBePressed);
        }

        void SetPressed(bool pressed)
        {
            if (m_IsPressed == pressed) return;

            m_IsPressed = pressed;
            UpdateVisual();
            onStateChanged?.Invoke(m_IsPressed);
        }

        void UpdateVisual()
        {
            if (plateSprite != null) plateSprite.sprite = m_IsPressed ? pressedSprite : raisedSprite;
        }
    }
}
