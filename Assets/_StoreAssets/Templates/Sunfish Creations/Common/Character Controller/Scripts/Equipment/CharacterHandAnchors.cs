using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Single place to find the character's hand and item attach transforms. Empty hands are resolved from a
    /// humanoid Animator; the item holder falls back to the <see cref="ItemManager"/> holder.
    /// </summary>
    public class CharacterHandAnchors : MonoBehaviour
    {
        [Tooltip("Humanoid animator used to auto-resolve empty hand anchors. Found under the player root if left empty.")]
        [SerializeField] private Animator animator;

        [Tooltip("Left hand transform. Auto-resolved from the humanoid rig if left empty.")]
        [SerializeField] private Transform leftHand;

        [Tooltip("Right hand transform. Auto-resolved from the humanoid rig if left empty.")]
        [SerializeField] private Transform rightHand;

        [Tooltip("Transform where equipped items attach. Falls back to the ItemManager holder if left empty.")]
        [SerializeField] private Transform itemHolder;

        /// <summary>Left hand transform, or null if it could not be resolved.</summary>
        public Transform LeftHand => leftHand;

        /// <summary>Right hand transform, or null if it could not be resolved.</summary>
        public Transform RightHand => rightHand;

        /// <summary>Item attach transform, or null if it could not be resolved.</summary>
        public Transform ItemHolder => itemHolder;

        private void Awake()
        {
            Resolve();
        }

        /// <summary>Resolves any empty anchor from the animator rig and the item manager.</summary>
        public void Resolve()
        {
            if (animator == null)
            {
                animator = transform.root.GetComponentInChildren<Animator>(true);
            }

            if (animator != null && animator.isHuman)
            {
                if (leftHand == null) leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                if (rightHand == null) rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            }

            if (itemHolder == null)
            {
                ItemManager itemManager = transform.root.GetComponentInChildren<ItemManager>(true);
                if (itemManager != null)
                {
                    itemHolder = itemManager.ItemHolder;
                }
            }

            if (leftHand == null) Debug.LogWarning($"{nameof(CharacterHandAnchors)}: left hand could not be resolved.", this);
            if (rightHand == null) Debug.LogWarning($"{nameof(CharacterHandAnchors)}: right hand could not be resolved.", this);
        }
    }
}
