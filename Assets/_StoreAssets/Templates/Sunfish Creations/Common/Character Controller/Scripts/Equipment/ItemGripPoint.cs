using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Where a hand closes around this item. Place it on a child of the item at the handle: Z (blue) runs along the
    /// handle toward the tip, Y (green) points to the side that faces the back of the hand. When equipped, the item is
    /// moved so this point matches the character's <see cref="HandSocket"/>, on any character. An item can have one grip
    /// for both hands, or separate grips per hand when each hand holds it differently.
    /// </summary>
    public class ItemGripPoint : MonoBehaviour
    {
        private const float DefaultReferenceCharacterSize = 1f;

        private static readonly Color BothHandsGizmoColor = new Color(0.3f, 0.85f, 1f);
        private static readonly Color RightHandGizmoColor = new Color(1f, 0.35f, 0.35f);
        private static readonly Color LeftHandGizmoColor = new Color(0.75f, 0.4f, 1f);

        [Tooltip("Hands that use this grip. A grip for a single hand takes priority over a Both grip in that hand, so each hand can hold the item differently.")]
        [SerializeField] private GripHands usedBy = GripHands.Both;

        [Tooltip("Scales the item with the character holding it, relative to the character size the grip was saved on. Leave off to keep the item's own size in every hand.")]
        [SerializeField] private bool scaleWithCharacter;

        [Tooltip("Size of the character the grip was saved on (avatar human scale times its world scale). Filled in automatically by Save Grip.")]
        [Min(0.0001f)]
        [SerializeField] private float referenceCharacterSize = DefaultReferenceCharacterSize;

        /// <summary>Hands that use this grip.</summary>
        public GripHands UsedBy
        {
            get => usedBy;
            set => usedBy = value;
        }

        /// <summary>True if the item is scaled with the character holding it.</summary>
        public bool ScaleWithCharacter => scaleWithCharacter;

        /// <summary>Size of the character the grip was saved on.</summary>
        public float ReferenceCharacterSize => referenceCharacterSize;

        /// <summary>Converts a hand into the matching single-hand grip setting.</summary>
        /// <param name="hand">Hand to convert.</param>
        public static GripHands ToGripHands(EquipHand hand)
        {
            return hand == EquipHand.Left ? GripHands.Left : GripHands.Right;
        }

        /// <summary>Stores the size of the character the grip was saved on.</summary>
        /// <param name="characterSize">Size returned by <see cref="GetCharacterSize"/>.</param>
        public void SetReferenceCharacterSize(float characterSize)
        {
            referenceCharacterSize = Mathf.Max(characterSize, Mathf.Epsilon);
        }

        /// <summary>
        /// Size of the character that owns the given transform: humanoid avatar scale times the animator's world scale.
        /// Returns 1 when no humanoid animator is found.
        /// </summary>
        /// <param name="characterPart">Any transform of the character, for example its hand socket.</param>
        public static float GetCharacterSize(Transform characterPart)
        {
            Animator animator = characterPart != null ? characterPart.GetComponentInParent<Animator>() : null;
            if (animator == null || !animator.isHuman)
            {
                return DefaultReferenceCharacterSize;
            }

            return animator.humanScale * animator.transform.lossyScale.y;
        }

        private void OnDrawGizmos()
        {
            Color color = usedBy == GripHands.Right ? RightHandGizmoColor
                : usedBy == GripHands.Left ? LeftHandGizmoColor
                : BothHandsGizmoColor;
            GripGizmo.Draw(transform, color);
        }
    }
}
