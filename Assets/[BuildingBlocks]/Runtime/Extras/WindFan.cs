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

        [Header("VFX")]
        [SerializeField] Material windParticleMaterial;
        [SerializeField, Min(1f)] float windParticleRate = 18f;
        [SerializeField] Color windParticleColor = new Color(0.88f, 0.96f, 1f, 0.55f);

        AudioSource m_AudioSource;
        ParticleSystem m_WindParticles;

        void Awake()
        {
            SetupAudio();
            SetupParticles();
        }

        void SetupAudio()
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

        void SetupParticles()
        {
            Material mat = windParticleMaterial;
            if (mat == null)
            {
                var move = FindAnyObjectByType<Blocks.Movement.PlayerMovementAbility>();
                if (move != null && move.JumpVfxPrefab != null)
                {
                    var jumpRenderer = move.JumpVfxPrefab.GetComponent<ParticleSystemRenderer>();
                    if (jumpRenderer != null) mat = jumpRenderer.sharedMaterial;
                }
            }
            if (mat == null) return;

            BoxCollider2D zone = GetComponent<BoxCollider2D>();
            if (zone == null) return;

            var child = new GameObject("WindParticles");
            child.transform.SetParent(transform, false);
            float dirSign = windForce.y >= 0f ? 1f : -1f;
            float spawnY = zone.offset.y - dirSign * zone.size.y * 0.45f;
            child.transform.localPosition = new Vector3(zone.offset.x, spawnY, 0f);

            m_WindParticles = child.AddComponent<ParticleSystem>();
            float speed = Mathf.Clamp(Mathf.Abs(windForce.y) * 0.25f, 2.5f, 7f);
            float lifetime = Mathf.Max(0.25f, (zone.size.y * 0.9f) / speed);

            ParticleSystem.MainModule main = m_WindParticles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startSpeed = 0f;
            main.startLifetime = lifetime;
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.45f);
            main.startColor = windParticleColor;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 64;

            ParticleSystem.EmissionModule emission = m_WindParticles.emission;
            emission.enabled = true;
            emission.rateOverTime = windParticleRate;

            ParticleSystem.ShapeModule shape = m_WindParticles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(Mathf.Max(0.2f, zone.size.x * 0.85f), 0.1f, 0.1f);

            ParticleSystem.VelocityOverLifetimeModule velocity = m_WindParticles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            velocity.y = new ParticleSystem.MinMaxCurve(dirSign * speed * 0.85f, dirSign * speed * 1.15f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            ParticleSystem.ColorOverLifetimeModule colorOverLife = m_WindParticles.colorOverLifetime;
            colorOverLife.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.75f, 0.7f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLife.color = gradient;

            ParticleSystemRenderer renderer = child.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = 5;
        }

        void OnEnable()
        {
            if (m_AudioSource != null && m_AudioSource.clip != null && !m_AudioSource.isPlaying)
            {
                m_AudioSource.Play();
            }
            if (m_WindParticles != null && !m_WindParticles.isPlaying)
            {
                m_WindParticles.Play();
            }
        }

        void OnDisable()
        {
            if (m_AudioSource != null && m_AudioSource.isPlaying)
            {
                m_AudioSource.Stop();
            }
            if (m_WindParticles != null && m_WindParticles.isPlaying)
            {
                m_WindParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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
