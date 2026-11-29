using System;
using Blocks.Character;
using Blocks.Movement;
using UnityEngine;

namespace Game
{
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class FruitCollectible : MonoBehaviour
    {
        [SerializeField] SpriteRenderer iconRenderer;
        [SerializeField] Sprite watermelonSprite;
        [SerializeField] Sprite strawberrySprite;
        [SerializeField] float bobAmplitude = 0.14f;
        [SerializeField] float bobSpeed = 3.2f;

        public event Action<FruitCollectible> Collected;

        Vector3 m_BasePosition;
        Vector3 m_BaseScale;
        float m_Phase;
        bool m_IsCollected;

        void Awake()
        {
            if (iconRenderer == null) iconRenderer = GetComponentInChildren<SpriteRenderer>();
            m_BasePosition = transform.position;
            m_BaseScale = transform.localScale;
            m_Phase = (transform.position.x + transform.position.y) * 0.7f;
        }

        public void Configure(bool useWatermelonSprite)
        {
            if (iconRenderer == null) iconRenderer = GetComponentInChildren<SpriteRenderer>();
            if (iconRenderer == null) return;

            Sprite chosen = useWatermelonSprite ? watermelonSprite : strawberrySprite;
            if (chosen != null) iconRenderer.sprite = chosen;
        }

        void Update()
        {
            if (m_IsCollected) return;

            float wave = Mathf.Sin(Time.time * bobSpeed + m_Phase);
            transform.position = m_BasePosition + new Vector3(0f, wave * bobAmplitude, 0f);
            float pulse = 1f + 0.08f * Mathf.Cos(Time.time * bobSpeed * 1.5f + m_Phase);
            transform.localScale = m_BaseScale * pulse;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (m_IsCollected) return;

            BuildingBlocksCharacter character = other.GetComponentInParent<BuildingBlocksCharacter>();
            if (character == null || character.IsEliminated || !character.CompareTag("Player")) return;

            m_IsCollected = true;
            PlayerMovementAbility move = character.GetComponentInChildren<PlayerMovementAbility>(true);
            if (move != null && move.JumpVfxPrefab != null)
            {
                GameObject vfx = Instantiate(move.JumpVfxPrefab.gameObject, transform.position, move.JumpVfxPrefab.transform.rotation);
                vfx.transform.localScale = move.JumpVfxPrefab.transform.localScale * 0.85f;
            }

            Collected?.Invoke(this);
            gameObject.SetActive(false);
        }

        void Reset()
        {
            CircleCollider2D trigger = GetComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.45f;
        }
    }
}
