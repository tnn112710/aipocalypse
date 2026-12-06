using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>Where an aimed cast would land and whether it can be fished there.</summary>
    public struct FishingCastAimResult
    {
        /// <summary>World point where the bobber lands (on the water surface when valid, on the blocking surface otherwise).</summary>
        public Vector3 LandingPoint;

        /// <summary>Normal of the surface at the landing point. Up on water.</summary>
        public Vector3 SurfaceNormal;

        /// <summary>True when the landing point is on fishable water and the flight path is clear.</summary>
        public bool IsValid;

        /// <summary>Fishable area at the landing point, or null when the cast is not valid.</summary>
        public FishableArea Area;
    }
}
