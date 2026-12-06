using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Colors of the bobber water effects (wake, foam, bubbles) for one kind of water, such as a lake or a river.
    /// Assign it to a body of water with a <see cref="WaterEffectsPaletteOverride"/>. Water without one keeps the
    /// colors authored on the effect prefabs.
    /// </summary>
    [CreateAssetMenu(fileName = "Water Effects Palette", menuName = "Sunfish Creations/Fishing/Water Effects Palette")]
    public class WaterEffectsPalette : ScriptableObject
    {
        // Defaults match the colors authored on the bobber effects for the Sunfish Water sea material.
        private static readonly Color DefaultWakeColor = new Color(0.18f, 0.71f, 0.76f, 1f);
        private static readonly Color DefaultWakeGlowColor = new Color(0.15f, 0.5f, 0.48f, 1f);
        private static readonly Color DefaultFoamColor = new Color(1f, 0.99f, 0.96f, 0.85f);
        private static readonly Color DefaultBubbleColor = new Color(0.365f, 0.6f, 0.729f, 1f);

        [Tooltip("Main color of the turbulent water stirred up by a hooked fish. Usually close to the water's shallow color.")]
        [SerializeField] private Color wakeColor = DefaultWakeColor;

        [Tooltip("Soft glow added to the wake so it reads in shadow. Usually a darker version of the wake color.")]
        [SerializeField] private Color wakeGlowColor = DefaultWakeGlowColor;

        [Tooltip("Color of the foam on the wake (alpha = strength). Usually matches the water's foam color.")]
        [SerializeField] private Color foamColor = DefaultFoamColor;

        [Tooltip("Tint of the bubbles that rise when a fish bites.")]
        [SerializeField] private Color bubbleColor = DefaultBubbleColor;

        /// <summary>Main color of the wake turbulence.</summary>
        public Color WakeColor => wakeColor;

        /// <summary>Glow (emission) color of the wake turbulence.</summary>
        public Color WakeGlowColor => wakeGlowColor;

        /// <summary>Foam color of the wake turbulence (alpha = strength).</summary>
        public Color FoamColor => foamColor;

        /// <summary>Tint of the bite bubbles.</summary>
        public Color BubbleColor => bubbleColor;

        /// <summary>Overwrites every color of the palette. Used by the "copy from water material" tool.</summary>
        /// <param name="wake">Main wake color.</param>
        /// <param name="wakeGlow">Wake glow color.</param>
        /// <param name="foam">Wake foam color.</param>
        /// <param name="bubbles">Bite bubble tint.</param>
        public void SetColors(Color wake, Color wakeGlow, Color foam, Color bubbles)
        {
            wakeColor = wake;
            wakeGlowColor = wakeGlow;
            foamColor = foam;
            bubbleColor = bubbles;
        }
    }
}
