using SunfishCreations.Common;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Gives a body of water its own bobber effect colors (wake, foam, bubbles), for example a green lake next to a blue sea.
    /// Put it on the water object next to its <see cref="SunfishWaterSurface"/>. Water without one keeps the colors
    /// authored on the effect prefabs.
    /// </summary>
    [RequireComponent(typeof(SunfishWaterSurface))]
    public class WaterEffectsPaletteOverride : MonoBehaviour
    {
        private static readonly int ShallowColorId = Shader.PropertyToID("_ShallowColor");
        private static readonly int FoamColorId = Shader.PropertyToID("_FoamColor");

        // How the "copy from water material" tool derives the effect colors from the water's own colors.
        private const float WakeGlowBrightness = 0.68f;
        private const float BubbleWhiteBlend = 0.3f;
        private const float BubbleBrightness = 0.85f;
        private const float FoamStrength = 0.85f;

        [Tooltip("Colors used by the bobber effects on this water. Create one with Create > Sunfish Creations > Fishing > Water Effects Palette, or fill it from the water with the component menu \"Copy Colors From Water Material\".")]
        [SerializeField] private WaterEffectsPalette palette;

        /// <summary>The palette of this water, or null to keep the prefab colors.</summary>
        public WaterEffectsPalette Palette => palette;

        /// <summary>Finds the effect palette of the water under a world point.</summary>
        /// <param name="worldPosition">World point to look under. Its height is ignored.</param>
        /// <returns>The palette of that water, or null if the water has none (or there is no water).</returns>
        public static WaterEffectsPalette FindPaletteAt(Vector3 worldPosition)
        {
            if (SunfishWaterSurface.TryFindSurface(worldPosition, out SunfishWaterSurface surface)
                && surface.TryGetComponent(out WaterEffectsPaletteOverride paletteOverride)
                && paletteOverride.isActiveAndEnabled)
            {
                return paletteOverride.palette;
            }

            return null;
        }

#if UNITY_EDITOR
        [ContextMenu("Copy Colors From Water Material")]
        private void CopyColorsFromWaterMaterial()
        {
            Renderer waterRenderer = GetComponent<Renderer>();
            Material material = waterRenderer != null ? waterRenderer.sharedMaterial : null;
            if (palette == null || material == null || !material.HasProperty(ShallowColorId) || !material.HasProperty(FoamColorId))
            {
                Debug.LogWarning("Assign a palette and a Sunfish Water material first.", this);
                return;
            }

            Color shallow = material.GetColor(ShallowColorId);
            Color wake = new Color(shallow.r, shallow.g, shallow.b, 1f);
            Color wakeGlow = new Color(wake.r * WakeGlowBrightness, wake.g * WakeGlowBrightness, wake.b * WakeGlowBrightness, 1f);
            Color waterFoam = material.GetColor(FoamColorId);
            Color foam = new Color(waterFoam.r, waterFoam.g, waterFoam.b, FoamStrength);
            Color bubbles = Color.Lerp(wake, Color.white, BubbleWhiteBlend) * BubbleBrightness;
            bubbles.a = 1f;

            UnityEditor.Undo.RecordObject(palette, "Copy Colors From Water Material");
            palette.SetColors(wake, wakeGlow, foam, bubbles);
            UnityEditor.EditorUtility.SetDirty(palette);
        }
#endif
    }
}
