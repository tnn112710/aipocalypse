using System;
using UnityEngine;

namespace SunfishCreations.Common
{
    /// <summary>
    /// Look of one ripple ring drawn by the Sunfish Water shader: how strong it is, how fast it spreads, how long it
    /// lives and how wide its band of wavelets is.
    /// </summary>
    [Serializable]
    public struct WaterRippleSettings
    {
        private const float MinLifetime = 0.05f;
        private const float MinRingWidth = 0.01f;

        [Tooltip("Height of the ring's wavelets (0 = invisible, 1 = full ripple). Values above 1 exaggerate it.")]
        [Min(0f)]
        [SerializeField] private float strength;

        [Tooltip("How fast the ring spreads outward, in m/s.")]
        [Min(0f)]
        [SerializeField] private float speed;

        [Tooltip("Seconds until the ring has fully faded out.")]
        [Min(MinLifetime)]
        [SerializeField] private float lifetime;

        [Tooltip("Width of the band of wavelets that travels outward, in meters. Wider bands show more rings at once.")]
        [Min(MinRingWidth)]
        [SerializeField] private float ringWidth;

        /// <summary>Creates ripple settings.</summary>
        /// <param name="strength">Height of the ring's wavelets (1 = full ripple).</param>
        /// <param name="speed">Outward speed of the ring, in m/s.</param>
        /// <param name="lifetime">Seconds until the ring has faded out.</param>
        /// <param name="ringWidth">Width of the travelling band of wavelets, in meters.</param>
        public WaterRippleSettings(float strength, float speed, float lifetime, float ringWidth)
        {
            this.strength = strength;
            this.speed = speed;
            this.lifetime = lifetime;
            this.ringWidth = ringWidth;
        }

        /// <summary>Height of the ring's wavelets (1 = full ripple).</summary>
        public float Strength => strength;

        /// <summary>Outward speed of the ring, in m/s.</summary>
        public float Speed => speed;

        /// <summary>Seconds until the ring has faded out.</summary>
        public float Lifetime => Mathf.Max(lifetime, MinLifetime);

        /// <summary>Width of the travelling band of wavelets, in meters.</summary>
        public float RingWidth => Mathf.Max(ringWidth, MinRingWidth);
    }
}
