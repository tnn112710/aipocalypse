// Made with Amplify Shader Editor v1.9.7.1
// Available at the Unity Asset Store - http://u3d.as/y3X 
Shader "Vefects/SH_Vefects_VFX_BIRP_LVL_Up_Test"
{
	Properties
	{
		_EmissiveIntensity("Emissive Intensity", Float) = 1
		_GlobalSpeed("Global Speed", Float) = 1
		[Space(33)][Header(Color Gradient)][Space(13)]_ColorGradientMask("Color Gradient Mask", 2D) = "white" {}
		_ColorGradientScale("Color Gradient Scale", Vector) = (1,1,0,0)
		_ColorGradientSpeed("Color Gradient Speed", Vector) = (0,0,0,0)
		_UseColor("Use Color", Range( 0 , 1)) = 0
		[Space(33)][Header(Erosion)][Space(13)]_ErosionTexture("Erosion Texture", 2D) = "white" {}
		_ErosionScale("Erosion Scale", Vector) = (1,1,0,0)
		_ErosionSpeed("Erosion Speed", Vector) = (0,0,0,0)
		_ErosionPower("Erosion Power", Float) = 1
		_ErosionMultiply("Erosion Multiply", Float) = 1
		_ErosionSub("Erosion Sub", Float) = 0
		_ErosionIntensity("Erosion Intensity", Float) = 0
		[Space(33)][Header(Mask)][Space(13)]_MaskTexture("Mask Texture", 2D) = "white" {}
		_MaskScale("Mask Scale", Vector) = (1,1,0,0)
		_MaskOffset("Mask Offset", Vector) = (0,0,0,0)
		_MaskPower("Mask Power", Float) = 1
		_MaskMultiply("Mask Multiply", Float) = 1
		[Space(33)][Header(Distortion)][Space(13)]_DistortionTexture("Distortion Texture", 2D) = "white" {}
		_DistortionScale("Distortion Scale", Vector) = (1,1,0,0)
		_DistortionSpeed("Distortion Speed", Vector) = (0,0,0,0)
		_DistortionAmount("Distortion Amount", Float) = 0
		_DistortionMaskIntensity("Distortion Mask Intensity", Float) = 1
		_CameraOffset("Camera Offset", Float) = 0
		[Space(33)][Header(AR)][Space(13)]_Cull("Cull", Float) = 2
		_Src("Src", Float) = 5
		_Dst("Dst", Float) = 10
		_ZWrite("ZWrite", Float) = 0
		_ZTest("ZTest", Float) = 2
		[HideInInspector] _texcoord( "", 2D ) = "white" {}
		[HideInInspector] _texcoord2( "", 2D ) = "white" {}
		[HideInInspector] __dirty( "", Int ) = 1
	}

	SubShader
	{
		Tags{ "RenderType" = "Transparent"  "Queue" = "Transparent+0" "IsEmissive" = "true"  }
		Cull [_Cull]
		ZWrite [_ZWrite]
		ZTest [_ZTest]
		Blend [_Src] [_Dst]
		
		CGINCLUDE
		#include "UnityShaderVariables.cginc"
		#include "UnityPBSLighting.cginc"
		#include "Lighting.cginc"
		#pragma target 4.5
		#define ASE_VERSION 19701
		#undef TRANSFORM_TEX
		#define TRANSFORM_TEX(tex,name) float4(tex.xy * name##_ST.xy + name##_ST.zw, tex.z, tex.w)
		struct Input
		{
			float3 worldPos;
			float4 uv_texcoord;
			float4 uv2_texcoord2;
			float4 vertexColor : COLOR;
		};

		uniform float _Cull;
		uniform float _Src;
		uniform float _Dst;
		uniform float _ZWrite;
		uniform float _ZTest;
		uniform float _CameraOffset;
		uniform sampler2D _MaskTexture;
		uniform sampler2D _DistortionTexture;
		uniform float _GlobalSpeed;
		uniform float2 _DistortionSpeed;
		uniform float2 _DistortionScale;
		uniform float _DistortionAmount;
		uniform float _DistortionMaskIntensity;
		uniform float2 _MaskScale;
		uniform float2 _MaskOffset;
		uniform float _UseColor;
		uniform float3 Color_02;
		uniform float3 Color_01;
		uniform sampler2D _ColorGradientMask;
		uniform float2 _ColorGradientSpeed;
		uniform float2 _ColorGradientScale;
		uniform float _MaskPower;
		uniform float _MaskMultiply;
		uniform float _ErosionSub;
		uniform sampler2D _ErosionTexture;
		uniform float2 _ErosionSpeed;
		uniform float2 _ErosionScale;
		uniform float _ErosionPower;
		uniform float _ErosionMultiply;
		uniform float _ErosionIntensity;
		uniform float _EmissiveIntensity;

		void vertexDataFunc( inout appdata_full v, out Input o )
		{
			UNITY_INITIALIZE_OUTPUT( Input, o );
			float3 ase_worldPos = mul( unity_ObjectToWorld, v.vertex );
			float3 CameraOffset359 = ( ( ase_worldPos - _WorldSpaceCameraPos ) * float3( ( ( v.texcoord3.xy + _CameraOffset ) * float2( 0.01,0 ) ) ,  0.0 ) );
			v.vertex.xyz += CameraOffset359;
			v.vertex.w = 1;
		}

		inline half4 LightingUnlit( SurfaceOutput s, half3 lightDir, half atten )
		{
			return half4 ( 0, 0, 0, s.Alpha );
		}

		void surf( Input i , inout SurfaceOutput o )
		{
			float3 temp_cast_0 = (1.0).xxx;
			float windSpeed256 = ( _GlobalSpeed * _Time.y );
			float2 panner261 = ( windSpeed256 * _DistortionSpeed + ( i.uv_texcoord.xy * _DistortionScale ));
			float randomOffset373 = i.uv2_texcoord2.z;
			float Distortion277 = ( saturate( ( tex2D( _DistortionTexture, ( panner261 + ( randomOffset373 / 1.15 ) ) ).g * 0.1 ) ) * _DistortionAmount );
			float2 uvs_TexCoord288 = i.uv_texcoord;
			uvs_TexCoord288.xy = i.uv_texcoord.xy * _MaskScale + _MaskOffset;
			float4 tex2DNode296 = tex2D( _MaskTexture, ( ( Distortion277 * _DistortionMaskIntensity ) + uvs_TexCoord288.xy ) );
			float3 lerpResult336 = lerp( temp_cast_0 , (tex2DNode296).rgb , _UseColor);
			float2 panner338 = ( windSpeed256 * _ColorGradientSpeed + ( i.uv_texcoord.xy * _ColorGradientScale ));
			float3 lerpResult335 = lerp( Color_02 , Color_01 , tex2D( _ColorGradientMask, panner338 ).g);
			float3 Color339 = lerpResult335;
			float temp_output_306_0 = saturate( ( saturate( pow( tex2DNode296.g , _MaskPower ) ) * _MaskMultiply ) );
			float2 panner281 = ( windSpeed256 * _ErosionSpeed + ( i.uv_texcoord.xy * _ErosionScale ));
			float noises302 = saturate( ( saturate( pow( tex2D( _ErosionTexture, ( ( panner281 + Distortion277 ) + ( randomOffset373 / 0.96 ) ) ).g , _ErosionPower ) ) * _ErosionMultiply ) );
			float lerpResult310 = lerp( temp_output_306_0 , noises302 , _ErosionIntensity);
			float temp_output_322_0 = saturate( ( saturate( ( temp_output_306_0 - ( _ErosionSub + i.uv_texcoord.z ) ) ) * saturate( lerpResult310 ) ) );
			float temp_output_331_0 = saturate( temp_output_322_0 );
			float temp_output_358_0 = saturate( ( i.vertexColor.a * temp_output_331_0 ) );
			o.Emission = ( ( ( ( ( float4( lerpResult336 , 0.0 ) * ( i.vertexColor * float4( (Color339).xyz , 0.0 ) ) ) * temp_output_331_0 ) * temp_output_358_0 ) * i.uv_texcoord.w ) * _EmissiveIntensity ).rgb;
			o.Alpha = temp_output_358_0;
		}

		ENDCG
		CGPROGRAM
		#pragma surface surf Unlit keepalpha fullforwardshadows vertex:vertexDataFunc 

		ENDCG
		Pass
		{
			Name "ShadowCaster"
			Tags{ "LightMode" = "ShadowCaster" }
			ZWrite On
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 4.5
			#pragma multi_compile_shadowcaster
			#pragma multi_compile UNITY_PASS_SHADOWCASTER
			#pragma skip_variants FOG_LINEAR FOG_EXP FOG_EXP2
			#include "HLSLSupport.cginc"
			#if ( SHADER_API_D3D11 || SHADER_API_GLCORE || SHADER_API_GLES || SHADER_API_GLES3 || SHADER_API_METAL || SHADER_API_VULKAN )
				#define CAN_SKIP_VPOS
			#endif
			#include "UnityCG.cginc"
			#include "Lighting.cginc"
			#include "UnityPBSLighting.cginc"
			sampler3D _DitherMaskLOD;
			struct v2f
			{
				V2F_SHADOW_CASTER;
				float4 customPack1 : TEXCOORD1;
				float4 customPack2 : TEXCOORD2;
				float3 worldPos : TEXCOORD3;
				half4 color : COLOR0;
				UNITY_VERTEX_INPUT_INSTANCE_ID
				UNITY_VERTEX_OUTPUT_STEREO
			};
			v2f vert( appdata_full v )
			{
				v2f o;
				UNITY_SETUP_INSTANCE_ID( v );
				UNITY_INITIALIZE_OUTPUT( v2f, o );
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO( o );
				UNITY_TRANSFER_INSTANCE_ID( v, o );
				Input customInputData;
				vertexDataFunc( v, customInputData );
				float3 worldPos = mul( unity_ObjectToWorld, v.vertex ).xyz;
				half3 worldNormal = UnityObjectToWorldNormal( v.normal );
				o.customPack1.xyzw = customInputData.uv_texcoord;
				o.customPack1.xyzw = v.texcoord;
				o.customPack2.xyzw = customInputData.uv2_texcoord2;
				o.customPack2.xyzw = v.texcoord1;
				o.worldPos = worldPos;
				TRANSFER_SHADOW_CASTER_NORMALOFFSET( o )
				o.color = v.color;
				return o;
			}
			half4 frag( v2f IN
			#if !defined( CAN_SKIP_VPOS )
			, UNITY_VPOS_TYPE vpos : VPOS
			#endif
			) : SV_Target
			{
				UNITY_SETUP_INSTANCE_ID( IN );
				Input surfIN;
				UNITY_INITIALIZE_OUTPUT( Input, surfIN );
				surfIN.uv_texcoord = IN.customPack1.xyzw;
				surfIN.uv2_texcoord2 = IN.customPack2.xyzw;
				float3 worldPos = IN.worldPos;
				half3 worldViewDir = normalize( UnityWorldSpaceViewDir( worldPos ) );
				surfIN.worldPos = worldPos;
				surfIN.vertexColor = IN.color;
				SurfaceOutput o;
				UNITY_INITIALIZE_OUTPUT( SurfaceOutput, o )
				surf( surfIN, o );
				#if defined( CAN_SKIP_VPOS )
				float2 vpos = IN.pos;
				#endif
				half alphaRef = tex3D( _DitherMaskLOD, float3( vpos.xy * 0.25, o.Alpha * 0.9375 ) ).a;
				clip( alphaRef - 0.01 );
				SHADOW_CASTER_FRAGMENT( IN )
			}
			ENDCG
		}
	}
	Fallback "Diffuse"
	CustomEditor "ASEMaterialInspector"
}
/*ASEBEGIN
Version=19701
Node;AmplifyShaderEditor.CommentaryNode;250;-8496,-2960;Inherit;False;786;417;Register Wind Speed;4;256;254;252;251;;0,0,0,1;0;0
Node;AmplifyShaderEditor.SimpleTimeNode;251;-8448,-2656;Inherit;False;1;0;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;252;-8448,-2912;Inherit;False;Property;_GlobalSpeed;Global Speed;2;0;Create;True;0;0;0;False;0;False;1;0.2;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;253;-7424,-3024;Inherit;False;2502.5;663.612;Heat Haze;16;277;270;267;266;264;263;262;261;260;259;258;257;255;378;379;380;;0,0,0,1;0;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;254;-8192,-2912;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.TexCoordVertexDataNode;372;-640,-1024;Inherit;False;1;4;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.TextureCoordinatesNode;255;-7216,-2864;Inherit;False;0;-1;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.RegisterLocalVarNode;256;-7936,-2912;Inherit;False;windSpeed;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.Vector2Node;257;-7232,-2736;Inherit;False;Property;_DistortionScale;Distortion Scale;20;0;Create;True;0;0;0;False;0;False;1,1;1,0.5;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.RegisterLocalVarNode;373;-384,-1024;Inherit;False;randomOffset;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;258;-6960,-2864;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.GetLocalVarNode;259;-6560,-2592;Inherit;False;256;windSpeed;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.Vector2Node;260;-6800,-2768;Inherit;False;Property;_DistortionSpeed;Distortion Speed;21;0;Create;True;0;0;0;False;0;False;0,0;0.4,-0.75;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.GetLocalVarNode;378;-6288,-2624;Inherit;False;373;randomOffset;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.PannerNode;261;-6320,-2864;Inherit;False;3;0;FLOAT2;0,0;False;2;FLOAT2;0,0;False;1;FLOAT;1;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleDivideOpNode;380;-6392.699,-2465.678;Inherit;False;2;0;FLOAT;0;False;1;FLOAT;1.15;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode;379;-6224,-2544;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.RangedFloatNode;262;-5888,-2672;Inherit;False;Constant;_Float0;Float 0;8;0;Create;True;0;0;0;False;0;False;0.1;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SamplerNode;263;-6064,-2864;Inherit;True;Property;_DistortionTexture;Distortion Texture;19;0;Create;True;0;0;0;False;3;Space(33);Header(Distortion);Space(13);False;-1;None;None;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;264;-5680,-2864;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0.1;False;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;265;-9856,-1264;Inherit;False;2924.332;568.0625;EROSION;19;302;299;298;295;294;292;290;289;283;281;279;276;274;273;269;268;374;375;376;;0,0,0,1;0;0
Node;AmplifyShaderEditor.SaturateNode;266;-5552,-2864;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;267;-5376,-2704;Inherit;False;Property;_DistortionAmount;Distortion Amount;22;0;Create;True;0;0;0;False;0;False;0;2;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.TextureCoordinatesNode;268;-9760,-1136;Inherit;False;0;-1;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.Vector2Node;269;-9760,-1008;Inherit;False;Property;_ErosionScale;Erosion Scale;8;0;Create;True;0;0;0;False;0;False;1,1;1,1;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;270;-5376,-2864;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;273;-9120,-880;Inherit;False;256;windSpeed;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;274;-9504,-1136;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.Vector2Node;276;-9376,-1008;Inherit;False;Property;_ErosionSpeed;Erosion Speed;9;0;Create;True;0;0;0;False;0;False;0,0;0,-0.5;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.RegisterLocalVarNode;277;-5168,-2864;Inherit;False;Distortion;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;279;-8864,-880;Inherit;False;277;Distortion;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.PannerNode;281;-9120,-1136;Inherit;False;3;0;FLOAT2;0,0;False;2;FLOAT2;0,0;False;1;FLOAT;1;False;1;FLOAT2;0
Node;AmplifyShaderEditor.GetLocalVarNode;375;-8816,-1216;Inherit;False;373;randomOffset;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;271;-6480,96;Inherit;False;2391;470;Flame Mask;10;306;305;301;300;297;296;293;291;288;285;;0,0,0,1;0;0
Node;AmplifyShaderEditor.CommentaryNode;278;-6432,-720;Inherit;False;980;550;Distortion Mask;3;287;286;284;;0,0,0,1;0;0
Node;AmplifyShaderEditor.SimpleAddOpNode;283;-8864,-1136;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleDivideOpNode;376;-8576,-1232;Inherit;False;2;0;FLOAT;0;False;1;FLOAT;0.96;False;1;FLOAT;0
Node;AmplifyShaderEditor.Vector2Node;275;-6512,368;Inherit;False;Property;_MaskOffset;Mask Offset;16;0;Create;True;0;0;0;False;0;False;0,0;0,0;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.GetLocalVarNode;284;-6384,-416;Inherit;False;277;Distortion;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.Vector2Node;285;-6432,160;Inherit;False;Property;_MaskScale;Mask Scale;15;0;Create;True;0;0;0;False;0;False;1,1;1,2;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.RangedFloatNode;286;-6384,-288;Inherit;False;Property;_DistortionMaskIntensity;Distortion Mask Intensity;23;0;Create;True;0;0;0;False;0;False;1;-0.3;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode;374;-8752,-1136;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;287;-5872,-416;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.TextureCoordinatesNode;288;-6064,160;Inherit;False;0;-1;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0.28,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.RangedFloatNode;289;-8224,-992;Inherit;False;Property;_ErosionPower;Erosion Power;10;0;Create;True;0;0;0;False;0;False;1;1;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SamplerNode;290;-8624,-1136;Inherit;True;Property;_ErosionTexture;Erosion Texture;7;0;Create;True;0;0;0;False;3;Space(33);Header(Erosion);Space(13);False;-1;None;None;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.PowerNode;292;-7968,-1136;Inherit;False;False;2;0;FLOAT;0;False;1;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode;291;-5792,160;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.RangedFloatNode;293;-5040,352;Inherit;False;Property;_MaskPower;Mask Power;17;0;Create;True;0;0;0;False;0;False;1;1.4;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;294;-7968,-992;Inherit;False;Property;_ErosionMultiply;Erosion Multiply;11;0;Create;True;0;0;0;False;0;False;1;1;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SaturateNode;295;-7824,-1120;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SamplerNode;296;-5408,112;Inherit;True;Property;_MaskTexture;Mask Texture;14;0;Create;True;0;0;0;False;3;Space(33);Header(Mask);Space(13);False;-1;None;None;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.CommentaryNode;332;-4800,-2992;Inherit;False;1881.727;968.1263;COLOR;11;370;369;368;367;366;365;360;346;339;338;335;;0,0,0,1;0;0
Node;AmplifyShaderEditor.PowerNode;297;-4960,160;Inherit;False;False;2;0;FLOAT;0;False;1;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;298;-7664,-1104;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.TextureCoordinatesNode;346;-4752,-2432;Inherit;False;0;-1;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.Vector2Node;368;-4768,-2288;Inherit;False;Property;_ColorGradientScale;Color Gradient Scale;4;0;Create;True;0;0;0;False;0;False;1,1;1,1;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.SaturateNode;299;-7504,-1136;Inherit;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;300;-4576,336;Inherit;False;Property;_MaskMultiply;Mask Multiply;18;0;Create;True;0;0;0;False;0;False;1;1;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SaturateNode;301;-4768,160;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;360;-4496,-2432;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.Vector2Node;367;-4432,-2304;Inherit;False;Property;_ColorGradientSpeed;Color Gradient Speed;5;0;Create;True;0;0;0;False;0;False;0,0;0,0;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.GetLocalVarNode;369;-4352,-2112;Inherit;False;256;windSpeed;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;302;-7216,-1136;Inherit;False;noises;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;304;-3760,96;Inherit;False;Property;_ErosionSub;Erosion Sub;12;0;Create;True;0;0;0;False;0;False;0;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;305;-4560,160;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.TexCoordVertexDataNode;303;-4048,208;Inherit;False;0;4;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.PannerNode;338;-4112,-2432;Inherit;False;3;0;FLOAT2;0,0;False;2;FLOAT2;0,0;False;1;FLOAT;1;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SaturateNode;306;-4256,144;Inherit;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode;307;-3552,96;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;308;-3760,640;Inherit;False;302;noises;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;309;-3760,768;Inherit;False;Property;_ErosionIntensity;Erosion Intensity;13;0;Create;True;0;0;0;False;0;False;0;1;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SamplerNode;370;-3792,-2432;Inherit;True;Property;_ColorGradientMask;Color Gradient Mask;3;0;Create;True;0;0;0;False;3;Space(33);Header(Color Gradient);Space(13);False;-1;None;None;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.ColorNode;365;-3888,-2944;Inherit;False;Global;Color_02;Color_02;6;0;Create;True;0;0;0;True;0;False;1,1,1,0;1,0.2,0.2,1;True;False;0;6;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.ColorNode;366;-3888,-2688;Inherit;False;Global;Color_01;Color_01;5;0;Create;True;0;0;0;True;0;False;1,1,1,0;1,0.1,0.1,1;True;False;0;6;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.LerpOp;310;-3376,640;Inherit;True;3;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleSubtractOpNode;311;-3376,-32;Inherit;True;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.LerpOp;335;-3488,-2944;Inherit;True;3;0;FLOAT3;0,0,0;False;1;FLOAT3;0,0,0;False;2;FLOAT;0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.SaturateNode;314;-3024,544;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SaturateNode;315;-3120,16;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;339;-3184,-2960;Inherit;False;Color;-1;True;1;0;FLOAT3;0,0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;319;-2928,144;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.WireNode;344;-5056,-224;Inherit;False;1;0;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.GetLocalVarNode;345;-2496,128;Inherit;False;339;Color;1;0;OBJECT;;False;1;FLOAT3;0
Node;AmplifyShaderEditor.CommentaryNode;318;-2112,752;Inherit;False;827.241;685.6218;Depth Fade;5;331;328;326;324;323;;0,0,0,1;0;0
Node;AmplifyShaderEditor.SaturateNode;322;-2640,336;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;333;-2128,2048;Inherit;False;1170;806;Camera Offset;9;361;359;357;355;353;352;350;349;340;;0,0,0,1;0;0
Node;AmplifyShaderEditor.VertexColorNode;330;-2400,-112;Inherit;False;0;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.ComponentMaskNode;342;-2800,-304;Inherit;False;True;True;True;False;1;0;COLOR;0,0,0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.RangedFloatNode;343;-2560,-512;Inherit;False;Constant;_Float1;Float 1;28;0;Create;True;0;0;0;False;0;False;1;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;371;-2800,-432;Inherit;False;Property;_UseColor;Use Color;6;0;Create;True;0;0;0;False;0;False;0;0;0;1;0;1;FLOAT;0
Node;AmplifyShaderEditor.ComponentMaskNode;341;-2256,128;Inherit;False;True;True;True;False;1;0;FLOAT3;0,0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.CommentaryNode;329;-1104,736;Inherit;False;471;185;Particle System Opacity;2;358;334;;0,0,0,1;0;0
Node;AmplifyShaderEditor.TextureCoordinatesNode;340;-2064,2608;Inherit;False;3;-1;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.RangedFloatNode;361;-2064,2736;Inherit;False;Property;_CameraOffset;Camera Offset;25;0;Create;True;0;0;0;False;0;False;0;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SaturateNode;331;-1456,960;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.LerpOp;336;-2368,-496;Inherit;False;3;0;FLOAT3;0,0,0;False;1;FLOAT3;0,0,0;False;2;FLOAT;0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;348;-2160,-112;Inherit;False;2;2;0;COLOR;0,0,0,0;False;1;FLOAT3;0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.WorldSpaceCameraPos;349;-2064,2352;Inherit;False;0;4;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3
Node;AmplifyShaderEditor.SimpleAddOpNode;350;-1808,2608;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.WorldPosInputsNode;357;-2064,2096;Inherit;False;0;4;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;334;-1056,784;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;351;-1968,-272;Inherit;False;2;2;0;FLOAT3;0,0,0;False;1;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.SimpleSubtractOpNode;352;-1680,2096;Inherit;False;2;0;FLOAT3;0,0,0;False;1;FLOAT3;0,0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;353;-1552,2608;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT2;0.01,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;356;-1760,-128;Inherit;True;2;2;0;COLOR;0,0,0,0;False;1;FLOAT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.SaturateNode;358;-800,784;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;355;-1424,2096;Inherit;False;2;2;0;FLOAT3;0,0,0;False;1;FLOAT2;0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;337;-1424,-64;Inherit;False;2;2;0;COLOR;0,0,0,0;False;1;FLOAT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.TexCoordVertexDataNode;101;-1072,96;Inherit;False;0;4;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.CommentaryNode;10;464,-48;Inherit;False;1252;163.3674;Ge Lush was here! <3;5;15;14;13;12;11;Ge Lush was here! <3;0.4902092,0.3301886,1,1;0;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;359;-1168,2096;Inherit;False;CameraOffset;-1;True;1;0;FLOAT3;0,0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.RangedFloatNode;362;-608,-32;Inherit;False;Property;_EmissiveIntensity;Emissive Intensity;1;0;Create;True;0;0;0;False;0;False;1;10;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;99;-848,-48;Inherit;False;2;2;0;COLOR;0,0,0,0;False;1;FLOAT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.RangedFloatNode;323;-2064,1328;Inherit;False;Property;_DepthFade;Depth Fade;24;0;Create;True;0;0;0;False;3;Space(33);Header(Depth Fade);Space(13);False;0;0.2;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.DepthFade;324;-2048,1200;Inherit;False;True;True;False;2;1;FLOAT3;0,0,0;False;0;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.SaturateNode;326;-1760,1232;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;328;-1696,960;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;11;512,0;Inherit;False;Property;_Cull;Cull;29;0;Create;True;0;0;0;True;3;Space(33);Header(AR);Space(13);False;2;2;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;12;768,0;Inherit;False;Property;_Src;Src;30;0;Create;True;0;0;0;True;0;False;5;5;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;13;1024,0;Inherit;False;Property;_Dst;Dst;31;0;Create;True;0;0;0;True;0;False;10;10;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;14;1280,0;Inherit;False;Property;_ZWrite;ZWrite;32;0;Create;True;0;0;0;True;0;False;0;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;15;1536,0;Inherit;False;Property;_ZTest;ZTest;33;0;Create;True;0;0;0;True;0;False;2;2;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;312;-3632,1920;Inherit;False;Property;_CookieCutterErosion;Cookie Cutter Erosion;27;0;Create;True;0;0;0;False;0;False;0;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;313;-3632,2048;Inherit;False;Property;_CookieCutterErosionSoftness;Cookie Cutter Erosion Softness;28;0;Create;True;0;0;0;False;0;False;0.01;0.01;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SamplerNode;316;-3632,1664;Inherit;True;Property;_CookieCutter;Cookie Cutter;26;0;Create;True;0;0;0;False;3;Space(33);Header(Cookie Cutter);Space(13);False;-1;69106e0177378514bbc0797d4de122a3;69106e0177378514bbc0797d4de122a3;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.SimpleAddOpNode;317;-3248,1920;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SmoothstepOpNode;320;-3248,1664;Inherit;False;3;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.SaturateNode;321;-2992,1664;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;325;-2736,1664;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;124;-256,384;Inherit;False;359;CameraOffset;1;0;OBJECT;;False;1;FLOAT3;0
Node;AmplifyShaderEditor.SaturateNode;327;-2336,1056;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;347;-336,-160;Inherit;False;2;2;0;COLOR;0,0,0,0;False;1;FLOAT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.StandardSurfaceOutputNode;382;0,0;Float;False;True;-1;5;ASEMaterialInspector;0;0;Unlit;Vefects/SH_Vefects_VFX_BIRP_LVL_Up_Test;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;Back;0;True;_ZWrite;0;True;_ZTest;False;0;False;;0;False;;False;0;Custom;0.5;True;True;0;True;Transparent;;Transparent;All;12;all;True;True;True;True;0;False;;False;0;False;;255;False;;255;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;False;2;15;10;25;False;0.5;True;2;5;True;_Src;10;True;_Dst;0;0;False;;0;False;;0;False;;0;False;;0;False;0;0,0,0,0;VertexOffset;True;False;Cylindrical;False;True;Relative;0;;0;-1;-1;-1;0;False;0;0;True;_Cull;-1;0;False;;0;0;0;False;0.1;False;;0;False;;False;16;0;FLOAT3;0,0,0;False;1;FLOAT3;0,0,0;False;2;FLOAT3;0,0,0;False;3;FLOAT;0;False;4;FLOAT;0;False;6;FLOAT3;0,0,0;False;7;FLOAT3;0,0,0;False;8;FLOAT;0;False;9;FLOAT;0;False;10;FLOAT;0;False;13;FLOAT3;0,0,0;False;11;FLOAT3;0,0,0;False;12;FLOAT3;0,0,0;False;16;FLOAT4;0,0,0,0;False;14;FLOAT4;0,0,0,0;False;15;FLOAT3;0,0,0;False;0
WireConnection;254;0;252;0
WireConnection;254;1;251;0
WireConnection;256;0;254;0
WireConnection;373;0;372;3
WireConnection;258;0;255;0
WireConnection;258;1;257;0
WireConnection;261;0;258;0
WireConnection;261;2;260;0
WireConnection;261;1;259;0
WireConnection;380;0;378;0
WireConnection;379;0;261;0
WireConnection;379;1;380;0
WireConnection;263;1;379;0
WireConnection;264;0;263;2
WireConnection;264;1;262;0
WireConnection;266;0;264;0
WireConnection;270;0;266;0
WireConnection;270;1;267;0
WireConnection;274;0;268;0
WireConnection;274;1;269;0
WireConnection;277;0;270;0
WireConnection;281;0;274;0
WireConnection;281;2;276;0
WireConnection;281;1;273;0
WireConnection;283;0;281;0
WireConnection;283;1;279;0
WireConnection;376;0;375;0
WireConnection;374;0;283;0
WireConnection;374;1;376;0
WireConnection;287;0;284;0
WireConnection;287;1;286;0
WireConnection;288;0;285;0
WireConnection;288;1;275;0
WireConnection;290;1;374;0
WireConnection;292;0;290;2
WireConnection;292;1;289;0
WireConnection;291;0;287;0
WireConnection;291;1;288;0
WireConnection;295;0;292;0
WireConnection;296;1;291;0
WireConnection;297;0;296;2
WireConnection;297;1;293;0
WireConnection;298;0;295;0
WireConnection;298;1;294;0
WireConnection;299;0;298;0
WireConnection;301;0;297;0
WireConnection;360;0;346;0
WireConnection;360;1;368;0
WireConnection;302;0;299;0
WireConnection;305;0;301;0
WireConnection;305;1;300;0
WireConnection;338;0;360;0
WireConnection;338;2;367;0
WireConnection;338;1;369;0
WireConnection;306;0;305;0
WireConnection;307;0;304;0
WireConnection;307;1;303;3
WireConnection;370;1;338;0
WireConnection;310;0;306;0
WireConnection;310;1;308;0
WireConnection;310;2;309;0
WireConnection;311;0;306;0
WireConnection;311;1;307;0
WireConnection;335;0;365;0
WireConnection;335;1;366;0
WireConnection;335;2;370;2
WireConnection;314;0;310;0
WireConnection;315;0;311;0
WireConnection;339;0;335;0
WireConnection;319;0;315;0
WireConnection;319;1;314;0
WireConnection;344;0;296;0
WireConnection;322;0;319;0
WireConnection;342;0;344;0
WireConnection;341;0;345;0
WireConnection;331;0;322;0
WireConnection;336;0;343;0
WireConnection;336;1;342;0
WireConnection;336;2;371;0
WireConnection;348;0;330;0
WireConnection;348;1;341;0
WireConnection;350;0;340;0
WireConnection;350;1;361;0
WireConnection;334;0;330;4
WireConnection;334;1;331;0
WireConnection;351;0;336;0
WireConnection;351;1;348;0
WireConnection;352;0;357;0
WireConnection;352;1;349;0
WireConnection;353;0;350;0
WireConnection;356;0;351;0
WireConnection;356;1;331;0
WireConnection;358;0;334;0
WireConnection;355;0;352;0
WireConnection;355;1;353;0
WireConnection;337;0;356;0
WireConnection;337;1;358;0
WireConnection;359;0;355;0
WireConnection;99;0;337;0
WireConnection;99;1;101;4
WireConnection;324;0;323;0
WireConnection;326;0;324;0
WireConnection;328;0;322;0
WireConnection;328;1;326;0
WireConnection;317;0;312;0
WireConnection;317;1;313;0
WireConnection;320;0;316;2
WireConnection;320;1;312;0
WireConnection;320;2;317;0
WireConnection;321;0;320;0
WireConnection;325;0;322;0
WireConnection;325;1;321;0
WireConnection;327;0;325;0
WireConnection;347;0;99;0
WireConnection;347;1;362;0
WireConnection;382;2;347;0
WireConnection;382;9;358;0
WireConnection;382;11;124;0
ASEEND*/
//CHKSM=78CD8A1FAF0D7606CFB8359B9A6162AF19660BAD