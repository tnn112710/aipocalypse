using SunfishCreations.Controller;
using UnityEngine;

namespace SunfishCreations.Fishing.SunfishController
{
    /// <summary>
    /// Character state the Sunfish controller is in while a <see cref="FishingSession"/> runs. Blocks movement, jumping,
    /// interacting and dropping, and blocks item use while the session does. Entered and left by the
    /// <see cref="SunfishFishingCharacterBridge"/>.
    /// </summary>
    public class SunfishFishingState : CharacterState
    {
        [Tooltip("Fishing session notified when this state ends. Resolved from this GameObject if empty.")]
        [SerializeField] private FishingSession session;

        /// <inheritdoc />
        public override bool BlocksMovement => true;

        /// <inheritdoc />
        public override bool BlocksJump => true;

        /// <inheritdoc />
        public override bool BlocksInteract => true;

        /// <inheritdoc />
        public override bool BlocksItemDrop => true;

        /// <inheritdoc />
        public override bool BlocksItemUse => session != null && session.BlocksRodUse;

        private void Awake()
        {
            if (session == null)
            {
                session = FishingComponentLookup.Find<FishingSession>(this);
            }
        }

        /// <inheritdoc />
        public override void OnExit()
        {
            if (session != null)
            {
                session.NotifyFishingEnded();
            }
        }
    }
}
