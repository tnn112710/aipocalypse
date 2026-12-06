using System.Collections.Generic;
using UnityEngine;

namespace SunfishCreations.Common
{
    /// <summary>
    /// CPU mirror of the Sunfish Water shader's Gerstner waves, so gameplay objects can float on the rendered surface.
    /// Put it on a water mesh that uses the Sunfish Water material. The wave parameters are read from the material every
    /// frame, so tweaking the material in Play mode keeps the sampled surface in sync.
    /// Keep the math identical to WaterWaves.hlsl.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class SunfishWaterSurface : MonoBehaviour
    {
        private const int WaveCount = 3;
        private const int SurfaceSolveIterations = 4;
        private const float MinWavelength = 0.01f;
        private const float WaterEpsilon = 1e-4f;
        private const float GizmoHalfExtent = 2f;
        private const float GizmoSpacing = 0.5f;
        private const float GizmoPointRadius = 0.03f;
        private const float GizmoNormalLength = 0.3f;

        private static readonly int WaveSteepnessId = Shader.PropertyToID("_WaveSteepness");
        private static readonly int[] AmplitudeIds =
        {
            Shader.PropertyToID("_Wave1Amplitude"),
            Shader.PropertyToID("_Wave2Amplitude"),
            Shader.PropertyToID("_Wave3Amplitude"),
        };
        private static readonly int[] WavelengthIds =
        {
            Shader.PropertyToID("_Wave1Wavelength"),
            Shader.PropertyToID("_Wave2Wavelength"),
            Shader.PropertyToID("_Wave3Wavelength"),
        };
        private static readonly int[] SpeedIds =
        {
            Shader.PropertyToID("_Wave1Speed"),
            Shader.PropertyToID("_Wave2Speed"),
            Shader.PropertyToID("_Wave3Speed"),
        };
        private static readonly int[] DirectionIds =
        {
            Shader.PropertyToID("_Wave1Direction"),
            Shader.PropertyToID("_Wave2Direction"),
            Shader.PropertyToID("_Wave3Direction"),
        };

        private static readonly List<SunfishWaterSurface> ActiveSurfaces = new List<SunfishWaterSurface>();

        private struct Wave
        {
            public float Amplitude;
            public float WaveNumber;
            public float Speed;
            public float Steepness;
            public Vector2 Direction;
        }

        private readonly Wave[] waves = new Wave[WaveCount];
        private Renderer waterRenderer;
        private int cachedWaveFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            // Play Mode can start without a domain reload, so reset here: the static list would otherwise survive between Play sessions.
            ActiveSurfaces.Clear();
        }

        private void Awake()
        {
            waterRenderer = GetComponent<Renderer>();
        }

        private void OnEnable()
        {
            if (!ActiveSurfaces.Contains(this))
            {
                ActiveSurfaces.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveSurfaces.Remove(this);
        }

        /// <summary>Every enabled water surface, for rendering code that draws all of them.</summary>
        public static IReadOnlyList<SunfishWaterSurface> ActiveSurfacesList => ActiveSurfaces;

        /// <summary>Renderer that draws this water surface.</summary>
        public Renderer WaterRenderer => GetRenderer();

        /// <summary>Material the water renders with. Its properties drive the waves and the water colors.</summary>
        public Material WaterMaterial => GetRenderer().sharedMaterial;

        /// <summary>World height of the undisplaced water surface (the waves move around it).</summary>
        public float BaseHeight => transform.position.y;

        /// <summary>Finds an active water surface whose bounds contain the world point horizontally.</summary>
        /// <param name="worldPosition">World point to look under. Its height is ignored.</param>
        /// <param name="surface">The surface found, or null.</param>
        /// <returns>True if a surface was found.</returns>
        public static bool TryFindSurface(Vector3 worldPosition, out SunfishWaterSurface surface)
        {
            foreach (SunfishWaterSurface candidate in ActiveSurfaces)
            {
                if (candidate != null && candidate.ContainsXZ(worldPosition))
                {
                    surface = candidate;
                    return true;
                }
            }

            surface = null;
            return false;
        }

        /// <summary>Samples whichever active water surface lies under the world point.</summary>
        /// <param name="worldPosition">World point to sample. Its height is ignored.</param>
        /// <param name="sample">Surface height and normal at that point.</param>
        /// <returns>True if a surface was found under the point.</returns>
        public static bool TrySampleAt(Vector3 worldPosition, out WaterSurfaceSample sample)
        {
            if (TryFindSurface(worldPosition, out SunfishWaterSurface surface))
            {
                return surface.TrySample(worldPosition, out sample);
            }

            sample = default;
            return false;
        }

        /// <summary>True if the world point lies inside the water mesh bounds on the XZ plane.</summary>
        /// <param name="worldPosition">World point to test. Its height is ignored.</param>
        public bool ContainsXZ(Vector3 worldPosition)
        {
            Bounds bounds = GetRenderer().bounds;
            return worldPosition.x >= bounds.min.x && worldPosition.x <= bounds.max.x
                && worldPosition.z >= bounds.min.z && worldPosition.z <= bounds.max.z;
        }

        /// <summary>
        /// Height and normal of the displaced water surface right above or below a world point.
        /// Gerstner waves also move the surface sideways, so the undisplaced point that ends up at this XZ is solved iteratively.
        /// </summary>
        /// <param name="worldPosition">World point to sample. Its height is ignored.</param>
        /// <param name="sample">Surface height and normal at that point.</param>
        /// <returns>False if the point is outside the water bounds.</returns>
        public bool TrySample(Vector3 worldPosition, out WaterSurfaceSample sample)
        {
            if (!ContainsXZ(worldPosition))
            {
                sample = default;
                return false;
            }

            RefreshWaves();
            float time = Time.timeSinceLevelLoad;
            Vector2 targetXZ = new Vector2(worldPosition.x, worldPosition.z);
            Vector2 sourceXZ = targetXZ;
            Vector3 displacement;
            Vector3 tangent;
            Vector3 binormal;

            for (int i = 0; i < SurfaceSolveIterations; i++)
            {
                EvaluateWaves(sourceXZ, time, out displacement, out tangent, out binormal);
                sourceXZ = targetXZ - new Vector2(displacement.x, displacement.z);
            }

            EvaluateWaves(sourceXZ, time, out displacement, out tangent, out binormal);
            Vector3 normal = Vector3.Cross(binormal, tangent).normalized;
            sample = new WaterSurfaceSample(transform.position.y + displacement.y, normal);
            return true;
        }

        private Renderer GetRenderer()
        {
            if (waterRenderer == null)
            {
                waterRenderer = GetComponent<Renderer>();
            }

            return waterRenderer;
        }

        private void RefreshWaves()
        {
            if (cachedWaveFrame == Time.frameCount)
            {
                return;
            }

            cachedWaveFrame = Time.frameCount;
            // sharedMaterial also returns per-renderer material instances made at runtime.
            Material material = GetRenderer().sharedMaterial;
            bool hasWaves = material != null && material.HasProperty(WaveSteepnessId);
            float globalSteepness = hasWaves ? material.GetFloat(WaveSteepnessId) : 0f;

            for (int i = 0; i < WaveCount; i++)
            {
                if (!hasWaves)
                {
                    waves[i] = default;
                    continue;
                }

                float amplitude = material.GetFloat(AmplitudeIds[i]);
                float waveNumber = 2f * Mathf.PI / Mathf.Max(material.GetFloat(WavelengthIds[i]), MinWavelength);
                float directionRadians = material.GetFloat(DirectionIds[i]) * Mathf.Deg2Rad;
                // Same clamp as the shader, so the wave never loops over itself.
                float maxSteepness = 1f / Mathf.Max(waveNumber * amplitude * WaveCount, WaterEpsilon);

                waves[i] = new Wave
                {
                    Amplitude = amplitude,
                    WaveNumber = waveNumber,
                    Speed = material.GetFloat(SpeedIds[i]),
                    Steepness = Mathf.Min(globalSteepness, maxSteepness),
                    Direction = new Vector2(Mathf.Sin(directionRadians), Mathf.Cos(directionRadians)),
                };
            }
        }

        private void EvaluateWaves(Vector2 sampleXZ, float time, out Vector3 displacement, out Vector3 tangent, out Vector3 binormal)
        {
            displacement = Vector3.zero;
            tangent = Vector3.right;
            binormal = Vector3.forward;

            for (int i = 0; i < WaveCount; i++)
            {
                Wave wave = waves[i];
                Vector2 direction = wave.Direction;
                float phase = wave.WaveNumber * (Vector2.Dot(direction, sampleXZ) - wave.Speed * time);
                float sinPhase = Mathf.Sin(phase);
                float cosPhase = Mathf.Cos(phase);

                float horizontal = wave.Steepness * wave.Amplitude;
                displacement += new Vector3(direction.x * horizontal * cosPhase,
                                            wave.Amplitude * sinPhase,
                                            direction.y * horizontal * cosPhase);

                float waveNumberAmplitude = wave.WaveNumber * wave.Amplitude;
                float steepSin = wave.Steepness * waveNumberAmplitude * sinPhase;
                tangent += new Vector3(-direction.x * direction.x * steepSin,
                                       direction.x * waveNumberAmplitude * cosPhase,
                                       -direction.x * direction.y * steepSin);
                binormal += new Vector3(-direction.x * direction.y * steepSin,
                                        direction.y * waveNumberAmplitude * cosPhase,
                                        -direction.y * direction.y * steepSin);
            }
        }

        // Draws a small grid of sampled heights and normals around this object, to check the waves line up with the mesh.
        private void OnDrawGizmosSelected()
        {
            Vector3 center = transform.position;
            Gizmos.color = Color.cyan;

            for (float x = -GizmoHalfExtent; x <= GizmoHalfExtent; x += GizmoSpacing)
            {
                for (float z = -GizmoHalfExtent; z <= GizmoHalfExtent; z += GizmoSpacing)
                {
                    Vector3 point = center + new Vector3(x, 0f, z);
                    if (!TrySample(point, out WaterSurfaceSample sample))
                    {
                        continue;
                    }

                    point.y = sample.Height;
                    Gizmos.DrawSphere(point, GizmoPointRadius);
                    Gizmos.DrawLine(point, point + sample.Normal * GizmoNormalLength);
                }
            }
        }
    }
}
