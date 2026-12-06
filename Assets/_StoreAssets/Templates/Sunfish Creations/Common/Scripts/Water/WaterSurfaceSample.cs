using UnityEngine;

namespace SunfishCreations.Common
{
    /// <summary>
    /// Height and normal of a water surface at one world point.
    /// </summary>
    public readonly struct WaterSurfaceSample
    {
        /// <summary>World height of the water surface, in meters.</summary>
        public readonly float Height;

        /// <summary>World-space normal of the water surface.</summary>
        public readonly Vector3 Normal;

        /// <summary>Creates a sample from a surface height and normal.</summary>
        /// <param name="height">World height of the surface.</param>
        /// <param name="normal">World-space surface normal.</param>
        public WaterSurfaceSample(float height, Vector3 normal)
        {
            Height = height;
            Normal = normal;
        }
    }
}
