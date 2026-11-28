using UnityEngine;

namespace Blocks.Extras
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class PuzzleDoor : MonoBehaviour
    {
        [SerializeField] BoxCollider2D doorCollider;
        [SerializeField] SpriteRenderer doorSprite;
        [SerializeField] Sprite closedSprite;
        [SerializeField] Sprite openSprite;
        [SerializeField] bool requiresKey = true;

        bool m_HasKey;
        bool m_WantsOpen = true;

        void Awake()
        {
            if (doorCollider == null) doorCollider = GetComponent<BoxCollider2D>();
            if (doorSprite == null) doorSprite = GetComponent<SpriteRenderer>();
            m_HasKey = !requiresKey;
            Refresh();
        }

        public void SetOpen(bool wantsOpen)
        {
            m_WantsOpen = wantsOpen;
            Refresh();
        }

        public void Unlock()
        {
            m_HasKey = true;
            Refresh();
        }

        void Refresh()
        {
            bool isOpen = m_HasKey && m_WantsOpen;
            if (doorCollider != null) doorCollider.enabled = !isOpen;
            if (doorSprite != null)
            {
                doorSprite.enabled = true;
                doorSprite.sprite = isOpen ? openSprite : closedSprite;
            }
        }
    }
}
