// Sunfish Fishing Cast Preview (URP and Built-in).
// Aimed cast feedback, drawn as soft glowing overlays. One shader, two shapes (pick with the Shape dropdown):
// - Arc: for a LineRenderer (Texture Mode: Stretch). Glowing beads flow along a faint guide line from the rod toward
//   the landing point. The script sends the arc length in meters (_ArcLength) so the beads keep their spacing while
//   the cast is charged.
// - Target: for a quad lying on the landing surface. A soft core, a broken ring of rotating notches and ripples that
//   expand outward like the bobber's future splash.
// _Validity (0 = cannot cast here, 1 = fishable water) is eased by the script and blends the two colors, and slows the
// motion down when the cast is not valid. Drawn after the water and the fish shadows (Transparent+50) so it stays on top.
Shader "Sunfish/Fishing Cast Preview"
{
    Properties
    {
        [KeywordEnum(Arc, Target)] _Shape ("Shape", Float) = 0

        [Header(Colors)]
        [HDR] _ValidColor ("Valid Color (fishable water)", Color) = (0.35, 2.2, 1.9, 1)
        [HDR] _InvalidColor ("Invalid Color (cannot cast)", Color) = (2.4, 0.55, 0.4, 1)
        _Validity ("Validity (set by script)", Range(0, 1)) = 1
        _Opacity ("Opacity", Range(0, 1)) = 0.9
        _InvalidMotionScale ("Motion Speed When Invalid", Range(0, 1)) = 0.3

        [Header(Arc)]
        _ArcLength ("Arc Length (meters, set by script)", Float) = 10
        _BeadSpacing ("Bead Spacing (meters)", Range(0.1, 3)) = 0.55
        _BeadFill ("Bead Length (fraction of spacing)", Range(0.05, 0.95)) = 0.45
        _FlowSpeed ("Flow Speed (beads per second)", Range(0, 10)) = 2.5
        _GuideLineStrength ("Guide Line Strength", Range(0, 1)) = 0.25
        _StartFadeLength ("Fade In Length From Rod (meters)", Range(0, 5)) = 1.2
        _HiddenArcPortion ("Hidden Arc Portion (from the player, 0 = whole arc visible)", Range(0, 1)) = 0
        _RevealBlend ("Reveal Blend (fraction of the arc used to fade in)", Range(0, 1)) = 0

        [Header(Target)]
        _RingRadius ("Ring Radius (0 to 1 of the quad)", Range(0.2, 0.95)) = 0.78
        _RingWidth ("Ring Width", Range(0.01, 0.3)) = 0.07
        _NotchCount ("Notch Count", Range(2, 16)) = 6
        _NotchGap ("Notch Gap (fraction)", Range(0, 0.9)) = 0.3
        _SpinSpeed ("Notch Spin Speed (turns per second)", Range(-2, 2)) = 0.12
        _CoreStrength ("Core Glow Strength", Range(0, 1)) = 0.35
        _RippleSpeed ("Ripple Speed (per second)", Range(0, 4)) = 0.9
        _RippleWidth ("Ripple Width", Range(0.01, 0.3)) = 0.06
    }

    SubShader
    {
        // Skipped when URP is not installed, so the project still imports cleanly under other pipelines.
        PackageRequirements
        {
            "com.unity.render-pipelines.universal": "17.0.0"
        }

        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+60"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "CastPreview"
            Tags { "LightMode" = "UniversalForward" }

            // Premultiplied alpha: HDR colors glow under bloom without washing out bright ground.
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma shader_feature_local _SHAPE_ARC _SHAPE_TARGET
            #pragma multi_compile_instancing

            #include "Includes/FishingCastPreview.hlsl"
            ENDHLSL
        }
    }

    // High Definition Render Pipeline: same pass, unlit like HDRP's Unlit shader.
    SubShader
    {
        PackageRequirements
        {
            "com.unity.render-pipelines.high-definition": "17.0.0"
        }

        Tags
        {
            "RenderPipeline" = "HDRenderPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+60"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "CastPreview"
            Tags { "LightMode" = "ForwardOnly" }

            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #pragma shader_feature_local _SHAPE_ARC _SHAPE_TARGET
            #pragma multi_compile_instancing

            #define SUNFISH_HDRP
            #include "Includes/FishingCastPreview.hlsl"
            ENDHLSL
        }
    }

    // Built-in Render Pipeline: same pass, unlit.
    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+60"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "CastPreview"

            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma shader_feature_local _SHAPE_ARC _SHAPE_TARGET
            #pragma multi_compile_instancing

            #define SUNFISH_BUILTIN
            #include "Includes/FishingCastPreview.hlsl"
            ENDHLSL
        }
    }

    FallBack Off
}
