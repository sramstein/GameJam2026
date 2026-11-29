using System;
using System.Collections.Generic;
using Blocks.Character;
using Blocks.Movement;
using UnityEngine;

namespace Game
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class FruitExit : MonoBehaviour
    {
        [SerializeField] string fruitName = "Watermelon";

        static readonly List<FruitExit> s_Exits = new();

        public static event Action AllReached;

        readonly HashSet<Collider2D> m_Inside = new();

        public bool IsReached => m_Inside.Count > 0;

        void OnEnable() => s_Exits.Add(this);

        void OnDisable()
        {
            s_Exits.Remove(this);
            m_Inside.Clear();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsExpectedFruit(other, out BuildingBlocksCharacter character)) return;

            bool wasReached = IsReached;
            m_Inside.Add(other);
            if (!wasReached && character != null)
            {
                PlayerMovementAbility move = character.GetComponentInChildren<PlayerMovementAbility>(true);
                if (move != null && move.JumpVfxPrefab != null)
                {
                    Instantiate(move.JumpVfxPrefab, transform.position, move.JumpVfxPrefab.transform.rotation);
                }
            }
            if (s_Exits.TrueForAll(exit => exit.IsReached)) AllReached?.Invoke();
        }

        void OnTriggerExit2D(Collider2D other)
        {
            m_Inside.Remove(other);
        }

        bool IsExpectedFruit(Collider2D other, out BuildingBlocksCharacter character)
        {
            character = other.GetComponentInParent<BuildingBlocksCharacter>();
            return character != null && !character.IsEliminated && character.name == fruitName;
        }
    }
}
