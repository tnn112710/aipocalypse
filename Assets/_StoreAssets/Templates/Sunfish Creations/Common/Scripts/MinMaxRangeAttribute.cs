using UnityEngine;

namespace SunfishCreations.Common
{
    /// <summary>
    /// Draws a Vector2 or Vector2Int field as a labeled Min / Max pair (x = min, y = max) and keeps min at or below max.
    /// With limits, a slider is shown between the two values and both values stay inside the limits.
    /// </summary>
    public class MinMaxRangeAttribute : PropertyAttribute
    {
        /// <summary>True when the range has limits and is drawn with a slider.</summary>
        public readonly bool HasLimits;

        /// <summary>Lowest value the min can take. Only used when <see cref="HasLimits"/> is true.</summary>
        public readonly float MinLimit;

        /// <summary>Highest value the max can take. Only used when <see cref="HasLimits"/> is true.</summary>
        public readonly float MaxLimit;

        /// <summary>Draws the range as two fields without limits.</summary>
        public MinMaxRangeAttribute()
        {
            HasLimits = false;
        }

        /// <summary>Draws the range as two fields with a slider between them, clamped to the limits.</summary>
        /// <param name="minLimit">Lowest value the min can take.</param>
        /// <param name="maxLimit">Highest value the max can take.</param>
        public MinMaxRangeAttribute(float minLimit, float maxLimit)
        {
            HasLimits = true;
            MinLimit = Mathf.Min(minLimit, maxLimit);
            MaxLimit = Mathf.Max(minLimit, maxLimit);
        }
    }
}
