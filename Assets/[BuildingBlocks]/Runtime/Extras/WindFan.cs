using Blocks.Character;
using UnityEngine;

namespace Blocks.Extras
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class WindFan : MonoBehaviour
    {
        [SerializeField, Min(0f)] float maximumMass = 1f;
        [SerializeField] Vector2 windForce = new Vector2(0f, 20f);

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
