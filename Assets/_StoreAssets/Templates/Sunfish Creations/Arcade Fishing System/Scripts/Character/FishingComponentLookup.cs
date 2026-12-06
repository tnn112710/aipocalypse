using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Finds fishing components that can live on any object under the character, so the fishing rig can be split
    /// into child objects (Casting, Reeling, ...) without wiring every reference by hand.
    /// </summary>
    public static class FishingComponentLookup
    {
        /// <summary>Finds a component on the same object as <paramref name="origin"/> first, then anywhere under its character root.</summary>
        /// <param name="origin">Component that is looking for the other one.</param>
        /// <typeparam name="T">Type of the component to find.</typeparam>
        /// <returns>The component, or null if the character has none.</returns>
        public static T Find<T>(Component origin) where T : Component
        {
            if (origin == null)
            {
                return null;
            }

            return origin.TryGetComponent(out T found) ? found : origin.transform.root.GetComponentInChildren<T>(true);
        }
    }
}
