using UnityEngine;

namespace SunfishCreations.Common
{
    /// <summary>
    /// Keeps the pool of ripple rings drawn by the Sunfish Water shader (_WATER_RIPPLES) and uploads it as global shader
    /// arrays every frame. Put one in the scene, for example on the water object. Anything can spawn a ring through
    /// <see cref="Emit"/> or <see cref="EmitAtSurface"/>; <see cref="WaterRippleEmitter"/> does it automatically for moving objects.
    /// Ripples are purely visual: buoyancy keeps sampling only the waves.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public class SunfishWaterRipples : MonoBehaviour
    {
        /// <summary>Most rings alive at once. Must match MAX_RIPPLES in WaterRipples.hlsl.</summary>
        public const int MaxRipples = 32;

        // Runs after the emitters and floating objects (which use lower orders) so rings spawned this frame upload this frame.
        private const int ExecutionOrder = 3000;

        private static readonly int RipplePositionsId = Shader.PropertyToID("_SunfishRipplePositions");
        private static readonly int RippleParamsId = Shader.PropertyToID("_SunfishRippleParams");
        private static readonly int RippleCountId = Shader.PropertyToID("_SunfishRippleCount");

        private static SunfishWaterRipples activeInstance;

        // Same layout as the shader globals. positions: xyz = centre, w = strength. parameters: age, lifetime, speed, width.
        private readonly Vector4[] positions = new Vector4[MaxRipples];
        private readonly Vector4[] parameters = new Vector4[MaxRipples];
        private int rippleCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            // Play Mode can start without a domain reload, so reset here: the instance and the shader globals would otherwise survive between Play sessions.
            activeInstance = null;
            Shader.SetGlobalFloat(RippleCountId, 0f);
        }

        /// <summary>Spawns a ripple ring centred on a point of the water surface. Does nothing without an active instance.</summary>
        /// <param name="surfacePosition">World point on the water surface where the ring starts.</param>
        /// <param name="settings">Look of the ring.</param>
        /// <param name="strengthMultiplier">Scales the ring strength, for example by the speed of the emitter.</param>
        public static void Emit(Vector3 surfacePosition, WaterRippleSettings settings, float strengthMultiplier = 1f)
        {
            if (activeInstance != null)
            {
                activeInstance.AddRipple(surfacePosition, settings, strengthMultiplier);
            }
        }

        /// <summary>
        /// Spawns a ripple ring on the <see cref="SunfishWaterSurface"/> under a world point, at the surface height.
        /// Falls back to the point's own height when no water surface is under it.
        /// </summary>
        /// <param name="worldPosition">World point to drop the ring under or above.</param>
        /// <param name="settings">Look of the ring.</param>
        /// <param name="strengthMultiplier">Scales the ring strength.</param>
        public static void EmitAtSurface(Vector3 worldPosition, WaterRippleSettings settings, float strengthMultiplier = 1f)
        {
            if (SunfishWaterSurface.TrySampleAt(worldPosition, out WaterSurfaceSample sample))
            {
                worldPosition.y = sample.Height;
            }

            Emit(worldPosition, settings, strengthMultiplier);
        }

        private void OnEnable()
        {
            if (activeInstance != null && activeInstance != this)
            {
                Debug.LogWarning($"Another {nameof(SunfishWaterRipples)} is already active on {activeInstance.name}; this one is ignored.", this);
                return;
            }

            activeInstance = this;
            rippleCount = 0;
            Upload();
        }

        private void OnDisable()
        {
            if (activeInstance != this)
            {
                return;
            }

            activeInstance = null;
            rippleCount = 0;
            // Clears the globals so no ring stays frozen on the water in Edit mode.
            Shader.SetGlobalFloat(RippleCountId, 0f);
        }

        private void LateUpdate()
        {
            if (activeInstance != this)
            {
                return;
            }

            AgeRipples(Time.deltaTime);
            Upload();
        }

        private void AddRipple(Vector3 surfacePosition, WaterRippleSettings settings, float strengthMultiplier)
        {
            float strength = settings.Strength * strengthMultiplier;
            if (strength <= 0f)
            {
                return;
            }

            int index = rippleCount < MaxRipples ? rippleCount++ : GetMostFadedIndex();
            positions[index] = new Vector4(surfacePosition.x, surfacePosition.y, surfacePosition.z, strength);
            parameters[index] = new Vector4(0f, settings.Lifetime, settings.Speed, settings.RingWidth);
        }

        private int GetMostFadedIndex()
        {
            int mostFadedIndex = 0;
            float highestLifeFraction = float.MinValue;
            for (int i = 0; i < rippleCount; i++)
            {
                float lifeFraction = parameters[i].x / parameters[i].y;
                if (lifeFraction > highestLifeFraction)
                {
                    highestLifeFraction = lifeFraction;
                    mostFadedIndex = i;
                }
            }

            return mostFadedIndex;
        }

        private void AgeRipples(float deltaTime)
        {
            for (int i = rippleCount - 1; i >= 0; i--)
            {
                parameters[i].x += deltaTime;
                if (parameters[i].x < parameters[i].y)
                {
                    continue;
                }

                // Expired: move the last ring into this slot so the active rings stay packed at the start of the arrays.
                rippleCount--;
                positions[i] = positions[rippleCount];
                parameters[i] = parameters[rippleCount];
            }
        }

        private void Upload()
        {
            // The arrays are always uploaded at full size: the first upload fixes the global array length.
            Shader.SetGlobalVectorArray(RipplePositionsId, positions);
            Shader.SetGlobalVectorArray(RippleParamsId, parameters);
            Shader.SetGlobalFloat(RippleCountId, rippleCount);
        }
    }
}
