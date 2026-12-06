using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Connects the Arcade Fishing System to a character controller. The fishing scripts never talk to the controller
    /// directly: they ask the bridge to enter and leave the fishing state, drive the animator, read input, hold the rod
    /// and find the hands. Add one subclass per controller anywhere under the character root.
    /// </summary>
    public abstract class FishingCharacterBridge : MonoBehaviour
    {
        private Rigidbody characterBody;
        private bool isBodyLocked;
        private bool wasBodyKinematic;

        /// <summary>Finds the bridge of the character that owns the given transform.</summary>
        /// <param name="characterMember">Any transform under the character root.</param>
        /// <returns>The bridge, or null if the character has none.</returns>
        public static FishingCharacterBridge Find(Transform characterMember)
        {
            return characterMember != null ? characterMember.root.GetComponentInChildren<FishingCharacterBridge>(true) : null;
        }

        /// <summary>Root transform of the character.</summary>
        public Transform CharacterRoot => transform.root;

        #region Session

        /// <summary>
        /// Puts the character into its fishing state: movement, jumping, interacting and dropping are blocked until
        /// <see cref="FishingSession.NotifyFishingEnded"/> is called.
        /// </summary>
        /// <param name="session">Session that asks to start.</param>
        /// <returns>True if the character is now fishing.</returns>
        public abstract bool TryBeginFishing(FishingSession session);

        /// <summary>
        /// Takes the character out of its fishing state. The bridge must call <see cref="FishingSession.NotifyFishingEnded"/>,
        /// right away or when its own state machine exits. It must also call it whenever the controller ends fishing on its own.
        /// </summary>
        /// <param name="session">Session that asks to end.</param>
        public abstract void EndFishing(FishingSession session);

        #endregion

        #region Animation

        /// <summary>Switches the animator to the fishing state with the given <see cref="FishingAnimationStatus"/> value.</summary>
        /// <param name="status">Fishing animation status.</param>
        public abstract void SetFishingAnimation(int status);

        /// <summary>Switches the animator back to locomotion with the default status.</summary>
        public abstract void SetLocomotionAnimation();

        /// <summary>Writes a <see cref="FishingAnimationStatus"/> value without changing the animator state.</summary>
        /// <param name="status">Fishing animation status.</param>
        public abstract void SetAnimationStatus(int status);

        /// <summary>Fires an animator trigger. Missing parameters are ignored.</summary>
        /// <param name="parameterHash">Hash of the trigger parameter.</param>
        public abstract void SetAnimationTrigger(int parameterHash);

        /// <summary>Resets an animator trigger. Missing parameters are ignored.</summary>
        /// <param name="parameterHash">Hash of the trigger parameter.</param>
        public abstract void ResetAnimationTrigger(int parameterHash);

        /// <summary>Sets an animator float parameter. Missing parameters are ignored. The default does nothing.</summary>
        /// <param name="parameterHash">Hash of the float parameter.</param>
        /// <param name="value">Value to set.</param>
        public virtual void SetAnimationFloat(int parameterHash, float value)
        {
        }

        /// <summary>Sets an animator bool parameter. Missing parameters are ignored. The default does nothing.</summary>
        /// <param name="parameterHash">Hash of the bool parameter.</param>
        /// <param name="value">Value to set.</param>
        public virtual void SetAnimationBool(int parameterHash, bool value)
        {
        }

        #endregion

        #region Input

        /// <summary>Raised when the player presses the main action button.</summary>
        public abstract event Action UsePressed;

        /// <summary>Raised when the player releases the main action button.</summary>
        public abstract event Action UseReleased;

        /// <summary>Action behind <see cref="UsePressed"/>, used to show its button icon. Null when the controller has none to share.</summary>
        public virtual InputAction UseAction => null;

        /// <summary>Action that picks items up, used to show its button icon. Null when the controller has none to share.</summary>
        public virtual InputAction InteractAction => null;

        /// <summary>Current movement input, x right and y forward. Zero while gameplay input is blocked.</summary>
        public abstract Vector2 MoveInput { get; }

        /// <summary>
        /// Blocks or restores gameplay input and releases the cursor, for example while the fishing tutorial is open.
        /// Calls are paired: every block is followed by exactly one restore.
        /// </summary>
        /// <param name="blocked">True to block, false to restore.</param>
        public virtual void SetGameplayInputBlocked(bool blocked)
        {
        }

        #endregion

        #region Movement

        /// <summary>Current horizontal speed of the character in meters per second.</summary>
        public abstract float CurrentSpeed { get; }

        /// <summary>
        /// Aimed cast mode: true turns the body with the camera while aiming, false gives the facing back to the controller.
        /// </summary>
        /// <param name="facesCamera">True while aiming.</param>
        public virtual void SetAimFacing(bool facesCamera)
        {
        }

        /// <summary>Turns the character to face a horizontal direction right away.</summary>
        /// <param name="flatDirection">World direction with no vertical part.</param>
        public virtual void FaceDirection(Vector3 flatDirection)
        {
            if (flatDirection.sqrMagnitude < Mathf.Epsilon)
            {
                return;
            }

            Quaternion facing = Quaternion.LookRotation(flatDirection.normalized, Vector3.up);
            Rigidbody body = ResolveCharacterBody();
            if (body != null)
            {
                body.rotation = facing;
            }

            CharacterRoot.rotation = facing;
        }

        /// <summary>
        /// Keeps the character in place while the line is out. The default makes the character rigidbody kinematic
        /// and restores it afterwards; override it for controllers without a rigidbody.
        /// </summary>
        /// <param name="locked">True to lock, false to restore.</param>
        public virtual void SetBodyLocked(bool locked)
        {
            if (!locked)
            {
                if (characterBody != null && isBodyLocked)
                {
                    characterBody.isKinematic = wasBodyKinematic;
                }

                isBodyLocked = false;
                return;
            }

            Rigidbody body = ResolveCharacterBody();
            if (body == null || isBodyLocked)
            {
                return;
            }

            wasBodyKinematic = body.isKinematic;
            if (!wasBodyKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }

            body.isKinematic = true;
            isBodyLocked = true;
        }

        #endregion

        #region Hands and equipment

        /// <summary>Left hand bone. The caught fish is presented here and the rod moves here while reeling.</summary>
        public abstract Transform LeftHand { get; }

        /// <summary>True while the character holds an item of its own, which prevents spawning a rod.</summary>
        public abstract bool HasEquippedItem { get; }

        /// <summary>Raised after the character equipped an item. Passes the item's GameObject.</summary>
        public abstract event Action<GameObject> ItemEquipped;

        /// <summary>Raised after the character dropped its equipped item.</summary>
        public abstract event Action EquippedItemDropped;

        /// <summary>
        /// Puts a spawned rod in the character's hand (Spawned Rod start mode). The rod is not added to the character's
        /// inventory: it is destroyed when the session ends.
        /// </summary>
        /// <param name="rod">Rod instance to hold.</param>
        /// <returns>True if the rod is now in the hand.</returns>
        public abstract bool TryHoldSpawnedRod(FishingRod rod);

        /// <summary>
        /// Transform items are attached to in the given hand (the hand socket). Defaults to the left hand bone for the left
        /// hand and null for the right; integrations with their own item sockets override it.
        /// </summary>
        /// <param name="hand">Hand to query.</param>
        public virtual Transform GetItemHolder(FishingHand hand)
        {
            return hand == FishingHand.Left ? LeftHand : null;
        }

        /// <summary>Gets the local pose the rod should have when held in the given hand. Returns false when none is known.</summary>
        /// <param name="rod">Rod to place.</param>
        /// <param name="hand">Hand the rod moves to.</param>
        /// <param name="holder">Transform the rod is parented to in that hand.</param>
        /// <param name="localPosition">Local position under the holder.</param>
        /// <param name="localRotation">Local rotation under the holder.</param>
        /// <param name="worldScale">World scale of the held rod.</param>
        /// <returns>True if a pose was provided.</returns>
        public virtual bool TryGetGripPose(FishingRod rod, FishingHand hand, Transform holder, out Vector3 localPosition, out Quaternion localRotation, out Vector3 worldScale)
        {
            localPosition = Vector3.zero;
            localRotation = Quaternion.identity;
            worldScale = rod != null ? rod.transform.lossyScale : Vector3.one;
            return false;
        }

        #endregion

        private Rigidbody ResolveCharacterBody()
        {
            if (characterBody == null)
            {
                characterBody = CharacterRoot.GetComponent<Rigidbody>();
                if (characterBody == null)
                {
                    characterBody = CharacterRoot.GetComponentInChildren<Rigidbody>(true);
                }
            }

            return characterBody;
        }
    }
}
