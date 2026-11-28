using UnityEngine;
using UnityEngine.Events;

namespace Blocks.Extras
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class KeyPickup : MonoBehaviour
    {
        [SerializeField] UnityEvent onCollected = new UnityEvent();
        bool m_IsCollected;

        public UnityEvent OnCollected => onCollected;

        void OnTriggerEnter2D(Collider2D other)
        {
            Rigidbody2D body = other.attachedRigidbody;
            if (m_IsCollected || body == null || !body.CompareTag("Player")) return;

            m_IsCollected = true;
            onCollected?.Invoke();
            gameObject.SetActive(false);
        }

        void Reset()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }
    }
}
