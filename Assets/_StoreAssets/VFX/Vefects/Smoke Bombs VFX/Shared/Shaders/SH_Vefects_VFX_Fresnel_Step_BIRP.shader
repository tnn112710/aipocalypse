// Made with Amplify Shader Editor v1.9.9.12
// Available at the Unity Asset Store - http://u3d.as/y3X 
Shader "Vefects/SH_Vefects_VFX_Fresnel_Step_BIRP"
{
	Properties
	{
		_Noise_01_Texture( "Noise_01_Texture", 2D ) = "white" {}
		_Noise_02_Texture( "Noise_02_Texture", 2D ) = "white" {}
		_NoiseDistortion_Texture( "NoiseDistortion_Texture", 2D ) = "white" {}
		_Noise_01_Scale( "Noise_01_Scale", Vector ) = ( 0.8, 0.8, 0, 0 )
		_Noise_02_Scale( "Noise_02_Scale", Vector ) = ( 1, 1, 0, 0 )
		_NoiseDistortion_Scale( "NoiseDistortion_Scale", Vector ) = ( 1, 1, 0, 0 )
		_Noise_01_Speed( "Noise_01_Speed", Vector ) = ( 0.5, 0.5, 0, 0 )
		_Noise_02_Speed( "Noise_02_Speed", Vector ) = ( -0.2, 0.4, 0, 0 )
		_NoiseDistortion_Speed( "NoiseDistortion_Speed", Vector ) = ( 0.2, 0.25, 0, 0 )
		_NoiseDistortion_Intensity( "NoiseDistortion_Intensity", Float ) = 1
		_Opacity_Power( "Opacity_Power", Float ) = 1
		_Fresnel_Scale( "Fresnel_Scale", Float ) = 1
		_Fresnel_Power( "Fresnel_Power", Float ) = 5
		_Opacity_DepthFade_Intensity( "Opacity_DepthFade_Intensity", Float ) = 1
		_DepthFade_Distance( "DepthFade_Distance", Float ) = 1
		_Global_Speed( "Global_Speed", Float ) = 1
		_Emissive_Intensity( "Emissive_Intensity", Float ) = 1
		_Opacity_Boost( "Opacity_Boost", Float ) = 5
		_Color_Step( "Color_Step", Float ) = 0.05
		_Color_StepMin( "Color_StepMin", Float ) = 0
		_Color_Min( "Color_Min", Float ) = 0
		[Space(33)][Header(AR)][Space(13)] _Cull( "Cull", Float ) = 2
		_Src( "Src", Float ) = 5
		_Dst( "Dst", Float ) = 10
		_ZWrite( "ZWrite", Float ) = 0
		_ZTest( "ZTest", Float ) = 2
		[HideInInspector] _texcoord2( "", 2D ) = "white" {}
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
		
		CGPROGRAM
		#include "UnityCG.cginc"
		#include "UnityShaderVariables.cginc"
		#pragma target 3.5
		#define ASE_VERSION 19912
		#pragma surface surf Unlit keepalpha noshadow 
		#undef TRANSFORM_TEX
		#define TRANSFORM_TEX(tex,name) float4(tex.xy * name##_ST.xy + name##_ST.zw, tex.z, tex.w)
		struct Input
		{
			float3 worldPos;
			float3 worldNormal;
			float4 uv_texcoord;
			float4 screenPos;
			float4 vertexColor : COLOR;
			float4 uv2_texcoord2;
		};

		uniform float _Cull;
		uniform float _Src;
		uniform float _Dst;
		uniform float _ZWrite;
		uniform float _ZTest;
		uniform float _Color_StepMin;
		uniform float _Color_Step;
		uniform float _Fresnel_Scale;
		uniform float _Fresnel_Power;
		UNITY_DECLARE_DEPTH_TEXTURE( _CameraDepthTexture );
		uniform float4 _CameraDepthTexture_TexelSize;
		uniform float _DepthFade_Distance;
		uniform sampler2D _Noise_01_Texture;
		uniform sampler2D _NoiseDistortion_Texture;
		uniform float _Global_Speed;
		uniform float2 _NoiseDistortion_Speed;
		uniform float2 _NoiseDistortion_Scale;
		uniform float _NoiseDistortion_Intensity;
		uniform float2 _Noise_01_Speed;
		uniform float2 _Noise_01_Scale;
		uniform sampler2D _Noise_02_Texture;
		uniform float2 _Noise_02_Speed;
		uniform float2 _Noise_02_Scale;
		uniform float _Opacity_Power;
		uniform float _Color_Min;
		uniform float _Emissive_Intensity;
		uniform float _Opacity_Boost;
		uniform float _Opacity_DepthFade_Intensity;

		inline half4 LightingUnlit( SurfaceOutput s, half3 lightDir, half atten )
		{
			return half4 ( 0, 0, 0, s.Alpha );
		}

		void surf( Input i , inout SurfaceOutput o )
		{
			float3 ase_positionWS = i.worldPos;
			float3 ase_viewVectorWS = ( ( unity_OrthoParams.w == 0 ) ? _WorldSpaceCameraPos - ase_positionWS : UNITY_MATRIX_V[ 2 ].xyz );
			float3 ase_viewDirWS = normalize( ase_viewVectorWS );
			float3 ase_normalWS = i.worldNormal;
			float fresnelNdotV54 = dot( ase_normalWS, ase_viewDirWS );
			float fresnelNode54 = ( i.uv_texcoord.z + _Fresnel_Scale * pow( 1.0 - fresnelNdotV54, _Fresnel_Power ) );
			float4 ase_positionSS = float4( i.screenPos.xyz , i.screenPos.w + 1e-7 );
			float4 ase_positionSSNorm = ase_positionSS / ase_positionSS.w;
			ase_positionSSNorm.z = ( UNITY_NEAR_CLIP_VALUE >= 0 ) ? ase_positionSSNorm.z : ase_positionSSNorm.z * 0.5 + 0.5;
			float screenDepth47 = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE( _CameraDepthTexture, ase_positionSSNorm.xy ));
			float distanceDepth47 = saturate( ( screenDepth47 - LinearEyeDepth( ase_positionSSNorm.z ) ) / ( _DepthFade_Distance ) );
			float global_speed21 = ( _Global_Speed * _Time.y );
			float2 uvs_TexCoord24 = i.uv_texcoord;
			uvs_TexCoord24.xy = i.uv_texcoord.xy * _NoiseDistortion_Scale;
			float2 panner25 = ( global_speed21 * _NoiseDistortion_Speed + uvs_TexCoord24.xy);
			float Distortion37 = ( ( tex2D( _NoiseDistortion_Texture, panner25 ).r * 0.1 ) * _NoiseDistortion_Intensity );
			float2 uvs_TexCoord34 = i.uv_texcoord;
			uvs_TexCoord34.xy = i.uv_texcoord.xy * _Noise_01_Scale;
			float2 panner41 = ( global_speed21 * _Noise_01_Speed + uvs_TexCoord34.xy);
			float2 uvs_TexCoord33 = i.uv_texcoord;
			uvs_TexCoord33.xy = i.uv_texcoord.xy * _Noise_02_Scale;
			float2 panner42 = ( global_speed21 * _Noise_02_Speed + uvs_TexCoord33.xy);
			float temp_output_95_0 = saturate( ( saturate( ( fresnelNode54 + saturate( ( 1.0 - distanceDepth47 ) ) ) ) * pow( ( tex2D( _Noise_01_Texture, ( Distortion37 + panner41 ) ).r * tex2D( _Noise_02_Texture, ( Distortion37 + panner42 ) ).r ) , _Opacity_Power ) ) );
			float smoothstepResult78 = smoothstep( _Color_StepMin , ( _Color_StepMin + _Color_Step ) , temp_output_95_0);
			float clampResult76 = clamp( saturate( smoothstepResult78 ) , _Color_Min , 1.0 );
			o.Emission = ( ( clampResult76 * (i.vertexColor).rgb ) * _Emissive_Intensity );
			float smoothstepResult69 = smoothstep( i.uv2_texcoord2.x , ( i.uv2_texcoord2.x + i.uv2_texcoord2.y ) , saturate( ( temp_output_95_0 * _Opacity_Boost ) ));
			float screenDepth65 = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE( _CameraDepthTexture, ase_positionSSNorm.xy ));
			float distanceDepth65 = saturate( ( screenDepth65 - LinearEyeDepth( ase_positionSSNorm.z ) ) / ( _Opacity_DepthFade_Intensity ) );
			o.Alpha = saturate( ( i.vertexColor.a * saturate( ( saturate( smoothstepResult69 ) * distanceDepth65 ) ) ) );
		}

		ENDCG
	}
	Fallback Off
	CustomEditor "AmplifyShaderEditor.MaterialInspector"
}
/*ASEBEGIN
Version=19912
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":17,"pos":[-5184,240],"params":["Inherit","False","Property","_Global_Speed","Global_Speed","19","0","Create","True","0","0","0","False","0","False","Object","-1","","1","1.5","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleTimeNode, AmplifyShaderEditor","id":18,"pos":[-5184,304],"params":["Inherit","False","1","0","FLOAT","1","False","5","FLOAT","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.CommentaryNode, AmplifyShaderEditor","id":16,"pos":[-5728,-528],"params":["Inherit","False","2038.752","588.1584","DISTORTION","11","37","31","29","28","27","26","25","24","23","22","20","","0.4669811,0.9251378,1,1","0","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":19,"pos":[-5024,224],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":20,"pos":[-5680,-432],"params":["Inherit","False","Property","_NoiseDistortion_Scale","NoiseDistortion_Scale","9","0","Create","True","0","0","0","False","0","False","Object","-1","","1,1","2,2","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":21,"pos":[-4848,208],"params":["Inherit","False","global_speed","-1","True","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":22,"pos":[-5504,-320],"params":["Inherit","False","Property","_NoiseDistortion_Speed","NoiseDistortion_Speed","12","0","Create","True","0","0","0","False","0","False","Object","-1","","0.2,0.25","0,0","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":23,"pos":[-5456,-176],"params":["Inherit","False","21","global_speed","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":24,"pos":[-5424,-448],"params":["Inherit","False","0","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.PannerNode, AmplifyShaderEditor","id":25,"pos":[-5184,-448],"params":["Inherit","False","3","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","1","FLOAT","1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor","id":26,"pos":[-4992,-480],"params":["Inherit","True","Property","_NoiseDistortion_Texture","NoiseDistortion_Texture","4","0","Create","True","0","0","0","False","0","False","","-1","02b0d0a96eedb3d4fa5664350b35ba23","02b0d0a96eedb3d4fa5664350b35ba23","True","0","False","white","Auto","False","Object","-1","Auto","Texture2D","False","8","0","SAMPLER2D","","False","1","FLOAT2","0,0","False","2","FLOAT","0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT","1","False","6","FLOAT","0","False","7","SAMPLERSTATE","","False","6","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4","FLOAT3","5"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":27,"pos":[-4704,-320],"params":["Inherit","False","Constant","_Float0","Float 0","8","0","Create","True","0","0","0","False","0","False","Object","-1","","0.1","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":28,"pos":[-4624,-208],"params":["Inherit","False","Property","_NoiseDistortion_Intensity","NoiseDistortion_Intensity","13","0","Create","True","0","0","0","False","0","False","Object","-1","","1","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":29,"pos":[-4560,-448],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0.1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":30,"pos":[-4560,576],"params":["Inherit","False","Property","_Noise_01_Scale","Noise_01_Scale","7","0","Create","True","0","0","0","False","0","False","Object","-1","","0.8,0.8","4,6","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":31,"pos":[-4320,-448],"params":["Inherit","True","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":32,"pos":[-4624,1056],"params":["Inherit","False","Property","_Noise_02_Scale","Noise_02_Scale","8","0","Create","True","0","0","0","False","0","False","Object","-1","","1,1","2,4","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":33,"pos":[-4416,1040],"params":["Inherit","False","0","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":34,"pos":[-4352,560],"params":["Inherit","False","0","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":35,"pos":[-4352,864],"params":["Inherit","False","21","global_speed","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":36,"pos":[-4384,1168],"params":["Inherit","False","Property","_Noise_02_Speed","Noise_02_Speed","11","0","Create","True","0","0","0","False","0","False","Object","-1","","-0.2,0.4","-0.5,0","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":37,"pos":[-3920,-448],"params":["Inherit","False","Distortion","-1","True","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":38,"pos":[-4368,1312],"params":["Inherit","False","21","global_speed","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":39,"pos":[-4368,704],"params":["Inherit","False","Property","_Noise_01_Speed","Noise_01_Speed","10","0","Create","True","0","0","0","False","0","False","Object","-1","","0.5,0.5","-0.2,0","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":44,"pos":[-3632,224],"params":["Inherit","False","Property","_DepthFade_Distance","DepthFade_Distance","18","0","Create","True","0","0","0","False","0","False","Object","-1","","1","0.4","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":40,"pos":[-4032,416],"params":["Inherit","False","37","Distortion","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.PannerNode, AmplifyShaderEditor","id":41,"pos":[-4096,608],"params":["Inherit","False","3","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","1","FLOAT","1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.PannerNode, AmplifyShaderEditor","id":42,"pos":[-4144,1040],"params":["Inherit","False","3","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","1","FLOAT","1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":43,"pos":[-4032,832],"params":["Inherit","False","37","Distortion","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.DepthFade, AmplifyShaderEditor","id":47,"pos":[-3312,208],"params":["Inherit","False","True","True","False","2","1","FLOAT3","0,0,0","False","0","FLOAT","1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":45,"pos":[-3840,608],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":46,"pos":[-3872,976],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.OneMinusNode, AmplifyShaderEditor","id":48,"pos":[-2992,224],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":50,"pos":[-3216,0],"params":["Inherit","False","Property","_Fresnel_Scale","Fresnel_Scale","15","0","Create","True","0","0","0","False","0","False","Object","-1","","1","3","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":51,"pos":[-3216,80],"params":["Inherit","False","Property","_Fresnel_Power","Fresnel_Power","16","0","Create","True","0","0","0","False","0","False","Object","-1","","5","1.5","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.TexCoordVertexDataNode, AmplifyShaderEditor","id":53,"pos":[-3248,-240],"params":["Inherit","False","0","4","0","5","FLOAT4","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor","id":49,"pos":[-3680,592],"params":["Inherit","True","Property","_Noise_01_Texture","Noise_01_Texture","2","0","Create","True","0","0","0","False","0","False","","-1","301564cad965bbb4da5072b5cf9406cb","301564cad965bbb4da5072b5cf9406cb","True","0","False","white","Auto","False","Object","-1","Auto","Texture2D","False","8","0","SAMPLER2D","","False","1","FLOAT2","0,0","False","2","FLOAT","0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT","1","False","6","FLOAT","0","False","7","SAMPLERSTATE","","False","6","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4","FLOAT3","5"]}
{"type":"AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor","id":52,"pos":[-3712,992],"params":["Inherit","True","Property","_Noise_02_Texture","Noise_02_Texture","3","0","Create","True","0","0","0","False","0","False","","-1","2f822f6dfbe26f44eadb94a1b925409d","2f822f6dfbe26f44eadb94a1b925409d","True","0","False","white","Auto","False","Object","-1","Auto","Texture2D","False","8","0","SAMPLER2D","","False","1","FLOAT2","0,0","False","2","FLOAT","0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT","1","False","6","FLOAT","0","False","7","SAMPLERSTATE","","False","6","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4","FLOAT3","5"]}
{"type":"AmplifyShaderEditor.FresnelNode, AmplifyShaderEditor","id":54,"pos":[-2960,-64],"params":["Inherit","True","Standard","WorldNormal","ViewDir","False","False","5","0","FLOAT3","0,0,1","False","4","FLOAT3","0,0,0","False","1","FLOAT","0","False","2","FLOAT","1","False","3","FLOAT","5","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":93,"pos":[-2816,224],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":56,"pos":[-3312,800],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":57,"pos":[-3264,928],"params":["Inherit","False","Property","_Opacity_Power","Opacity_Power","14","0","Create","True","0","0","0","False","0","False","Object","-1","","1","0.4","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":58,"pos":[-2602.427,32],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":63,"pos":[-1792,896],"params":["Inherit","False","Property","_Opacity_Boost","Opacity_Boost","21","0","Create","True","0","0","0","False","0","False","Object","-1","","5","6","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.PowerNode, AmplifyShaderEditor","id":59,"pos":[-3040,816],"params":["Inherit","False","False","2","0","FLOAT","0","False","1","FLOAT","1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":94,"pos":[-2436.274,16.80685],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":67,"pos":[-1792,768],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":96,"pos":[-1664,768],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.TexCoordVertexDataNode, AmplifyShaderEditor","id":62,"pos":[-1792,1152],"params":["Inherit","False","1","4","0","5","FLOAT4","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":66,"pos":[-1408,1152],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0.1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":60,"pos":[-2432,768],"params":["Inherit","True","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":86,"pos":[-2048,0],"params":["Inherit","False","Property","_Color_Step","Color_Step","22","0","Create","True","0","0","0","False","0","False","Object","-1","","0.05","0.4","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":64,"pos":[-896,1152],"params":["Inherit","False","Property","_Opacity_DepthFade_Intensity","Opacity_DepthFade_Intensity","17","0","Create","True","0","0","0","False","0","False","Object","-1","","1","0.1","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SmoothstepOpNode, AmplifyShaderEditor","id":69,"pos":[-1408,768],"params":["Inherit","True","3","0","FLOAT","0","False","1","FLOAT","0","False","2","FLOAT","1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":95,"pos":[-2176,768],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":89,"pos":[-2048,-256],"params":["Inherit","False","Property","_Color_StepMin","Color_StepMin","23","0","Create","True","0","0","0","False","0","False","Object","-1","","0","0.01","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":91,"pos":[-1792,-128],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0.1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":101,"pos":[-1152,768],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.DepthFade, AmplifyShaderEditor","id":65,"pos":[-896,1024],"params":["Inherit","False","True","True","False","2","1","FLOAT3","0,0,0","False","0","FLOAT","1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SmoothstepOpNode, AmplifyShaderEditor","id":78,"pos":[-1536,-256],"params":["Inherit","True","3","0","FLOAT","0","False","1","FLOAT","0","False","2","FLOAT","1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":82,"pos":[-1168,0],"params":["Inherit","False","Property","_Color_Min","Color_Min","24","0","Create","True","0","0","0","False","0","False","Object","-1","","0","0.4","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":70,"pos":[-896,768],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":102,"pos":[-1280,-256],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.VertexColorNode, AmplifyShaderEditor","id":71,"pos":[-1024,256],"params":["Inherit","False","0","5","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":73,"pos":[-768,768],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.ClampOpNode, AmplifyShaderEditor","id":76,"pos":[-1024,-256],"params":["Inherit","True","3","0","FLOAT","0","False","1","FLOAT","0.25","False","2","FLOAT","1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.ComponentMaskNode, AmplifyShaderEditor","id":74,"pos":[-768,256],"params":["Inherit","False","True","True","True","False","1","0","COLOR","0,0,0,0","False","1","FLOAT3","0"]}
{"type":"AmplifyShaderEditor.CommentaryNode, AmplifyShaderEditor","id":10,"pos":[464,-48],"params":["Inherit","False","1252","163.3674","Ge Lush was here! <3","5","15","14","13","12","11","Ge Lush was here! <3","0.4902092,0.3301886,1,1","0","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":79,"pos":[-512,640],"params":["Inherit","True","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":75,"pos":[-512,-256],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT3","0,0,0","False","1","FLOAT3","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":83,"pos":[-640,384],"params":["Inherit","False","Property","_Emissive_Intensity","Emissive_Intensity","20","0","Create","True","0","0","0","False","0","False","Object","-1","","1","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":11,"pos":[512,0],"params":["Inherit","False","Property","_Cull","Cull","25","0","Create","True","0","0","0","True","3","Space(33)","Header(AR)","Space(13)","False","Object","-1","","2","2","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":12,"pos":[768,0],"params":["Inherit","False","Property","_Src","Src","26","0","Create","True","0","0","0","True","0","False","Object","-1","","5","5","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":13,"pos":[1024,0],"params":["Inherit","False","Property","_Dst","Dst","27","0","Create","True","0","0","0","True","0","False","Object","-1","","10","10","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":14,"pos":[1280,0],"params":["Inherit","False","Property","_ZWrite","ZWrite","28","0","Create","True","0","0","0","True","0","False","Object","-1","","0","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":15,"pos":[1536,0],"params":["Inherit","False","Property","_ZTest","ZTest","29","0","Create","True","0","0","0","True","0","False","Object","-1","","2","2","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":77,"pos":[-6336,800],"params":["Inherit","False","Property","_Mask_Scale","Mask_Scale","5","0","Create","True","0","0","0","False","0","False","Object","-1","","1,1","1,1","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":80,"pos":[-6016,1056],"params":["Inherit","False","Property","_Mask_Speed","Mask_Speed","6","0","Create","True","0","0","0","False","0","False","Object","-1","","0,0","0,0","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":84,"pos":[-6144,912],"params":["Inherit","False","0","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":85,"pos":[-5600,752],"params":["Inherit","False","37","Distortion","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor","id":87,"pos":[-5216,864],"params":["Inherit","True","Property","_Mask_Texture","Mask_Texture","1","0","Create","True","0","0","0","False","0","False","","-1","2b03b59c1f786984297d70163e795d57","2b03b59c1f786984297d70163e795d57","True","0","False","white","Auto","False","Object","-1","Auto","Texture2D","False","8","0","SAMPLER2D","","False","1","FLOAT2","0,0","False","2","FLOAT","0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT","1","False","6","FLOAT","0","False","7","SAMPLERSTATE","","False","6","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4","FLOAT3","5"]}
{"type":"AmplifyShaderEditor.PannerNode, AmplifyShaderEditor","id":88,"pos":[-5792,912],"params":["Inherit","False","3","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","1","FLOAT","1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":90,"pos":[-5424,880],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":98,"pos":[-256,640],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":81,"pos":[-384,384],"params":["Inherit","False","2","2","0","FLOAT3","0,0,0","False","1","FLOAT","0","False","1","FLOAT3","0"]}
{"type":"AmplifyShaderEditor.StandardSurfaceOutputNode, AmplifyShaderEditor","id":100,"pos":[0,0],"params":["Float","False","True","-1","3","AmplifyShaderEditor.MaterialInspector","0","0","Unlit","Vefects/SH_Vefects_VFX_Fresnel_Step_BIRP","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","Back","0","True","_ZWrite","0","True","_ZTest","False","0","False","","0","False","","False","0","0","False","","0","Custom","0.5","True","False","0","True","Transparent","","Transparent","All","14","all","True","True","True","True","0","False","","False","0","False","","255","False","","255","False","","0","False","","0","False","","0","False","","0","False","","0","False","","0","False","","0","False","","0","False","","False","2","15","10","25","False","0.5","False","2","5","True","_Src","10","True","_Dst","0","0","False","","0","False","","0","False","","0","False","","0","False","0","0,0,0,0","VertexOffset","True","False","Cylindrical","False","True","Relative","0","","0","-1","-1","-1","0","False","0","0","True","_Cull","-1","0","False","","0","0","0","False","0.1","False","","0","False","","False","16","0","FLOAT3","0,0,0","False","1","FLOAT3","0,0,0","False","2","FLOAT3","0,0,0","False","3","FLOAT","0","False","4","FLOAT","0","False","6","FLOAT3","0,0,0","False","7","FLOAT3","0,0,0","False","8","FLOAT","0","False","9","FLOAT","0","False","10","FLOAT","0","False","13","FLOAT3","0,0,0","False","11","FLOAT3","0,0,0","False","12","FLOAT3","0,0,0","False","16","FLOAT4","0,0,0,0","False","14","FLOAT4","0,0,0,0","False","15","FLOAT3","0,0,0","False","0"]}
{"wire":[19,0,17,0]}
{"wire":[19,1,18,0]}
{"wire":[21,0,19,0]}
{"wire":[24,0,20,0]}
{"wire":[25,0,24,0]}
{"wire":[25,2,22,0]}
{"wire":[25,1,23,0]}
{"wire":[26,1,25,0]}
{"wire":[29,0,26,1]}
{"wire":[29,1,27,0]}
{"wire":[31,0,29,0]}
{"wire":[31,1,28,0]}
{"wire":[33,0,32,0]}
{"wire":[34,0,30,0]}
{"wire":[37,0,31,0]}
{"wire":[41,0,34,0]}
{"wire":[41,2,39,0]}
{"wire":[41,1,35,0]}
{"wire":[42,0,33,0]}
{"wire":[42,2,36,0]}
{"wire":[42,1,38,0]}
{"wire":[47,0,44,0]}
{"wire":[45,0,40,0]}
{"wire":[45,1,41,0]}
{"wire":[46,0,43,0]}
{"wire":[46,1,42,0]}
{"wire":[48,0,47,0]}
{"wire":[49,1,45,0]}
{"wire":[52,1,46,0]}
{"wire":[54,1,53,3]}
{"wire":[54,2,50,0]}
{"wire":[54,3,51,0]}
{"wire":[93,0,48,0]}
{"wire":[56,0,49,1]}
{"wire":[56,1,52,1]}
{"wire":[58,0,54,0]}
{"wire":[58,1,93,0]}
{"wire":[59,0,56,0]}
{"wire":[59,1,57,0]}
{"wire":[94,0,58,0]}
{"wire":[67,0,95,0]}
{"wire":[67,1,63,0]}
{"wire":[96,0,67,0]}
{"wire":[66,0,62,1]}
{"wire":[66,1,62,2]}
{"wire":[60,0,94,0]}
{"wire":[60,1,59,0]}
{"wire":[69,0,96,0]}
{"wire":[69,1,62,1]}
{"wire":[69,2,66,0]}
{"wire":[95,0,60,0]}
{"wire":[91,0,89,0]}
{"wire":[91,1,86,0]}
{"wire":[101,0,69,0]}
{"wire":[65,0,64,0]}
{"wire":[78,0,95,0]}
{"wire":[78,1,89,0]}
{"wire":[78,2,91,0]}
{"wire":[70,0,101,0]}
{"wire":[70,1,65,0]}
{"wire":[102,0,78,0]}
{"wire":[73,0,70,0]}
{"wire":[76,0,102,0]}
{"wire":[76,1,82,0]}
{"wire":[74,0,71,0]}
{"wire":[79,0,71,4]}
{"wire":[79,1,73,0]}
{"wire":[75,0,76,0]}
{"wire":[75,1,74,0]}
{"wire":[84,0,77,0]}
{"wire":[87,1,90,0]}
{"wire":[88,0,84,0]}
{"wire":[88,2,80,0]}
{"wire":[90,0,85,0]}
{"wire":[90,1,88,0]}
{"wire":[98,0,79,0]}
{"wire":[81,0,75,0]}
{"wire":[81,1,83,0]}
{"wire":[100,2,81,0]}
{"wire":[100,9,98,0]}
ASEEND*/
//CHKSM=1CBAB1AB0C7A8FC126B063751E37A6F5811EEC03