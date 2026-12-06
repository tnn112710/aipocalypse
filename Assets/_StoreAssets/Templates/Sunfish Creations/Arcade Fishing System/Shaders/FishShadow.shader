// Sunfish Fish Shadow (URP and Built-in).
// Paints a fish as a flat, unlit shadow silhouette so it stays readable under the Sunfish Water.
// The silhouette is drawn after the water (Transparent+50) as an overlay: anything drawn before the water gets mixed with
// the water body color, which washes dark colors out. On top, Shadow Color alpha controls how much of the water it
// replaces, so dark and black shadows keep full contrast. Depth testing against the scene still hides it behind the shore.
// A depth-only pre-pass writes the fish depth first so overlapping parts (fins over body) don't blend twice.
// No ShadowCaster pass: the shadow itself never casts a shadow on the lakebed.
Shader "Sunfish/Fish Shadow"
{
    Properties
    {
        [Header(Shadow)]
        [HDR] _ShadowColor ("Shadow Color (alpha = opacity over the water)", Color) = (0, 0, 0, 0.85)
        _EdgeDarkening ("Edge Darkening", Range(0, 1)) = 0.5
        _EdgePower ("Edge Falloff Power", Range(0.1, 8)) = 2

        [Header(Edge Line)]
        [HDR] _EdgeLineColor ("Edge Line Color (alpha = strength)", Color) = (3.44, 3.44, 3.44, 0.467)
        _EdgeLineWidth ("Edge Line Width", Range(0, 1)) = 0.5
        _EdgeLineSoftness ("Edge Line Softness", Range(0.001, 1)) = 0.45

        [Header(Alpha Cutout)]
        [Toggle(_ALPHATEST_ON)] _AlphaClip ("Enable Alpha Cutout (fins / tail cards)", Float) = 0
        _BaseMap ("Shape Texture (alpha only)", 2D) = "white" {}
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0

        [Header(Rendering)]
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull Mode", Float) = 2

        // Driven per fish from script (MaterialPropertyBlock) to fade freshly spawned fish in. Leave at 1 on the material.
        [HideInInspector] _Fade ("Fade", Range(0, 1)) = 1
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
            "Queue" = "Transparent+50"
            "IgnoreProjector" = "True"
        }

        // Runs before the Forward pass (URP draws SRPDefaultUnlit first): writes the fish depth only, so the
        // overlay below keeps just the front-most surface and overlapping parts never darken twice.
        Pass
        {
            Name "OverlayDepthPrepass"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            ZWrite On
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex FishShadowVertex
            #pragma fragment FishShadowPrepassFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #include "Includes/FishShadow.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            // Premultiplied alpha over the water: alpha replaces the water, HDR color adds light on top
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex FishShadowVertex
            #pragma fragment FishShadowFragment
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #include "Includes/FishShadow.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex FishShadowVertex
            #pragma fragment FishShadowDepthFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #include "Includes/FishShadow.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex FishShadowVertex
            #pragma fragment FishShadowDepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #include "Includes/FishShadow.hlsl"
            ENDHLSL
        }
    }

    // High Definition Render Pipeline: the depth pre-pass (ForwardOnly) then the overlay (SRPDefaultUnlit); HDRP draws
    // an object's transparent passes in that order. Unlit like HDRP's Unlit shader, fogged by HDRP's Fog.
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
            "Queue" = "Transparent+50"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "OverlayDepthPrepass"
            Tags { "LightMode" = "ForwardOnly" }

            ZWrite On
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex FishShadowVertex
            #pragma fragment FishShadowPrepassFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #define SUNFISH_HDRP
            #include "Includes/FishShadow.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "Overlay"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex FishShadowVertex
            #pragma fragment FishShadowFragmentHDRP
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #define SUNFISH_HDRP
            #include "Includes/FishShadow.hlsl"

            half4 FishShadowFragmentHDRP(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                half4 color = FishShadowFragment(input, isFrontFace);
                color.rgb = SunfishApplyFog(color.rgb, input.positionCS, input.positionWS, color.a);
                return color;
            }
            ENDHLSL
        }
    }

    // Built-in Render Pipeline: the depth pre-pass and the overlay, run in order. Built-in only puts opaque objects in the
    // camera depth texture, so there are no depth passes.
    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+50"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "OverlayDepthPrepass"

            ZWrite On
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex FishShadowVertex
            #pragma fragment FishShadowPrepassFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #define SUNFISH_BUILTIN
            #include "Includes/FishShadow.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "Forward"

            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex FishShadowVertex
            #pragma fragment FishShadowFragment
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #define SUNFISH_BUILTIN
            #include "Includes/FishShadow.hlsl"
            ENDHLSL
        }
    }

    FallBack Off
}
