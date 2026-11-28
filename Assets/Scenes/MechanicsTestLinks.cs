using Blocks.Character;
using Blocks.Extras;
using UnityEngine;

namespace Game
{
    public sealed class MechanicsTestLinks : MonoBehaviour
    {
        BuildingBlocksCharacter m_Strawberry;
        Lever m_Lever;

        void Start()
        {
            m_Strawberry = GameObject.Find("Strawberry").GetComponent<BuildingBlocksCharacter>();
            m_Lever = GameObject.Find("Lever").GetComponent<Lever>();

            PuzzleDoor door = GameObject.Find("PuzzleDoor").GetComponent<PuzzleDoor>();
            TimedPlatform platform = GameObject.Find("TimedPlatform").GetComponent<TimedPlatform>();
            KeyPickup key = GameObject.Find("KeyPickup").GetComponent<KeyPickup>();

            GameObject.Find("Door Plate").GetComponent<PressurePlate>().StateChanged.AddListener(door.SetOpen);
            GameObject.Find("Timer Plate").GetComponent<PressurePlate>().StateChanged.AddListener(platform.ActivateFor);
            key.OnCollected.AddListener(door.Unlock);
            m_Lever.StateChanged.AddListener(platform.ActivateFor);
            m_Strawberry.OnJump += ActivateLever;
        }

        void OnDestroy()
        {
            if (m_Strawberry != null) m_Strawberry.OnJump -= ActivateLever;
        }

        void ActivateLever()
        {
            m_Lever.TryInteract(m_Strawberry.GetComponent<Rigidbody2D>());
        }
    }
}
