using UnityEngine;

namespace SunfishCreations.Common
{
    /// <summary>
    /// Picks random clip indices that never repeat the previous pick, so a short clip list doesn't sound repetitive.
    /// </summary>
    public static class RandomClipPicker
    {
        /// <summary>Returns a random index in [0, count) that differs from <paramref name="lastIndex"/> when possible.</summary>
        /// <param name="count">Number of clips. Must be at least 1.</param>
        /// <param name="lastIndex">Index picked last time, or a negative value if none.</param>
        /// <returns>The picked index.</returns>
        public static int PickNonRepeating(int count, int lastIndex)
        {
            if (count <= 1)
            {
                return 0;
            }

            if (lastIndex < 0 || lastIndex >= count)
            {
                return Random.Range(0, count);
            }

            // Pick among the other clips by skipping over the last one.
            int index = Random.Range(0, count - 1);
            return index >= lastIndex ? index + 1 : index;
        }
    }
}
