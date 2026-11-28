using Blocks.Character;
using UnityEngine;

namespace Blocks.Extras
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class WindFan : MonoBehaviour
    {
        [SerializeField, Min(0f)] float maximumMass = 1f;
        [SerializeField] Vector2 windForce = new Vector2(0f, 20f);
        [SerializeField] AudioClip windLoopClip;
        [SerializeField, Range(0f, 1f)] float windVolume = 0.5f;

        AudioSource m_AudioSource;

        void Awake()
        {
            if (windLoopClip == null) windLoopClip = Resources.Load<AudioClip>("Audio/Fan");
            if (windLoopClip == null) return;

            m_AudioSource = GetComponent<AudioSource>();
            if (m_AudioSource == null) m_AudioSource = gameObject.AddComponent<AudioSource>();
            m_AudioSource.clip = windLoopClip;
            m_AudioSource.volume = windVolume;
            m_AudioSource.loop = true;
            m_AudioSource.playOnAwake = false;
            m_AudioSource.spatialBlend = 0f;
        }

        void OnEnable()
        {
            if (m_AudioSource != null && m_AudioSource.clip != null && !m_AudioSource.isPlaying)
            {
                m_AudioSource.Play();
            }
        }

        void OnDisable()
        {
            if (m_AudioSource != null && m_AudioSource.isPlaying)
            {
                m_AudioSource.Stop();
            }
        }

        void Reset()
        {
            BoxCollider2D zone = GetComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.offset = new Vector2(0f, 1.2f);
            zone.size = new Vector2(1.5f, 3f);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            Rigidbody2D body = other.attachedRigidbody;
            if (body == null || body.mass > maximumMass) return;

            BuildingBlocksCharacter character = body.GetComponent<BuildingBlocksCharacter>();
            if (character != null)
            {
                if (windForce.y > 0f && character.IsTouchingCeiling) return;

                character.SetVerticalVelocity(
                    character.VerticalVelocity + windForce.y / body.mass * Time.fixedDeltaTime);
                return;
            }

            body.AddForce(windForce, ForceMode2D.Force);
        }
    }
}
