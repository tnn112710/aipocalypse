using System;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Tells the fishing UI under this object which character to follow: the catch panel, strike bar, Fin Chase window,
    /// tutorial and input icons. Without it, or with Character Exclusive off, the UI follows the first fisher in the
    /// scene, which is all a single-player game needs. Turn Character Exclusive on to give each fisher its own UI,
    /// for example in split screen or with several fishers.
    /// </summary>
    [DisallowMultipleComponent]
    public class FishingUICharacter : MonoBehaviour
    {
        private const string LogPrefix = "[FishingUICharacter]";

        [Tooltip("When on, the fishing UI under this object only follows the Character below. When off, it follows the first fisher in the scene.")]
        [SerializeField] private bool characterExclusive;

        [Tooltip("Character this UI follows. Drag the character's top object, the one that holds the whole fisher.")]
        [SerializeField] private Transform character;

        private bool warnedMissingCharacter;

        /// <summary>
        /// Raised when any Fishing UI Character changes what it follows (including when one is enabled or disabled), so
        /// the UI under it can bind again. Use <see cref="FindFor"/> to check whether it is the one above a UI.
        /// </summary>
        public static event Action<FishingUICharacter> Changed;

        /// <summary>True when the UI only follows <see cref="Character"/>.</summary>
        public bool CharacterExclusive => characterExclusive;

        /// <summary>Character the UI follows while <see cref="CharacterExclusive"/> is on.</summary>
        public Transform Character => character;

        /// <summary>
        /// Makes the UI follow only this character, for example a fisher spawned at runtime. Pass null to follow the first
        /// fisher in the scene again.
        /// </summary>
        /// <param name="newCharacter">Top object of the character to follow, or null.</param>
        public void SetCharacter(Transform newCharacter)
        {
            character = newCharacter;
            characterExclusive = newCharacter != null;
            NotifyChanged();
        }

        private void OnEnable()
        {
            NotifyChanged();
        }

        private void OnDisable()
        {
            NotifyChanged();
        }

        // Clears subscribers left from the previous Play session, since the domain is not reloaded between sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Changed = null;
        }

        // Inspector edits in Play Mode rebind the UI right away.
        private void OnValidate()
        {
            if (Application.isPlaying && isActiveAndEnabled)
            {
                NotifyChanged();
            }
        }

        private void NotifyChanged()
        {
            warnedMissingCharacter = false;
            Changed?.Invoke(this);
        }

        /// <summary>
        /// Finds the component the given UI should read: on the character of the nearest <see cref="FishingUICharacter"/>
        /// above it when that one is Character Exclusive, otherwise the first one in the scene.
        /// </summary>
        /// <param name="ui">UI component that is looking.</param>
        /// <param name="includeInactive">True to also find components on inactive objects.</param>
        /// <typeparam name="T">Type of the component to find.</typeparam>
        /// <returns>The component, or null if none was found.</returns>
        public static T Find<T>(Component ui, bool includeInactive = false) where T : Component
        {
            FishingUICharacter uiCharacter = FindFor(ui);
            if (uiCharacter != null && uiCharacter.isActiveAndEnabled && uiCharacter.characterExclusive)
            {
                if (uiCharacter.character != null)
                {
                    return uiCharacter.character.GetComponentInChildren<T>(includeInactive);
                }

                uiCharacter.WarnMissingCharacter();
            }

            FindObjectsInactive inactive = includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude;
            return FindFirstObjectByType<T>(inactive);
        }

        /// <summary>Returns the <see cref="FishingUICharacter"/> on the UI's object or its parents, or null if there is none.</summary>
        /// <param name="ui">UI component that is looking.</param>
        public static FishingUICharacter FindFor(Component ui)
        {
            return ui != null ? ui.GetComponentInParent<FishingUICharacter>(true) : null;
        }

        private void WarnMissingCharacter()
        {
            if (warnedMissingCharacter)
            {
                return;
            }

            warnedMissingCharacter = true;
            Debug.LogWarning($"{LogPrefix} Character Exclusive is on but no Character is assigned. The UI follows the first fisher in the scene.", this);
        }
    }
}
