// Made with Amplify Shader Editor v1.9.7.1
// Available at the Unity Asset Store - http://u3d.as/y3X 
Shader "Vefects/SH_Vefects_VFX_BIRP_LVL_Up_Custom_Move"
{
	Properties
	{
		_EmissiveIntensity("Emissive Intensity", Float) = 1
		_GlobalSpeed("Global Speed", Float) = 1
		[Space(33)][Header(Color Gradient)][Space(13)]_ColorGradientMask("Color Gradient Mask", 2D) = "white" {}
		_ColorGradientScale("Color Gradient Scale", Vector) = (1,1,0,0)
		_ColorGradientSpeed("Color Gradient Speed", Vector) = (0,0,0,0)
		_Color01("Color 01", Color) = (1,1,1,0)
		_Color02("Color 02", Color) = (1,1,1,0)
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
		[Space(33)][Header(Cookie Cutter)][Space(13)]_CookieCutter("Cookie Cutter", 2D) = "white" {}
		_CookieCutterErosion("Cookie Cutter Erosion", Float) = 0
		_CookieCutterErosionSoftness("Cookie Cutter Erosion Softness", Float) = 0.01
		[Space(33)][Header(AR)][Space(13)]_Cull("Cull", Float) = 2
		_Src("Src", Float) = 5
		_Dst("Dst", Float) = 10
		_ZWrite("ZWrite", Float) = 0
		_ZTest("ZTest", Float) = 2
		[HideInInspector] _texcoord( "", 2D ) = "white" {}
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
			float4 uv_texcoord;
			float4 vertexColor : COLOR;
		};

		uniform float _Cull;
		uniform float _Src;
		uniform float _Dst;
		uniform float _ZWrite;
		uniform float _ZTest;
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
		uniform float4 _Color02;
		uniform float4 _Color01;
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
		uniform float _CookieCutterErosion;
		uniform float _CookieCutterErosionSoftness;
		uniform sampler2D _CookieCutter;
		uniform float4 _CookieCutter_ST;
		uniform float _EmissiveIntensity;

		inline half4 LightingUnlit( SurfaceOutput s, half3 lightDir, half atten )
		{
			return half4 ( 0, 0, 0, s.Alpha );
		}

		void surf( Input i , inout SurfaceOutput o )
		{
			float3 temp_cast_0 = (1.0).xxx;
			float windSpeed131 = ( _GlobalSpeed * _Time.y );
			float2 panner136 = ( windSpeed131 * _DistortionSpeed + ( i.uv_texcoord.xy * _DistortionScale ));
			float Distortion149 = ( saturate( ( tex2D( _DistortionTexture, panner136 ).g * 0.1 ) ) * _DistortionAmount );
			float2 appendResult157 = (float2(_MaskOffset.x , ( _MaskOffset.x + i.uv_texcoord.w )));
			float2 uvs_TexCoord164 = i.uv_texcoord;
			uvs_TexCoord164.xy = i.uv_texcoord.xy * _MaskScale + appendResult157;
			float4 tex2DNode170 = tex2D( _MaskTexture, ( ( Distortion149 * _DistortionMaskIntensity ) + uvs_TexCoord164.xy ) );
			float3 lerpResult200 = lerp( temp_cast_0 , (tex2DNode170).rgb , _UseColor);
			float2 panner202 = ( windSpeed131 * _ColorGradientSpeed + ( i.uv_texcoord.xy * _ColorGradientScale ));
			float4 lerpResult198 = lerp( _Color02 , _Color01 , tex2D( _ColorGradientMask, panner202 ).g);
			float4 Color203 = lerpResult198;
			float temp_output_180_0 = saturate( ( saturate( pow( tex2DNode170.g , _MaskPower ) ) * _MaskMultiply ) );
			float2 panner155 = ( windSpeed131 * _ErosionSpeed + ( i.uv_texcoord.xy * _ErosionScale ));
			float noises175 = saturate( ( saturate( pow( tex2D( _ErosionTexture, ( panner155 + Distortion149 ) ).g , _ErosionPower ) ) * _ErosionMultiply ) );
			float lerpResult181 = lerp( temp_output_180_0 , noises175 , _ErosionIntensity);
			float2 uv_CookieCutter = i.uv_texcoord * _CookieCutter_ST.xy + _CookieCutter_ST.zw;
			float smoothstepResult244 = smoothstep( _CookieCutterErosion , ( _CookieCutterErosion + _CookieCutterErosionSoftness ) , tex2D( _CookieCutter, uv_CookieCutter ).g);
			float temp_output_190_0 = saturate( ( saturate( ( saturate( ( temp_output_180_0 - ( _ErosionSub + i.uv_texcoord.z ) ) ) * saturate( lerpResult181 ) ) ) * saturate( smoothstepResult244 ) ) );
			float temp_output_235_0 = saturate( temp_output_190_0 );
			float temp_output_230_0 = saturate( ( i.vertexColor.a * temp_output_235_0 ) );
			o.Emission = ( ( ( ( float4( lerpResult200 , 0.0 ) * ( i.vertexColor * float4( (Color203).rgb , 0.0 ) ) ) * temp_output_235_0 ) * temp_output_230_0 ) * _EmissiveIntensity ).rgb;
			o.Alpha = temp_output_230_0;
		}

		ENDCG
		CGPROGRAM
		#pragma surface surf Unlit keepalpha fullforwardshadows 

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
				float3 worldPos : TEXCOORD2;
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
				float3 worldPos = mul( unity_ObjectToWorld, v.vertex ).xyz;
				half3 worldNormal = UnityObjectToWorldNormal( v.normal );
				o.customPack1.xyzw = customInputData.uv_texcoord;
				o.customPack1.xyzw = v.texcoord;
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
				float3 worldPos = IN.worldPos;
				half3 worldViewDir = normalize( UnityWorldSpaceViewDir( worldPos ) );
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
Node;AmplifyShaderEditor.CommentaryNode;125;-8330.934,-2832.427;Inherit;False;786;417;Register Wind Speed;4;131;129;127;126;;0,0,0,1;0;0
Node;AmplifyShaderEditor.SimpleTimeNode;127;-8280.934,-2526.427;Inherit;False;1;0;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;126;-8280.934,-2782.427;Inherit;False;Property;_GlobalSpeed;Global Speed;2;0;Create;True;0;0;0;False;0;False;1;0.2;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;128;-7247.318,-2888.604;Inherit;False;2502.5;663.612;Heat Haze;13;149;144;140;139;138;137;136;135;134;133;132;130;254;;0,0,0,1;0;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;129;-8024.933,-2782.427;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.TextureCoordinatesNode;130;-7049.242,-2734.493;Inherit;False;0;-1;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.RegisterLocalVarNode;131;-7768.932,-2782.427;Inherit;False;windSpeed;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.Vector2Node;132;-7056,-2608;Inherit;False;Property;_DistortionScale;Distortion Scale;22;0;Create;True;0;0;0;False;0;False;1,1;1,0.5;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;133;-6793.243,-2734.493;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.GetLocalVarNode;134;-6392.366,-2464.858;Inherit;False;131;windSpeed;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.Vector2Node;135;-6623.241,-2631.664;Inherit;False;Property;_DistortionSpeed;Distortion Speed;23;0;Create;True;0;0;0;False;0;False;0,0;0.4,-0.75;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.PannerNode;136;-6153.243,-2734.493;Inherit;False;3;0;FLOAT2;0,0;False;2;FLOAT2;0,0;False;1;FLOAT;1;False;1;FLOAT2;0
Node;AmplifyShaderEditor.RangedFloatNode;137;-5720.898,-2537.275;Inherit;False;Constant;_Float0;Float 0;8;0;Create;True;0;0;0;False;0;False;0.1;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SamplerNode;138;-5897.243,-2734.493;Inherit;True;Property;_DistortionTexture;Distortion Texture;21;0;Create;True;0;0;0;False;3;Space(33);Header(Distortion);Space(13);False;-1;None;None;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;139;-5513.244,-2734.493;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0.1;False;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;141;-9679.112,-1126.562;Inherit;False;2924.332;568.0625;EROSION;16;175;172;169;167;165;163;161;159;155;152;150;148;147;143;142;253;;0,0,0,1;0;0
Node;AmplifyShaderEditor.SaturateNode;254;-5376,-2736;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;140;-5200,-2576;Inherit;False;Property;_DistortionAmount;Distortion Amount;24;0;Create;True;0;0;0;False;0;False;0;2;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.TextureCoordinatesNode;142;-9594.237,-1003.291;Inherit;False;0;-1;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.Vector2Node;143;-9594.237,-875.2904;Inherit;False;Property;_ErosionScale;Erosion Scale;10;0;Create;True;0;0;0;False;0;False;1,1;1,1;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;144;-5200,-2736;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;145;-6316.24,226.7102;Inherit;False;2391;470;Flame Mask;13;180;179;174;173;171;170;168;166;164;157;156;154;252;;0,0,0,1;0;0
Node;AmplifyShaderEditor.TexCoordVertexDataNode;146;-6348.663,711.8536;Inherit;False;0;4;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.GetLocalVarNode;147;-8954.237,-747.2901;Inherit;False;131;windSpeed;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;150;-9338.237,-1003.291;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.Vector2Node;151;-6339.241,503.7103;Inherit;False;Property;_MaskOffset;Mask Offset;18;0;Create;True;0;0;0;False;0;False;0,0;0,0;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.Vector2Node;148;-9210.237,-875.2904;Inherit;False;Property;_ErosionSpeed;Erosion Speed;11;0;Create;True;0;0;0;False;0;False;0,0;0,-0.5;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.RegisterLocalVarNode;149;-5001.244,-2734.493;Inherit;False;Distortion;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;153;-6266.476,-592.9344;Inherit;False;980;550;Distortion Mask;3;162;160;158;;0,0,0,1;0;0
Node;AmplifyShaderEditor.GetLocalVarNode;152;-8698.237,-747.2901;Inherit;False;149;Distortion;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode;154;-6109.661,668.8537;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.PannerNode;155;-8954.237,-1003.291;Inherit;False;3;0;FLOAT2;0,0;False;2;FLOAT2;0,0;False;1;FLOAT;1;False;1;FLOAT2;0
Node;AmplifyShaderEditor.DynamicAppendNode;157;-5998.661,535.8536;Inherit;False;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleAddOpNode;159;-8698.237,-1003.291;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.GetLocalVarNode;160;-6216.476,-286.9343;Inherit;False;149;Distortion;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.Vector2Node;156;-6266.24,292.7103;Inherit;False;Property;_MaskScale;Mask Scale;17;0;Create;True;0;0;0;False;0;False;1,1;1,2;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.RangedFloatNode;158;-6216.476,-158.9345;Inherit;False;Property;_DistortionMaskIntensity;Distortion Mask Intensity;25;0;Create;True;0;0;0;False;0;False;1;-0.3;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;162;-5704.477,-286.9343;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.TextureCoordinatesNode;164;-5895.239,296.7102;Inherit;False;0;-1;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0.28,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.RangedFloatNode;161;-8051.092,-864.8345;Inherit;False;Property;_ErosionPower;Erosion Power;12;0;Create;True;0;0;0;False;0;False;1;1;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SamplerNode;163;-8448,-1008;Inherit;True;Property;_ErosionTexture;Erosion Texture;9;0;Create;True;0;0;0;False;3;Space(33);Header(Erosion);Space(13);False;-1;None;None;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.SimpleAddOpNode;166;-5370.24,276.7102;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.PowerNode;167;-7802.239,-1003.291;Inherit;False;False;2;0;FLOAT;0;False;1;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;168;-4873.24,490.7103;Inherit;False;Property;_MaskPower;Mask Power;19;0;Create;True;0;0;0;False;0;False;1;1.4;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;165;-7795.093,-864.8345;Inherit;False;Property;_ErosionMultiply;Erosion Multiply;13;0;Create;True;0;0;0;False;0;False;1;1;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SaturateNode;253;-7648,-992;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SamplerNode;170;-5230.779,245.5663;Inherit;True;Property;_MaskTexture;Mask Texture;16;0;Create;True;0;0;0;False;3;Space(33);Header(Mask);Space(13);False;-1;None;None;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.PowerNode;171;-4784,288;Inherit;False;False;2;0;FLOAT;0;False;1;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;169;-7488,-976;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SaturateNode;172;-7337.238,-996.2908;Inherit;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;173;-4400,464;Inherit;False;Property;_MaskMultiply;Mask Multiply;20;0;Create;True;0;0;0;False;0;False;1;1;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SaturateNode;252;-4592,288;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;195;-4638.147,-2865.497;Inherit;False;1881.727;968.1263;COLOR;11;234;233;216;212;206;205;204;203;202;199;198;;0,0,0,1;0;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;175;-7043.238,-1008.291;Inherit;False;noises;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.TexCoordVertexDataNode;179;-3932.65,407.5772;Inherit;False;0;4;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.RangedFloatNode;176;-3585.94,225.7981;Inherit;False;Property;_ErosionSub;Erosion Sub;14;0;Create;True;0;0;0;False;0;False;0;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;174;-4384,288;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.TextureCoordinatesNode;216;-4588.147,-2292.771;Inherit;False;0;-1;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.Vector2Node;212;-4592,-2160;Inherit;False;Property;_ColorGradientScale;Color Gradient Scale;4;0;Create;True;0;0;0;False;0;False;1,1;1,1;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.SaturateNode;180;-4090.238,276.7102;Inherit;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode;182;-3381.748,229.6539;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;177;-3584,768;Inherit;False;175;noises;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;178;-3584,896;Inherit;False;Property;_ErosionIntensity;Erosion Intensity;15;0;Create;True;0;0;0;False;0;False;0;1;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;233;-4332.148,-2292.771;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.Vector2Node;234;-4256,-2176;Inherit;False;Property;_ColorGradientSpeed;Color Gradient Speed;5;0;Create;True;0;0;0;False;0;False;0,0;0,0;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.GetLocalVarNode;206;-4176,-1984;Inherit;False;131;windSpeed;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.LerpOp;181;-3201.008,772.5611;Inherit;True;3;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleSubtractOpNode;185;-3198.9,106.5646;Inherit;True;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;246;-3456,2048;Inherit;False;Property;_CookieCutterErosion;Cookie Cutter Erosion;29;0;Create;True;0;0;0;False;0;False;0;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;247;-3456,2176;Inherit;False;Property;_CookieCutterErosionSoftness;Cookie Cutter Erosion Softness;30;0;Create;True;0;0;0;False;0;False;0.01;0.01;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.PannerNode;202;-3942.146,-2291.771;Inherit;False;3;0;FLOAT2;0,0;False;2;FLOAT2;0,0;False;1;FLOAT;1;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SaturateNode;236;-2853.885,683.8945;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SaturateNode;237;-2945.743,154.4674;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SamplerNode;240;-3456,1792;Inherit;True;Property;_CookieCutter;Cookie Cutter;28;0;Create;True;0;0;0;False;3;Space(33);Header(Cookie Cutter);Space(13);False;-1;69106e0177378514bbc0797d4de122a3;69106e0177378514bbc0797d4de122a3;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.SimpleAddOpNode;245;-3072,2048;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.ColorNode;205;-3712,-2816;Inherit;False;Property;_Color02;Color 02;7;0;Create;True;0;0;0;False;0;False;1,1,1,0;1,1,1,0;True;True;0;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.ColorNode;204;-3712,-2560;Inherit;False;Property;_Color01;Color 01;6;0;Create;True;0;0;0;False;0;False;1,1,1,0;1,1,1,0;True;True;0;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.SamplerNode;199;-3705.566,-2324.211;Inherit;True;Property;_ColorGradientMask;Color Gradient Mask;3;0;Create;True;0;0;0;False;3;Space(33);Header(Color Gradient);Space(13);False;-1;None;None;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;187;-2761.839,282.8848;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SmoothstepOpNode;244;-3072,1792;Inherit;False;3;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.LerpOp;198;-3314.659,-2815.497;Inherit;True;3;0;COLOR;0,0,0,0;False;1;COLOR;0,0,0,0;False;2;FLOAT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.SaturateNode;248;-2816,1792;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SaturateNode;250;-2463.523,475.5773;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;203;-3011.494,-2819.945;Inherit;False;Color;-1;True;1;0;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.CommentaryNode;184;-1936.238,882.7104;Inherit;False;827.241;685.6218;Depth Fade;6;235;192;190;188;186;239;;0,0,0,1;0;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;249;-2560,1792;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.WireNode;214;-4883.438,-87.33125;Inherit;False;1;0;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.GetLocalVarNode;215;-2331.604,265.2348;Inherit;False;203;Color;1;0;OBJECT;;False;1;COLOR;0
Node;AmplifyShaderEditor.SaturateNode;190;-1840,928;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.VertexColorNode;193;-2229.498,17.9103;Inherit;False;0;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.ComponentMaskNode;210;-2145.941,270.8464;Inherit;False;True;True;True;False;1;0;COLOR;0,0,0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.ComponentMaskNode;211;-2625.549,-171.4623;Inherit;False;True;True;True;False;1;0;COLOR;0,0,0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.RangedFloatNode;213;-2387.138,-374.4852;Inherit;False;Constant;_Float1;Float 1;28;0;Create;True;0;0;0;False;0;False;1;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;208;-2634.344,-296.0781;Inherit;False;Property;_UseColor;Use Color;8;0;Create;True;0;0;0;False;0;False;0;0;0;1;0;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;194;-940.2388,866.7104;Inherit;False;471;185;Particle System Opacity;2;230;196;;0,0,0,1;0;0
Node;AmplifyShaderEditor.SaturateNode;235;-1280,1088;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.LerpOp;200;-2205.305,-366.9126;Inherit;False;3;0;FLOAT3;0,0,0;False;1;FLOAT3;0,0,0;False;2;FLOAT;0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;218;-1995.759,15.02068;Inherit;False;2;2;0;COLOR;0,0,0,0;False;1;FLOAT3;0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;196;-890.2388,916.7104;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;222;-1793.31,-142.5359;Inherit;False;2;2;0;FLOAT3;0,0,0;False;1;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;228;-1595.435,13.01128;Inherit;True;2;2;0;COLOR;0,0,0,0;False;1;FLOAT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.SaturateNode;230;-634.2388,916.7104;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;10;464,-48;Inherit;False;1252;163.3674;Ge Lush was here! <3;5;15;14;13;12;11;Ge Lush was here! <3;0.4902092,0.3301886,1,1;0;0
Node;AmplifyShaderEditor.CommentaryNode;197;-2240.039,1769.798;Inherit;False;1170;806;Camera Offset;9;232;229;227;224;223;221;220;209;207;;0,0,0,1;0;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;201;-1250.909,75.70442;Inherit;False;2;2;0;COLOR;0,0,0,0;False;1;FLOAT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.RangedFloatNode;231;-1080.985,237.5188;Inherit;False;Property;_EmissiveIntensity;Emissive Intensity;1;0;Create;True;0;0;0;False;0;False;1;10;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;186;-1888,1456;Inherit;False;Property;_DepthFade;Depth Fade;26;0;Create;True;0;0;0;False;3;Space(33);Header(Depth Fade);Space(13);False;0;0.2;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.DepthFade;188;-1886.238,1332.709;Inherit;False;True;True;False;2;1;FLOAT3;0,0,0;False;0;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.SaturateNode;239;-1589.862,1371.881;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;192;-1522.975,1098.601;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;11;512,0;Inherit;False;Property;_Cull;Cull;31;0;Create;True;0;0;0;True;3;Space(33);Header(AR);Space(13);False;2;2;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;12;768,0;Inherit;False;Property;_Src;Src;32;0;Create;True;0;0;0;True;0;False;5;5;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;13;1024,0;Inherit;False;Property;_Dst;Dst;33;0;Create;True;0;0;0;True;0;False;10;10;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;14;1280,0;Inherit;False;Property;_ZWrite;ZWrite;34;0;Create;True;0;0;0;True;0;False;0;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;15;1536,0;Inherit;False;Property;_ZTest;ZTest;35;0;Create;True;0;0;0;True;0;False;2;2;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.TextureCoordinatesNode;207;-2190.04,2331.801;Inherit;False;3;-1;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;217;-848.985,133.5188;Inherit;False;2;2;0;COLOR;0,0,0,0;False;1;FLOAT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.WorldSpaceCameraPos;220;-2190.04,2075.8;Inherit;False;0;4;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3
Node;AmplifyShaderEditor.SimpleAddOpNode;221;-1934.041,2329.069;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleSubtractOpNode;223;-1806.041,1819.798;Inherit;False;2;0;FLOAT3;0,0,0;False;1;FLOAT3;0,0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;224;-1678.04,2331.801;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT2;0.01,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;227;-1550.041,1819.798;Inherit;False;2;2;0;FLOAT3;0,0,0;False;1;FLOAT2;0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.WorldPosInputsNode;229;-2190.04,1819.798;Inherit;False;0;4;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3
Node;AmplifyShaderEditor.RegisterLocalVarNode;232;-1294.041,1819.798;Inherit;False;CameraOffset;-1;True;1;0;FLOAT3;0,0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.RangedFloatNode;209;-2190.04,2459.802;Inherit;False;Property;_CameraOffset;Camera Offset;27;0;Create;True;0;0;0;False;0;False;0;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.StandardSurfaceOutputNode;256;0,0;Float;False;True;-1;5;ASEMaterialInspector;0;0;Unlit;Vefects/SH_Vefects_VFX_BIRP_LVL_Up_Custom_Move;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;Back;0;True;_ZWrite;7;True;_ZTest;False;0;False;;0;False;;False;0;Custom;0.5;True;True;0;True;Transparent;;Transparent;All;12;all;True;True;True;True;0;False;;False;0;False;;255;False;;255;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;False;2;15;10;25;False;0.5;True;1;5;True;_Src;10;True;_Dst;0;0;False;;0;False;;0;False;;0;False;;0;False;0;0,0,0,0;VertexOffset;True;False;Cylindrical;False;True;Relative;0;;0;-1;-1;-1;0;False;0;0;True;_Cull;-1;0;False;;0;0;0;False;0.1;False;;0;False;;False;16;0;FLOAT3;0,0,0;False;1;FLOAT3;0,0,0;False;2;FLOAT3;0,0,0;False;3;FLOAT;0;False;4;FLOAT;0;False;6;FLOAT3;0,0,0;False;7;FLOAT3;0,0,0;False;8;FLOAT;0;False;9;FLOAT;0;False;10;FLOAT;0;False;13;FLOAT3;0,0,0;False;11;FLOAT3;0,0,0;False;12;FLOAT3;0,0,0;False;16;FLOAT4;0,0,0,0;False;14;FLOAT4;0,0,0,0;False;15;FLOAT3;0,0,0;False;0
WireConnection;129;0;126;0
WireConnection;129;1;127;0
WireConnection;131;0;129;0
WireConnection;133;0;130;0
WireConnection;133;1;132;0
WireConnection;136;0;133;0
WireConnection;136;2;135;0
WireConnection;136;1;134;0
WireConnection;138;1;136;0
WireConnection;139;0;138;2
WireConnection;139;1;137;0
WireConnection;254;0;139;0
WireConnection;144;0;254;0
WireConnection;144;1;140;0
WireConnection;150;0;142;0
WireConnection;150;1;143;0
WireConnection;149;0;144;0
WireConnection;154;0;151;1
WireConnection;154;1;146;4
WireConnection;155;0;150;0
WireConnection;155;2;148;0
WireConnection;155;1;147;0
WireConnection;157;0;151;1
WireConnection;157;1;154;0
WireConnection;159;0;155;0
WireConnection;159;1;152;0
WireConnection;162;0;160;0
WireConnection;162;1;158;0
WireConnection;164;0;156;0
WireConnection;164;1;157;0
WireConnection;163;1;159;0
WireConnection;166;0;162;0
WireConnection;166;1;164;0
WireConnection;167;0;163;2
WireConnection;167;1;161;0
WireConnection;253;0;167;0
WireConnection;170;1;166;0
WireConnection;171;0;170;2
WireConnection;171;1;168;0
WireConnection;169;0;253;0
WireConnection;169;1;165;0
WireConnection;172;0;169;0
WireConnection;252;0;171;0
WireConnection;175;0;172;0
WireConnection;174;0;252;0
WireConnection;174;1;173;0
WireConnection;180;0;174;0
WireConnection;182;0;176;0
WireConnection;182;1;179;3
WireConnection;233;0;216;0
WireConnection;233;1;212;0
WireConnection;181;0;180;0
WireConnection;181;1;177;0
WireConnection;181;2;178;0
WireConnection;185;0;180;0
WireConnection;185;1;182;0
WireConnection;202;0;233;0
WireConnection;202;2;234;0
WireConnection;202;1;206;0
WireConnection;236;0;181;0
WireConnection;237;0;185;0
WireConnection;245;0;246;0
WireConnection;245;1;247;0
WireConnection;199;1;202;0
WireConnection;187;0;237;0
WireConnection;187;1;236;0
WireConnection;244;0;240;2
WireConnection;244;1;246;0
WireConnection;244;2;245;0
WireConnection;198;0;205;0
WireConnection;198;1;204;0
WireConnection;198;2;199;2
WireConnection;248;0;244;0
WireConnection;250;0;187;0
WireConnection;203;0;198;0
WireConnection;249;0;250;0
WireConnection;249;1;248;0
WireConnection;214;0;170;0
WireConnection;190;0;249;0
WireConnection;210;0;215;0
WireConnection;211;0;214;0
WireConnection;235;0;190;0
WireConnection;200;0;213;0
WireConnection;200;1;211;0
WireConnection;200;2;208;0
WireConnection;218;0;193;0
WireConnection;218;1;210;0
WireConnection;196;0;193;4
WireConnection;196;1;235;0
WireConnection;222;0;200;0
WireConnection;222;1;218;0
WireConnection;228;0;222;0
WireConnection;228;1;235;0
WireConnection;230;0;196;0
WireConnection;201;0;228;0
WireConnection;201;1;230;0
WireConnection;188;0;186;0
WireConnection;239;0;188;0
WireConnection;192;0;190;0
WireConnection;192;1;239;0
WireConnection;217;0;201;0
WireConnection;217;1;231;0
WireConnection;221;0;207;0
WireConnection;221;1;209;0
WireConnection;223;0;229;0
WireConnection;223;1;220;0
WireConnection;224;0;221;0
WireConnection;227;0;223;0
WireConnection;227;1;224;0
WireConnection;232;0;227;0
WireConnection;256;2;217;0
WireConnection;256;9;230;0
ASEEND*/
//CHKSM=74C7C001E34EAB4C7859189328F9D93FBAE37EBD