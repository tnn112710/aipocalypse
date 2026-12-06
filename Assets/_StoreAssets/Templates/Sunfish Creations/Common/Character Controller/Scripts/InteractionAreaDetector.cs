using System.Collections.Generic;
using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Placed on the trigger collider around the player. Tracks which <see cref="Item"/>s are in range.
    /// </summary>
    public class InteractionAreaDetector : MonoBehaviour
    {
        [Tooltip("Transform used to measure distance to items. Defaults to the root of this object if empty.")]
        [SerializeField] private Transform distanceReference;

        private readonly List<Item> itemsInRange = new List<Item>();

        /// <summary>True if at least one unequipped item is inside the area.</summary>
        public bool HasItemInRange => GetClosestItem() != null;

        /// <summary>Returns the closest unequipped item in range, or null.</summary>
        public Item GetClosestItem()
        {
            Transform reference = distanceReference != null ? distanceReference : transform.root;
            Item closest = null;
            float closestSqrDistance = float.MaxValue;

            for (int i = itemsInRange.Count - 1; i >= 0; i--)
            {
                Item item = itemsInRange[i];
                if (item == null || item.IsEquipped)
                {
                    itemsInRange.RemoveAt(i);
                    continue;
                }

                float sqrDistance = (item.transform.position - reference.position).sqrMagnitude;
                if (sqrDistance < closestSqrDistance)
                {
                    closestSqrDistance = sqrDistance;
                    closest = item;
                }
            }

            return closest;
        }

        private void OnTriggerEnter(Collider other)
        {
            Item item = other.GetComponentInParent<Item>();
            if (item != null && !item.IsEquipped && !itemsInRange.Contains(item))
            {
                itemsInRange.Add(item);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            Item item = other.GetComponentInParent<Item>();
            if (item != null)
            {
                itemsInRange.Remove(item);
            }
        }
    }
}
