using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Resolved difficulty values for one Fin Chase round.
    /// Erratic is 0 (calm) to 1 (frantic). CatchZoneSize is the zone height as a fraction of the bar (0 to 1).
    /// </summary>
    [System.Serializable]
    public struct FinChaseSettings
    {
        /// <summary>How wild the fish moves, 0 (calm) to 1 (frantic).</summary>
        public float Erratic;

        /// <summary>Catch zone height as a fraction of the bar.</summary>
        public float CatchZoneSize;

        /// <summary>Creates settings with the given erratic value and catch zone size.</summary>
        /// <param name="erratic">How wild the fish moves, 0 to 1.</param>
        /// <param name="catchZoneSize">Catch zone height as a fraction of the bar.</param>
        public FinChaseSettings(float erratic, float catchZoneSize)
        {
            Erratic = erratic;
            CatchZoneSize = catchZoneSize;
        }
    }

    /// <summary>Anything that can change Fin Chase difficulty (fish rarity, rods, player skill...).</summary>
    public interface IFinChaseModifier
    {
        /// <summary>Adjusts the settings for the fish about to be chased. Called once when the chase starts.</summary>
        /// <param name="fish">Fish being chased. Can be null.</param>
        /// <param name="settings">Settings to adjust.</param>
        void Modify(FishData fish, ref FinChaseSettings settings);
    }

    /// <summary>Base class for Fin Chase modifiers stored as assets, so they can be assigned in the Inspector.</summary>
    public abstract class FinChaseModifier : ScriptableObject, IFinChaseModifier
    {
        /// <summary>Adjusts the settings for the fish about to be chased. Called once when the chase starts.</summary>
        /// <param name="fish">Fish being chased. Can be null.</param>
        /// <param name="settings">Settings to adjust.</param>
        public abstract void Modify(FishData fish, ref FinChaseSettings settings);
    }
}
