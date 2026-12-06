using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunfishCreations.Common
{
    /// <summary>
    /// Built-in Render Pipeline support for Sunfish Water. Put it on the camera that renders the water (the Water Surface
    /// inspector adds it for you). It turns on the camera depth texture the water reads, hands the sun's shadows to the
    /// transparent water, and makes the camera look underwater whenever it dips below a Sunfish Water surface.
    /// It reads its colors and waves from the water material under the camera, and costs nothing above the water.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    [AddComponentMenu("Sunfish Creations/Sunfish Water Camera")]
    public class SunfishWaterCamera : MonoBehaviour
    {
        private const string ShadowBufferName = "Sunfish Water Shadows";
        private const string OpaqueBufferName = "Sunfish Opaque Texture";
        private const int UnderwaterShaderPass = 0;

        private static readonly int MainLightColorId = Shader.PropertyToID("_SunfishMainLightColor");
        private static readonly int MainLightDirectionId = Shader.PropertyToID("_SunfishMainLightDirection");
        private static readonly int ScreenShadowsId = Shader.PropertyToID("_SunfishScreenShadows");
        private static readonly int ScreenShadowsEnabledId = Shader.PropertyToID("_SunfishScreenShadowsEnabled");
        // Shader Graph's Scene Color node reads this in Built-in too, but only URP fills it.
        private static readonly int OpaqueTextureId = Shader.PropertyToID("_CameraOpaqueTexture");

        // Shared by every Water Camera: one shadow copy on the sun, reset before each camera renders.
        private static readonly HashSet<SunfishWaterCamera> ActiveCameras = new HashSet<SunfishWaterCamera>();
        private static CommandBuffer shadowCopyBuffer;
        private static Light shadowLight;

        [Tooltip("How far you can see underwater, in meters. Lower values make the water murkier.")]
        [Min(SunfishUnderwaterState.MinVisibilityDistance)]
        [SerializeField] private float visibilityDistance = SunfishUnderwaterState.DefaultVisibilityDistance;

        [Tooltip("Strength of the gentle underwater wobble. 0 turns it off.")]
        [Range(0f, 1f)]
        [SerializeField] private float distortionStrength = SunfishUnderwaterState.DefaultDistortionStrength;

        [Tooltip("Rarely needed settings.")]
        [SerializeField] private SunfishUnderwaterAdvancedSettings advanced = new SunfishUnderwaterAdvancedSettings();

        // Referenced so the hidden shader is included in builds. Filled automatically.
        [HideInInspector]
        [SerializeField] private Shader underwaterShader;

        private readonly SunfishUnderwaterState underwaterState = new SunfishUnderwaterState();
        private Camera targetCamera;
        private Material underwaterMaterial;
        private bool isUnderwaterThisFrame;
        private CommandBuffer opaqueCopyBuffer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // Play Mode can start without a domain reload, so drop what the previous session registered.
            ActiveCameras.Clear();
            DetachShadowCopy();
        }

        private void OnValidate()
        {
            if (underwaterShader == null)
            {
                underwaterShader = Shader.Find(SunfishUnderwaterState.ShaderName);
            }
        }

        private void OnEnable()
        {
            targetCamera = GetComponent<Camera>();
            targetCamera.depthTextureMode |= DepthTextureMode.Depth;
            if (underwaterShader == null)
            {
                underwaterShader = Shader.Find(SunfishUnderwaterState.ShaderName);
            }

            // Copy of the image after the opaque objects and sky, as URP's Opaque Texture, for Scene Color effects
            // such as the bobber's wake.
            opaqueCopyBuffer = new CommandBuffer { name = OpaqueBufferName };
            opaqueCopyBuffer.GetTemporaryRT(OpaqueTextureId, -1, -1, 0, FilterMode.Bilinear,
                                            targetCamera.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default);
            opaqueCopyBuffer.Blit(BuiltinRenderTextureType.CurrentActive, OpaqueTextureId);
            targetCamera.AddCommandBuffer(CameraEvent.AfterSkybox, opaqueCopyBuffer);

            ActiveCameras.Add(this);
            Camera.onPreRender -= ResetScreenShadows;
            Camera.onPreRender += ResetScreenShadows;
        }

        private void OnDisable()
        {
            isUnderwaterThisFrame = false;
            DestroyMaterial();
            if (targetCamera != null && opaqueCopyBuffer != null)
            {
                targetCamera.RemoveCommandBuffer(CameraEvent.AfterSkybox, opaqueCopyBuffer);
            }

            opaqueCopyBuffer?.Release();
            opaqueCopyBuffer = null;

            ActiveCameras.Remove(this);
            if (ActiveCameras.Count == 0)
            {
                Camera.onPreRender -= ResetScreenShadows;
                DetachShadowCopy();
            }
        }

        // Called by Unity on the camera's GameObject before that camera culls and renders.
        private void OnPreCull()
        {
            targetCamera.depthTextureMode |= DepthTextureMode.Depth;
            Light sun = FindSun();
            EnsureShadowCopy(sun);
            SetMainLightGlobals(sun);
            RecordUnderwater();
        }

        // Draws the underwater look over this camera's finished image while the camera is at or below the water.
        // The waterline is worked out per pixel in the shader, from the lens position and the water's waves.
        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (isUnderwaterThisFrame && underwaterMaterial != null)
            {
                Graphics.Blit(source, destination, underwaterMaterial, UnderwaterShaderPass);
            }
            else
            {
                Graphics.Blit(source, destination);
            }
        }

        private void RecordUnderwater()
        {
            isUnderwaterThisFrame = false;
            if (!SunfishUnderwaterState.TryFindUnderwaterSurface(targetCamera, out SunfishWaterSurface surface) || !TryGetMaterial(out _))
            {
                return;
            }

            underwaterState.Capture(surface, visibilityDistance, distortionStrength, advanced);
            underwaterState.Apply();
            isUnderwaterThisFrame = true;
        }

        private bool TryGetMaterial(out Material material)
        {
            if (underwaterMaterial == null && underwaterShader != null)
            {
                underwaterMaterial = new Material(underwaterShader) { hideFlags = HideFlags.HideAndDontSave };
            }

            material = underwaterMaterial;
            return material != null;
        }

        private void DestroyMaterial()
        {
            if (underwaterMaterial == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(underwaterMaterial);
            }
            else
            {
                DestroyImmediate(underwaterMaterial);
            }

            underwaterMaterial = null;
        }

        // The full-screen underwater pass is not lit per object, so it gets the sun from globals.
        private static void SetMainLightGlobals(Light sun)
        {
            if (sun == null)
            {
                Shader.SetGlobalVector(MainLightColorId, Color.black);
                return;
            }

            Color lightColor = QualitySettings.activeColorSpace == ColorSpace.Linear ? sun.color.linear : sun.color;
            Shader.SetGlobalVector(MainLightColorId, lightColor * sun.intensity);
            Shader.SetGlobalVector(MainLightDirectionId, -sun.transform.forward);
        }

        // Built-in drops the sun's screen-space shadows after the opaque objects, but the water is transparent.
        // A copy made right after the shadows are computed keeps them for the water and the underwater pass.
        private static void EnsureShadowCopy(Light sun)
        {
            if (sun == shadowLight)
            {
                return;
            }

            DetachShadowCopy();
            if (sun == null)
            {
                return;
            }

            shadowCopyBuffer = new CommandBuffer { name = ShadowBufferName };
            // Shadow attenuation is data, not color: linear R8 (R8 sRGB does not exist on most GPUs).
            shadowCopyBuffer.GetTemporaryRT(ScreenShadowsId, -1, -1, 0, FilterMode.Bilinear, RenderTextureFormat.R8,
                                            RenderTextureReadWrite.Linear);
            shadowCopyBuffer.Blit(BuiltinRenderTextureType.CurrentActive, ScreenShadowsId);
            shadowCopyBuffer.SetGlobalFloat(ScreenShadowsEnabledId, 1f);
            sun.AddCommandBuffer(LightEvent.AfterScreenspaceMask, shadowCopyBuffer);
            shadowLight = sun;
        }

        private static void DetachShadowCopy()
        {
            if (shadowLight != null && shadowCopyBuffer != null)
            {
                shadowLight.RemoveCommandBuffer(LightEvent.AfterScreenspaceMask, shadowCopyBuffer);
            }

            shadowCopyBuffer?.Release();
            shadowCopyBuffer = null;
            shadowLight = null;
        }

        // Each camera starts without shadows; the sun's shadow copy turns them on if this camera renders any.
        private static void ResetScreenShadows(Camera camera)
        {
            Shader.SetGlobalFloat(ScreenShadowsEnabledId, 0f);
        }

        private static Light FindSun()
        {
            Light sun = RenderSettings.sun;
            if (sun != null && sun.isActiveAndEnabled)
            {
                return sun;
            }

            foreach (Light candidate in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (candidate.type == LightType.Directional && candidate.isActiveAndEnabled)
                {
                    return candidate;
                }
            }

            return null;
        }
    }
}
