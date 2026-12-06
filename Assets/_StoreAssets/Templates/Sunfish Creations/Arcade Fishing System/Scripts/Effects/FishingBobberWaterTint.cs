using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Recolors the bobber water effects to match the water it lands on, using that water's
    /// <see cref="WaterEffectsPaletteOverride"/>. On water without a palette the effects keep their prefab colors.
    /// Put it on the bobber's effects object, inside a <see cref="FishingBobber"/>.
    /// Colors are applied per renderer, so the shared effect materials are never modified.
    /// </summary>
    public class FishingBobberWaterTint : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int FoamColorId = Shader.PropertyToID("_FoamColor");

        [Tooltip("Renderers of the wake turbulence (Water Turbulence material). They get the palette's wake, glow and foam colors.")]
        [SerializeField] private Renderer[] wakeRenderers = new Renderer[0];

        // Wake color the effect gradients were authored for (the Sunfish Water sea). Gradient colors are shifted from it to the palette.
        private static readonly Color AuthoredWakeColor = new Color(0.18f, 0.71f, 0.76f, 1f);
        private const float DivisionEpsilon = 0.0001f;

        [Tooltip("Bubble particles that get the palette's bubble color.")]
        [SerializeField] private ParticleSystem[] bubbleParticles = new ParticleSystem[0];

        [Tooltip("Particles whose Color over Lifetime gradient was painted in the sea's teal (splash, wake streaks). Their colors are shifted toward the palette's wake color; whites stay white.")]
        [SerializeField] private ParticleSystem[] gradientParticles = new ParticleSystem[0];

        private FishingBobber bobber;
        private ParticleSystem.MinMaxGradient[] authoredBubbleColors;
        private ParticleSystem.MinMaxGradient[] authoredGradients;
        private MaterialPropertyBlock propertyBlock;
        private WaterEffectsPalette appliedPalette;

        private void Awake()
        {
            bobber = GetComponentInParent<FishingBobber>(true);
            propertyBlock = new MaterialPropertyBlock();
            authoredBubbleColors = new ParticleSystem.MinMaxGradient[bubbleParticles.Length];
            for (int i = 0; i < bubbleParticles.Length; i++)
            {
                if (bubbleParticles[i] != null)
                {
                    authoredBubbleColors[i] = bubbleParticles[i].main.startColor;
                }
            }

            authoredGradients = new ParticleSystem.MinMaxGradient[gradientParticles.Length];
            for (int i = 0; i < gradientParticles.Length; i++)
            {
                if (gradientParticles[i] != null)
                {
                    authoredGradients[i] = gradientParticles[i].colorOverLifetime.color;
                }
            }
        }

        private void OnEnable()
        {
            if (bobber != null)
            {
                bobber.Landed += OnLanded;
            }
        }

        private void OnDisable()
        {
            if (bobber != null)
            {
                bobber.Landed -= OnLanded;
            }
        }

        private void OnLanded()
        {
            WaterEffectsPalette palette = WaterEffectsPaletteOverride.FindPaletteAt(bobber.transform.position);
            if (palette == appliedPalette)
            {
                return;
            }

            if (palette != null)
            {
                ApplyPalette(palette);
            }
            else
            {
                RestoreAuthoredColors();
            }

            appliedPalette = palette;
        }

        private void ApplyPalette(WaterEffectsPalette palette)
        {
            foreach (Renderer wakeRenderer in wakeRenderers)
            {
                if (wakeRenderer == null)
                {
                    continue;
                }

                wakeRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(BaseColorId, palette.WakeColor);
                propertyBlock.SetColor(EmissionColorId, palette.WakeGlowColor);
                propertyBlock.SetColor(FoamColorId, palette.FoamColor);
                wakeRenderer.SetPropertyBlock(propertyBlock);
            }

            foreach (ParticleSystem bubbles in bubbleParticles)
            {
                if (bubbles != null)
                {
                    ParticleSystem.MainModule main = bubbles.main;
                    main.startColor = palette.BubbleColor;
                }
            }

            for (int i = 0; i < gradientParticles.Length; i++)
            {
                if (gradientParticles[i] != null)
                {
                    ParticleSystem.ColorOverLifetimeModule colorOverLifetime = gradientParticles[i].colorOverLifetime;
                    colorOverLifetime.color = ShiftGradient(authoredGradients[i], palette.WakeColor);
                }
            }
        }

        private static ParticleSystem.MinMaxGradient ShiftGradient(ParticleSystem.MinMaxGradient source, Color targetWake)
        {
            ParticleSystem.MinMaxGradient shifted = source;
            shifted.color = ShiftColor(source.color, targetWake);
            shifted.colorMin = ShiftColor(source.colorMin, targetWake);
            shifted.colorMax = ShiftColor(source.colorMax, targetWake);
            shifted.gradient = ShiftGradient(source.gradient, targetWake);
            shifted.gradientMin = ShiftGradient(source.gradientMin, targetWake);
            shifted.gradientMax = ShiftGradient(source.gradientMax, targetWake);
            return shifted;
        }

        private static Gradient ShiftGradient(Gradient source, Color targetWake)
        {
            if (source == null)
            {
                return null;
            }

            GradientColorKey[] colorKeys = source.colorKeys;
            for (int i = 0; i < colorKeys.Length; i++)
            {
                colorKeys[i].color = ShiftColor(colorKeys[i].color, targetWake);
            }

            Gradient shifted = new Gradient { mode = source.mode };
            shifted.SetKeys(colorKeys, source.alphaKeys);
            return shifted;
        }

        // Rotates the hue and scales saturation and brightness by how the target wake differs from the authored one.
        // Brightness is only scaled on saturated colors, so white and pale foam keys keep their brightness.
        private static Color ShiftColor(Color color, Color targetWake)
        {
            Color.RGBToHSV(AuthoredWakeColor, out float authoredHue, out float authoredSaturation, out float authoredValue);
            Color.RGBToHSV(targetWake, out float targetHue, out float targetSaturation, out float targetValue);
            Color.RGBToHSV(color, out float hue, out float saturation, out float value);

            float newHue = Mathf.Repeat(hue + targetHue - authoredHue, 1f);
            float newSaturation = Mathf.Clamp01(saturation * targetSaturation / Mathf.Max(authoredSaturation, DivisionEpsilon));
            float valueScale = Mathf.Lerp(1f, targetValue / Mathf.Max(authoredValue, DivisionEpsilon), saturation);
            Color shifted = Color.HSVToRGB(newHue, newSaturation, Mathf.Clamp01(value * valueScale));
            shifted.a = color.a;
            return shifted;
        }

        private void RestoreAuthoredColors()
        {
            foreach (Renderer wakeRenderer in wakeRenderers)
            {
                if (wakeRenderer != null)
                {
                    wakeRenderer.SetPropertyBlock(null);
                }
            }

            for (int i = 0; i < bubbleParticles.Length; i++)
            {
                if (bubbleParticles[i] != null)
                {
                    ParticleSystem.MainModule main = bubbleParticles[i].main;
                    main.startColor = authoredBubbleColors[i];
                }
            }

            for (int i = 0; i < gradientParticles.Length; i++)
            {
                if (gradientParticles[i] != null)
                {
                    ParticleSystem.ColorOverLifetimeModule colorOverLifetime = gradientParticles[i].colorOverLifetime;
                    colorOverLifetime.color = authoredGradients[i];
                }
            }
        }
    }
}
