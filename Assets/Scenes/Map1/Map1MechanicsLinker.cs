using System.Collections.Generic;
using Blocks.Character;
using Blocks.Extras;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game
{
    public sealed class Map1MechanicsLinker : MonoBehaviour
    {
        BuildingBlocksCharacter m_Strawberry;
        Lever[] m_Levers;

        void Start()
        {
            Scene scene = gameObject.scene;
            m_Strawberry = FindByName<BuildingBlocksCharacter>(scene, "Strawberry");
            PuzzleDoor[] doors = FindInScene<PuzzleDoor>(scene);
            KeyPickup[] keys = FindInScene<KeyPickup>(scene);
            PressurePlate[] plates = FindInScene<PressurePlate>(scene);
            TimedPlatform[] platforms = FindInScene<TimedPlatform>(scene);
            m_Levers = FindInScene<Lever>(scene);

            foreach (PuzzleDoor door in doors)
            {
                FindById(keys, GetId(door.name))?.OnCollected.AddListener(door.Unlock);
                PressurePlate plate = FindPlate(plates, GetId(door.name), "DoorPlate_")
                                      ?? FindPlate(plates, GetId(door.name), "CounterweightPlate_");
                if (plate != null)
                {
                    plate.StateChanged.AddListener(door.SetOpen);
                    door.SetOpen(plate.IsPressed);
                }
            }

            foreach (TimedPlatform platform in platforms)
            {
                PressurePlate plate = FindPlate(plates, GetId(platform.name), "TimerPlate_");
                if (plate != null)
                {
                    plate.StateChanged.AddListener(platform.ActivateFor);
                    if (plate.IsPressed) platform.ActivateFor(true);
                }
            }

            foreach (Lever lever in m_Levers)
            {
                int id = GetId(lever.name);
                TimedPlatform platform = FindById(platforms, id);
                if (platform != null)
                {
                    lever.StateChanged.AddListener(platform.ActivateFor);
                    if (lever.IsActivated) platform.ActivateFor(true);
                }
                else
                {
                    PuzzleDoor door = FindById(doors, id);
                    if (door != null)
                    {
                        lever.StateChanged.AddListener(door.SetOpen);
                        door.SetOpen(lever.IsActivated);
                    }
                }
            }

            if (m_Strawberry != null) m_Strawberry.OnJump += TryLevers;
        }

        void OnDestroy()
        {
            if (m_Strawberry != null) m_Strawberry.OnJump -= TryLevers;
        }

        void TryLevers()
        {
            Rigidbody2D body = m_Strawberry.GetComponent<Rigidbody2D>();
            foreach (Lever lever in m_Levers) lever.TryInteract(body);
        }

        static int GetId(string name)
        {
            int separator = name.LastIndexOf('_');
            return separator >= 0 && int.TryParse(name.Substring(separator + 1), out int id) ? id : -1;
        }

        static T[] FindInScene<T>(Scene scene) where T : Component
        {
            var found = new List<T>();
            foreach (GameObject root in scene.GetRootGameObjects())
                found.AddRange(root.GetComponentsInChildren<T>(true));
            return found.ToArray();
        }

        static T FindByName<T>(Scene scene, string name) where T : Component
        {
            foreach (T item in FindInScene<T>(scene))
            {
                if (item.name == name) return item;
            }

            return null;
        }

        static T FindById<T>(T[] items, int id) where T : Component
        {
            if (id < 0) return null;

            foreach (T item in items)
            {
                if (GetId(item.name) == id) return item;
            }

            return null;
        }

        static PressurePlate FindPlate(PressurePlate[] plates, int id, string prefix)
        {
            foreach (PressurePlate plate in plates)
            {
                if (plate.name.StartsWith(prefix) && GetId(plate.name) == id) return plate;
            }

            return null;
        }
    }
}
