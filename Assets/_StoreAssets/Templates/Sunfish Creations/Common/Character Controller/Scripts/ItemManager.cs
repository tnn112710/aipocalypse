using System;
using System.Collections.Generic;
using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Owns the character's equipped item. Assign a Starting Item to begin the game holding it: an item from the scene is
    /// equipped as it is, and an item prefab is spawned and equipped. Leave it empty to start without an item.
    /// </summary>
    public class ItemManager : MonoBehaviour
    {
        [Tooltip("Transform (e.g. right hand) where equipped items are attached.")]
        [SerializeField] private Transform itemHolder;

        [Tooltip("Transform on the left hand where equipped items are attached when the equip hand is Left.")]
        [SerializeField] private Transform itemHolderLeft;

        [Tooltip("Hand in which items are equipped. Defaults to Right.")]
        [SerializeField] private EquipHand equipHand = EquipHand.Right;

        [Tooltip("Item the character holds when the game starts. An item from the scene is equipped as it is; an item prefab is spawned and equipped. Leave empty to start without an item.")]
        [SerializeField] private Item startingItem;

        // Runtime state only: kept out of serialization so the starting item setting is never overwritten in play.
        private Item equippedItem;

        /// <summary>Item the character holds when the game starts: a scene item or an item prefab. Null to start without one.</summary>
        public Item StartingItem => startingItem;

        /// <summary>Currently equipped item, or null.</summary>
        public Item EquippedItem => equippedItem;

        /// <summary>True while an item is equipped.</summary>
        public bool HasEquippedItem => equippedItem != null;

        /// <summary>Transform where equipped items are attached.</summary>
        public Transform ItemHolder => itemHolder;

        /// <summary>Transform on the left hand where items can be attached.</summary>
        public Transform ItemHolderLeft => itemHolderLeft;

        /// <summary>Hand currently used to equip items.</summary>
        public EquipHand EquipHand
        {
            get => equipHand;
            set => equipHand = value;
        }

        /// <summary>Holder transform for the currently selected equip hand, falling back to the right holder if the left is missing.</summary>
        public Transform ActiveHolder =>
            equipHand == EquipHand.Left && itemHolderLeft != null ? itemHolderLeft : itemHolder;

        /// <summary>Raised after an item has been equipped.</summary>
        public event Action<Item> ItemEquipped;

        /// <summary>Raised after an item has been dropped.</summary>
        public event Action<Item> ItemDropped;

        /// <summary>
        /// Raised right before the equipped item is dropped, after all validators accepted. Use it to cancel
        /// in-progress item use.
        /// </summary>
        public event Action<Item> BeforeItemDropped;

        /// <summary>
        /// Validators asked before a drop. If any subscriber returns false the drop is vetoed.
        /// </summary>
        public event Func<Item, bool> DropValidator;

        private void Awake()
        {
            CreateMissingHandSockets();

            if (itemHolder == null)
            {
                Debug.LogWarning($"{nameof(ItemManager)}: itemHolder is not assigned and no humanoid hand was found to create a Hand Socket on.", this);
            }

            if (equipHand == EquipHand.Left && itemHolderLeft == null)
            {
                Debug.LogWarning($"{nameof(ItemManager)}: equip hand is Left but itemHolderLeft is not assigned; using the right holder.", this);
            }
        }

        private void Start()
        {
            EquipStartingItem();
        }

        /// <summary>Equips the given item at the holder. Fails if an item is already equipped.</summary>
        /// <param name="item">Scene item to equip.</param>
        /// <returns>True if the item is now equipped.</returns>
        public bool Equip(Item item)
        {
            Transform holder = ActiveHolder;
            if (item == null || holder == null || HasEquippedItem || item.IsEquipped)
            {
                return false;
            }

            EquipHand handUsed = holder == itemHolderLeft ? EquipHand.Left : EquipHand.Right;
            item.Equip(holder, handUsed);
            if (!item.IsEquipped)
            {
                return false;
            }

            equippedItem = item;
            ItemEquipped?.Invoke(item);
            return true;
        }

        /// <summary>Drops the equipped item in front of the character.</summary>
        /// <returns>The dropped item, or null if nothing was equipped or a validator vetoed the drop.</returns>
        public Item DropEquippedItem()
        {
            if (!HasEquippedItem)
            {
                return null;
            }

            Item droppedItem = equippedItem;

            if (DropValidator != null)
            {
                foreach (Delegate validator in DropValidator.GetInvocationList())
                {
                    if (!((Func<Item, bool>)validator)(droppedItem))
                    {
                        return null;
                    }
                }
            }

            BeforeItemDropped?.Invoke(droppedItem);

            Vector3 dropPosition = transform.position
                + transform.forward * droppedItem.DropForwardDistance
                + Vector3.up * droppedItem.DropUpOffset;

            // The item passes through the character until it falls clear, so a long item never pushes the character.
            droppedItem.Drop(dropPosition, droppedItem.transform.rotation, GetCharacterColliders());
            equippedItem = null;
            ItemDropped?.Invoke(droppedItem);
            return droppedItem;
        }

        /// <summary>
        /// Creates a fitted <see cref="HandSocket"/> for every empty holder, using the character's humanoid animator.
        /// Assigned holders are never changed.
        /// </summary>
        /// <returns>The number of sockets created.</returns>
        public int CreateMissingHandSockets()
        {
            if (itemHolder != null && itemHolderLeft != null)
            {
                return 0;
            }

            Animator animator = FindCharacterAnimator();
            int created = 0;
            if (itemHolder == null)
            {
                HandSocket socket = HandSocket.CreateOnHumanoid(animator, EquipHand.Right);
                if (socket != null)
                {
                    itemHolder = socket.transform;
                    created++;
                }
            }

            if (itemHolderLeft == null)
            {
                HandSocket socket = HandSocket.CreateOnHumanoid(animator, EquipHand.Left);
                if (socket != null)
                {
                    itemHolderLeft = socket.transform;
                    created++;
                }
            }

            return created;
        }

        /// <summary>Humanoid animator of the character that owns this item manager, or null.</summary>
        public Animator FindCharacterAnimator()
        {
            Animator animator = GetComponentInParent<Animator>();
            return animator != null ? animator : transform.root.GetComponentInChildren<Animator>(true);
        }

        // Solid colliders of the character, excluding the equipped item (it is parented under the character's hand).
        private Collider[] GetCharacterColliders()
        {
            Collider[] allColliders = transform.root.GetComponentsInChildren<Collider>(false);
            List<Collider> characterColliders = new List<Collider>(allColliders.Length);
            foreach (Collider candidate in allColliders)
            {
                if (candidate.isTrigger || candidate.GetComponentInParent<Item>() != null)
                {
                    continue;
                }

                characterColliders.Add(candidate);
            }

            return characterColliders.ToArray();
        }

        private void EquipStartingItem()
        {
            if (startingItem == null || HasEquippedItem)
            {
                return;
            }

            // A prefab asset has no scene, so it is spawned; a scene item is equipped where it is.
            bool isPrefabAsset = !startingItem.gameObject.scene.IsValid();
            Item item = isPrefabAsset ? Instantiate(startingItem) : startingItem;
            if (isPrefabAsset)
            {
                item.name = startingItem.name;
            }

            if (!Equip(item))
            {
                Debug.LogWarning($"{nameof(ItemManager)}: could not equip starting item '{item.name}'.", this);
                if (isPrefabAsset)
                {
                    // The spawned copy would otherwise be left orphaned in the scene.
                    Destroy(item.gameObject);
                }
            }
        }
    }
}
