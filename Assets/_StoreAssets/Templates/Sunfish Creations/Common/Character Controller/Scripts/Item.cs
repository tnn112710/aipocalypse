using System.Collections.Generic;
using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// A pickable object that can be equipped at a holder transform and dropped back into the world.
    /// Subclass and override <see cref="OnEquipped"/> / <see cref="OnDropped"/> for weapons, tools, etc.
    /// </summary>
    public class Item : MonoBehaviour
    {
        private const float DefaultDropForwardDistance = 1f;
        private const float DefaultDropUpOffset = 0.5f;

        // Margin around the character that still counts as overlapping after a drop. It covers the gap under a
        // floating capsule, so an item resting at the character's feet is not treated as ground to step onto.
        private const float CharacterClearanceMargin = 0.5f;

        [Tooltip("Name shown to the player for this item.")]
        [SerializeField] private string itemDisplayName = "Item";

        [Tooltip("Icon that represents this item in the UI, for example on the mobile use button. Optional.")]
        [SerializeField] private Sprite itemIcon;

        [Tooltip("Distance in front of the player where this item lands when dropped.")]
        [SerializeField] private float dropForwardDistance = DefaultDropForwardDistance;

        [Tooltip("Height offset above the player's position where this item is released when dropped.")]
        [SerializeField] private float dropUpOffset = DefaultDropUpOffset;

        [Tooltip("When enabled, the item can be used while the character is in the air (jumping or falling).")]
        [SerializeField] private bool allowUseWhileAirborne;

        private Rigidbody cachedRigidbody;
        private Collider[] cachedColliders;
        private bool originalIsKinematic;
        private Vector3 originalWorldScale;
        private bool hasOriginalWorldScale;

        // Character colliders this item passes through after a drop, until the two no longer overlap.
        private readonly List<Collider> ignoredCharacterColliders = new List<Collider>();

        /// <summary>Display name of the item.</summary>
        public string ItemDisplayName => itemDisplayName;

        /// <summary>Icon that represents the item in the UI, or null if it has none.</summary>
        public Sprite ItemIcon => itemIcon;

        /// <summary>Distance in front of the player used when dropping.</summary>
        public float DropForwardDistance => dropForwardDistance;

        /// <summary>Height offset used when dropping.</summary>
        public float DropUpOffset => dropUpOffset;

        /// <summary>True if the item can be used while the character is airborne.</summary>
        public bool AllowUseWhileAirborne => allowUseWhileAirborne;

        /// <summary>True while the item is held by a holder.</summary>
        public bool IsEquipped { get; private set; }

        /// <summary>True if the item has at least one grip point. Without one it is held at the holder origin.</summary>
        public bool HasGripPoint => GetComponentInChildren<ItemGripPoint>(true) != null;

        /// <summary>
        /// Grip point used when the item is held in the given hand: a grip for that hand only, otherwise a grip for both
        /// hands, otherwise any grip. Returns null when the item has none.
        /// </summary>
        /// <param name="hand">Hand holding the item.</param>
        public ItemGripPoint GetGripPoint(EquipHand hand)
        {
            GripHands handOnly = ItemGripPoint.ToGripHands(hand);
            ItemGripPoint bothHands = null;
            ItemGripPoint anyGrip = null;
            foreach (ItemGripPoint grip in GetComponentsInChildren<ItemGripPoint>(true))
            {
                if (grip.UsedBy == handOnly)
                {
                    return grip;
                }

                if (grip.UsedBy == GripHands.Both && bothHands == null)
                {
                    bothHands = grip;
                }

                if (anyGrip == null)
                {
                    anyGrip = grip;
                }
            }

            return bothHands != null ? bothHands : anyGrip;
        }

        // World size of the item when it is not held. Read from the transform until Awake captured it (editor previews).
        private Vector3 BaseWorldScale => hasOriginalWorldScale ? originalWorldScale : transform.lossyScale;

        private void Awake()
        {
            originalWorldScale = transform.lossyScale;
            hasOriginalWorldScale = true;
            cachedRigidbody = GetComponent<Rigidbody>();
            cachedColliders = GetComponentsInChildren<Collider>(true);
            if (cachedRigidbody != null)
            {
                originalIsKinematic = cachedRigidbody.isKinematic;
            }
        }

        /// <summary>Attaches the item to the given holder and disables its physics.</summary>
        /// <param name="holder">Transform the item will be parented to.</param>
        /// <param name="hand">Hand the holder belongs to; selects which grip point is used.</param>
        public void Equip(Transform holder, EquipHand hand = EquipHand.Right)
        {
            if (IsEquipped || holder == null)
            {
                return;
            }

            if (cachedRigidbody != null)
            {
                cachedRigidbody.linearVelocity = Vector3.zero;
                cachedRigidbody.angularVelocity = Vector3.zero;
                cachedRigidbody.isKinematic = true;
            }

            RestoreCharacterCollisions();
            SetCollidersEnabled(false);

            // The pose is computed before parenting, while the grip still reflects the item's own layout.
            GetEquippedLocalPose(holder, hand, out Vector3 localPosition, out Quaternion localRotation, out Vector3 targetWorldScale);
            transform.SetParent(holder, false);
            transform.localPosition = localPosition;
            transform.localRotation = localRotation;

            // The target size is a world scale; compensate for the holder's scale so it is not distorted.
            transform.localScale = DivideScale(targetWorldScale, holder.lossyScale);

            IsEquipped = true;
            OnEquipped();
        }

        /// <summary>
        /// Computes the pose the item takes under the given holder when equipped: the grip point for that hand is aligned to
        /// the holder (the hand socket). Without a grip point the item sits at the holder origin.
        /// </summary>
        /// <param name="holder">Transform the item is parented to.</param>
        /// <param name="hand">Hand the holder belongs to; selects the grip point for that hand.</param>
        /// <param name="localPosition">Local position under the holder.</param>
        /// <param name="localRotation">Local rotation under the holder.</param>
        /// <param name="worldScale">World scale of the held item.</param>
        public void GetEquippedLocalPose(Transform holder, EquipHand hand, out Vector3 localPosition, out Quaternion localRotation, out Vector3 worldScale)
        {
            ItemGripPoint grip = GetGripPoint(hand);
            if (grip != null && holder != null)
            {
                worldScale = BaseWorldScale;
                if (grip.ScaleWithCharacter)
                {
                    worldScale *= ItemGripPoint.GetCharacterSize(holder) / grip.ReferenceCharacterSize;
                }

                // Grip pose in the item's own space, measured at the size the item will have in the hand.
                Quaternion gripRotationInItem = Quaternion.Inverse(transform.rotation) * grip.transform.rotation;
                Vector3 gripPositionInItem = Vector3.Scale(transform.InverseTransformPoint(grip.transform.position), worldScale);

                // Places the item so its grip coincides with the holder.
                localRotation = Quaternion.Inverse(gripRotationInItem);
                localPosition = DivideScale(-(localRotation * gripPositionInItem), holder.lossyScale);
                return;
            }

            localPosition = Vector3.zero;
            localRotation = Quaternion.identity;
            worldScale = BaseWorldScale;
        }

        /// <summary>Detaches the item and restores its physics at the given world pose.</summary>
        /// <param name="worldPosition">World position to place the item.</param>
        /// <param name="worldRotation">World rotation to place the item.</param>
        /// <param name="characterColliders">
        /// Colliders of the character dropping the item. The item passes through them until it no longer overlaps them,
        /// so a long item released inside the character never pushes it. Optional.
        /// </param>
        public void Drop(Vector3 worldPosition, Quaternion worldRotation, IReadOnlyList<Collider> characterColliders = null)
        {
            if (!IsEquipped)
            {
                return;
            }

            transform.SetParent(null, true);
            transform.SetPositionAndRotation(worldPosition, worldRotation);
            transform.localScale = originalWorldScale;

            SetCollidersEnabled(true);
            IgnoreCharacterCollisions(characterColliders);

            if (cachedRigidbody != null)
            {
                cachedRigidbody.isKinematic = originalIsKinematic;
                if (!originalIsKinematic)
                {
                    cachedRigidbody.linearVelocity = Vector3.zero;
                    cachedRigidbody.angularVelocity = Vector3.zero;
                }
            }

            IsEquipped = false;
            OnDropped();
        }

        /// <summary>Called after the item has been equipped.</summary>
        public virtual void OnEquipped()
        {
        }

        /// <summary>Called when the player uses the equipped item (main action button). Override for weapons, tools, etc.</summary>
        public virtual void OnUsed()
        {
        }

        /// <summary>
        /// Called when the main action button is pressed with this item equipped. The default implementation calls
        /// <see cref="OnUsed"/>, so existing items keep working. Override for items that need press/release (bows, tools, ...).
        /// </summary>
        public virtual void OnUseStarted()
        {
            OnUsed();
        }

        /// <summary>Called when the main action button is released after <see cref="OnUseStarted"/>.</summary>
        public virtual void OnUseReleased()
        {
        }

        /// <summary>
        /// Called when a started use is interrupted (item dropped, a state that blocks item use began, or the
        /// component was disabled) instead of being released by the player.
        /// </summary>
        public virtual void OnUseCancelled()
        {
        }

        /// <summary>Called after the item has been dropped.</summary>
        public virtual void OnDropped()
        {
        }

        private static float SafeDivide(float value, float divisor)
        {
            return Mathf.Approximately(divisor, 0f) ? value : value / divisor;
        }

        // Converts a world-space size into a local one under a parent with the given world scale.
        private static Vector3 DivideScale(Vector3 value, Vector3 divisor)
        {
            return new Vector3(SafeDivide(value.x, divisor.x), SafeDivide(value.y, divisor.y), SafeDivide(value.z, divisor.z));
        }

        private void SetCollidersEnabled(bool isEnabled)
        {
            foreach (Collider itemCollider in cachedColliders)
            {
                itemCollider.enabled = isEnabled;
            }
        }

        private void FixedUpdate()
        {
            if (ignoredCharacterColliders.Count > 0 && !OverlapsIgnoredCharacterColliders())
            {
                RestoreCharacterCollisions();
            }
        }

        private void OnDisable()
        {
            RestoreCharacterCollisions();
        }

        private void IgnoreCharacterCollisions(IReadOnlyList<Collider> characterColliders)
        {
            RestoreCharacterCollisions();
            if (characterColliders == null)
            {
                return;
            }

            foreach (Collider characterCollider in characterColliders)
            {
                if (characterCollider == null || characterCollider.isTrigger)
                {
                    continue;
                }

                foreach (Collider itemCollider in cachedColliders)
                {
                    Physics.IgnoreCollision(itemCollider, characterCollider, true);
                }

                ignoredCharacterColliders.Add(characterCollider);
            }
        }

        private void RestoreCharacterCollisions()
        {
            foreach (Collider characterCollider in ignoredCharacterColliders)
            {
                if (characterCollider == null)
                {
                    continue;
                }

                foreach (Collider itemCollider in cachedColliders)
                {
                    if (itemCollider != null)
                    {
                        Physics.IgnoreCollision(itemCollider, characterCollider, false);
                    }
                }
            }

            ignoredCharacterColliders.Clear();
        }

        // Bounds are a conservative test: collisions come back only once the item is clearly apart from the character.
        private bool OverlapsIgnoredCharacterColliders()
        {
            foreach (Collider characterCollider in ignoredCharacterColliders)
            {
                if (characterCollider == null || !characterCollider.enabled)
                {
                    continue;
                }

                Bounds characterBounds = characterCollider.bounds;
                characterBounds.Expand(CharacterClearanceMargin * 2f);
                foreach (Collider itemCollider in cachedColliders)
                {
                    if (itemCollider.enabled && itemCollider.bounds.Intersects(characterBounds))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
