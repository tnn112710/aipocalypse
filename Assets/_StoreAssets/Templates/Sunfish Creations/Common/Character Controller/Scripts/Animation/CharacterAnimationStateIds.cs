using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Animator StateID map for the character. Contains the core Locomotion and Jump ids.
    /// Systems that need more states (for example fishing) add their entries to the asset in the Inspector.
    /// </summary>
    [CreateAssetMenu(fileName = "CharacterAnimationStateIds", menuName = "Sunfish Creations/Character Controller/Animation State Ids")]
    public class CharacterAnimationStateIds : CharacterAnimationStateIdsBase
    {
    }
}
