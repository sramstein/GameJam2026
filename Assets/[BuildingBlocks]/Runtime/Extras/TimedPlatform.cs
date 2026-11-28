using UnityEngine;

namespace Blocks.Extras
{
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public sealed class TimedPlatform : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float secondsOpen = 4f;
        [SerializeField] BoxCollider2D platformCollider;
        [SerializeField] SpriteRenderer platformSprite;

        float m_TimeLeft;
        bool m_IsOpen;

        void Awake()
        {
            if (platformCollider == null) platformCollider = GetComponent<BoxCollider2D>();
            if (platformSprite == null) platformSprite = GetComponent<SpriteRenderer>();
            SetOpen(false);
        }

        void Update()
        {
            if (!m_IsOpen) return;

            m_TimeLeft -= Time.deltaTime;
            if (m_TimeLeft <= 0f) SetOpen(false);
        }

        public void ActivateFor(bool activated)
        {
            if (!activated) return;

            m_TimeLeft = secondsOpen;
            SetOpen(true);
        }

        void SetOpen(bool isOpen)
        {
            m_IsOpen = isOpen;
            if (platformCollider != null) platformCollider.enabled = isOpen;
            if (platformSprite != null) platformSprite.enabled = isOpen;
        }
    }
}
