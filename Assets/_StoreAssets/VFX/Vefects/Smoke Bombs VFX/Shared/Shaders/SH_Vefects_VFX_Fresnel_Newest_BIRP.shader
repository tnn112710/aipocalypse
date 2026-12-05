// Made with Amplify Shader Editor v1.9.9.12
// Available at the Unity Asset Store - http://u3d.as/y3X 
Shader "Vefects/SH_Vefects_VFX_Fresnel_Newest_BIRP"
{
	Properties
	{
		_Noise_Color_Texture( "Noise_Color_Texture", 2D ) = "white" {}
		_Noise_01_Texture( "Noise_01_Texture", 2D ) = "white" {}
		_TextureSample0( "Texture Sample 0", 2D ) = "white" {}
		_Noise_02_Texture( "Noise_02_Texture", 2D ) = "white" {}
		_NoiseDistortion_Texture( "NoiseDistortion_Texture", 2D ) = "white" {}
		_NoiseColor_Scale( "NoiseColor_Scale", Vector ) = ( 1, 1, 0, 0 )
		_Noise_01_Scale( "Noise_01_Scale", Vector ) = ( 0.8, 0.8, 0, 0 )
		_Noise_02_Scale( "Noise_02_Scale", Vector ) = ( 1, 1, 0, 0 )
		_NoiseDistortion_Scale( "NoiseDistortion_Scale", Vector ) = ( 1, 1, 0, 0 )
		_Noise_01_Speed( "Noise_01_Speed", Vector ) = ( 0.5, 0.5, 0, 0 )
		_NoiseColor_Speed( "NoiseColor_Speed", Vector ) = ( 0, 0, 0, 0 )
		_Noise_02_Speed( "Noise_02_Speed", Vector ) = ( -0.2, 0.4, 0, 0 )
		_NoiseColor_Power( "NoiseColor_Power", Float ) = 1
		_Vector0( "Vector 0", Vector ) = ( 1, 1, 0, 0 )
		_NoiseColor_Intensity( "NoiseColor_Intensity", Float ) = 1
		_Mask_Offset( "Mask_Offset", Vector ) = ( 0, 0, 0, 0 )
		_NoiseDistortion_Speed( "NoiseDistortion_Speed", Vector ) = ( 0.2, 0.25, 0, 0 )
		_NoiseDistortion_Intensity( "NoiseDistortion_Intensity", Float ) = 1
		_Opacity_Boost( "Opacity_Boost", Float ) = 10
		_Mask_Multiply( "Mask_Multiply", Float ) = 1
		_Opacity_Power( "Opacity_Power", Float ) = 1
		_Fresnel_Scale( "Fresnel_Scale", Float ) = 1
		_Fresnel_Power( "Fresnel_Power", Float ) = 5
		_Color_2( "Color_2", Color ) = ( 1, 1, 1, 0 )
		_Color_1( "Color_1", Color ) = ( 1, 1, 1, 0 )
		_Mask_Power( "Mask_Power", Float ) = 1
		_Opacity_DepthFade_Intensity( "Opacity_DepthFade_Intensity", Float ) = 1
		_DepthFade_Distance( "DepthFade_Distance", Float ) = 1
		_DistortionMask( "DistortionMask", Float ) = 0
		_Global_Speed( "Global_Speed", Float ) = 1
		_Dissolve( "Dissolve", Float ) = 0
		_Emissive_Intensity( "Emissive_Intensity", Float ) = 1
		[Space(33)][Header(AR)][Space(13)] _Cull( "Cull", Float ) = 2
		_Src( "Src", Float ) = 5
		_Dst( "Dst", Float ) = 10
		_ZWrite( "ZWrite", Float ) = 0
		_ZTest( "ZTest", Float ) = 2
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
		#include "UnityShaderVariables.cginc"
		#include "UnityCG.cginc"
		#pragma target 3.5
		#define ASE_VERSION 19912
		#pragma surface surf Unlit keepalpha noshadow 
		#undef TRANSFORM_TEX
		#define TRANSFORM_TEX(tex,name) float4(tex.xy * name##_ST.xy + name##_ST.zw, tex.z, tex.w)
		struct Input
		{
			float4 uv_texcoord;
			float4 vertexColor : COLOR;
			float3 worldPos;
			float3 worldNormal;
			float4 screenPos;
		};

		uniform float _Cull;
		uniform float _Src;
		uniform float _Dst;
		uniform float _ZWrite;
		uniform float _ZTest;
		uniform float4 _Color_1;
		uniform float4 _Color_2;
		uniform sampler2D _Noise_Color_Texture;
		uniform sampler2D _NoiseDistortion_Texture;
		uniform float _Global_Speed;
		uniform float2 _NoiseDistortion_Speed;
		uniform float2 _NoiseDistortion_Scale;
		uniform float _NoiseDistortion_Intensity;
		uniform float2 _NoiseColor_Speed;
		uniform float2 _NoiseColor_Scale;
		uniform float _NoiseColor_Intensity;
		uniform float _NoiseColor_Power;
		uniform float _Emissive_Intensity;
		uniform float _Fresnel_Scale;
		uniform float _Fresnel_Power;
		UNITY_DECLARE_DEPTH_TEXTURE( _CameraDepthTexture );
		uniform float4 _CameraDepthTexture_TexelSize;
		uniform float _DepthFade_Distance;
		uniform sampler2D _TextureSample0;
		uniform float _DistortionMask;
		uniform float2 _Vector0;
		uniform float2 _Mask_Offset;
		uniform float _Mask_Power;
		uniform float _Mask_Multiply;
		uniform sampler2D _Noise_01_Texture;
		uniform float2 _Noise_01_Speed;
		uniform float2 _Noise_01_Scale;
		uniform sampler2D _Noise_02_Texture;
		uniform float2 _Noise_02_Speed;
		uniform float2 _Noise_02_Scale;
		uniform float _Opacity_Power;
		uniform float _Opacity_Boost;
		uniform float _Dissolve;
		uniform float _Opacity_DepthFade_Intensity;

		inline half4 LightingUnlit( SurfaceOutput s, half3 lightDir, half atten )
		{
			return half4 ( 0, 0, 0, s.Alpha );
		}

		void surf( Input i , inout SurfaceOutput o )
		{
			float global_speed21 = ( _Global_Speed * _Time.y );
			float2 uvs_TexCoord22 = i.uv_texcoord;
			uvs_TexCoord22.xy = i.uv_texcoord.xy * _NoiseDistortion_Scale;
			float2 panner25 = ( global_speed21 * _NoiseDistortion_Speed + uvs_TexCoord22.xy);
			float Distortion34 = ( ( tex2D( _NoiseDistortion_Texture, panner25 ).r * 0.1 ) * _NoiseDistortion_Intensity );
			float2 uvs_TexCoord117 = i.uv_texcoord;
			uvs_TexCoord117.xy = i.uv_texcoord.xy * _NoiseColor_Scale;
			float2 panner106 = ( 1.0 * _Time.y * _NoiseColor_Speed + uvs_TexCoord117.xy);
			float clampResult96 = clamp( pow( ( tex2D( _Noise_Color_Texture, ( Distortion34 + panner106 ) ).r * _NoiseColor_Intensity ) , _NoiseColor_Power ) , 0.0 , 1.0 );
			float3 lerpResult97 = lerp( (_Color_1).rgb , (_Color_2).rgb , clampResult96);
			o.Emission = ( ( lerpResult97 * (i.vertexColor).rgb ) * _Emissive_Intensity );
			float3 ase_positionWS = i.worldPos;
			float3 ase_viewVectorWS = ( ( unity_OrthoParams.w == 0 ) ? _WorldSpaceCameraPos - ase_positionWS : UNITY_MATRIX_V[ 2 ].xyz );
			float3 ase_viewDirWS = normalize( ase_viewVectorWS );
			float3 ase_normalWS = i.worldNormal;
			float fresnelNdotV75 = dot( ase_normalWS, ase_viewDirWS );
			float fresnelNode75 = ( i.uv_texcoord.z + _Fresnel_Scale * pow( 1.0 - fresnelNdotV75, _Fresnel_Power ) );
			float4 ase_positionSS = float4( i.screenPos.xyz , i.screenPos.w + 1e-7 );
			float4 ase_positionSSNorm = ase_positionSS / ase_positionSS.w;
			ase_positionSSNorm.z = ( UNITY_NEAR_CLIP_VALUE >= 0 ) ? ase_positionSSNorm.z : ase_positionSSNorm.z * 0.5 + 0.5;
			float screenDepth67 = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE( _CameraDepthTexture, ase_positionSSNorm.xy ));
			float distanceDepth67 = saturate( ( screenDepth67 - LinearEyeDepth( ase_positionSSNorm.z ) ) / ( _DepthFade_Distance ) );
			float2 appendResult39 = (float2(0.0 , 0.0));
			float2 uvs_TexCoord36 = i.uv_texcoord;
			uvs_TexCoord36.xy = i.uv_texcoord.xy * _Vector0 + _Mask_Offset;
			float2 panner40 = ( global_speed21 * appendResult39 + uvs_TexCoord36.xy);
			float2 uvs_TexCoord49 = i.uv_texcoord;
			uvs_TexCoord49.xy = i.uv_texcoord.xy * _Noise_01_Scale;
			float2 panner54 = ( global_speed21 * _Noise_01_Speed + uvs_TexCoord49.xy);
			float2 uvs_TexCoord46 = i.uv_texcoord;
			uvs_TexCoord46.xy = i.uv_texcoord.xy * _Noise_02_Scale;
			float2 panner52 = ( global_speed21 * _Noise_02_Speed + uvs_TexCoord46.xy);
			float screenDepth85 = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE( _CameraDepthTexture, ase_positionSSNorm.xy ));
			float distanceDepth85 = saturate( ( screenDepth85 - LinearEyeDepth( ase_positionSSNorm.z ) ) / ( _Opacity_DepthFade_Intensity ) );
			o.Alpha = saturate( ( i.vertexColor.a * saturate( ( saturate( ( saturate( ( saturate( ( fresnelNode75 + ( 1.0 - distanceDepth67 ) ) ) * saturate( ( saturate( pow( saturate( ( saturate( ( ( tex2D( _TextureSample0, ( ( Distortion34 * _DistortionMask ) + panner40 ) ).r * _Mask_Power ) * _Mask_Multiply ) ) * saturate( ( tex2D( _Noise_01_Texture, ( Distortion34 + panner54 ) ).r * tex2D( _Noise_02_Texture, ( Distortion34 + panner52 ) ).r ) ) ) ) , _Opacity_Power ) ) * _Opacity_Boost ) ) ) ) - ( i.uv_texcoord.w + _Dissolve ) ) ) * distanceDepth85 ) ) ) );
		}

		ENDCG
	}
	Fallback Off
	CustomEditor "AmplifyShaderEditor.MaterialInspector"
}
/*ASEBEGIN
Version=19912
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":31,"pos":[-5440,576],"params":["Inherit","False","Property","_Mask_Offset","Mask_Offset","19","0","Create","True","0","0","0","False","0","False","Object","-1","","0,0","0,0","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":32,"pos":[-5200,608],"params":["Inherit","False","Constant","_Float1","Float 1","35","0","Create","True","0","0","0","False","0","False","Object","-1","","0","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":33,"pos":[-5472,400],"params":["Inherit","False","Property","_Vector0","Vector 0","17","0","Create","True","0","0","0","False","0","False","Object","-1","","1,1","1,1","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":35,"pos":[-4912,224],"params":["Inherit","False","34","Distortion","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":36,"pos":[-5232,464],"params":["Inherit","False","0","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0.28,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":37,"pos":[-4944,352],"params":["Inherit","False","Property","_DistortionMask","DistortionMask","32","0","Create","True","0","0","0","False","0","False","Object","-1","","0","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":38,"pos":[-5056,768],"params":["Inherit","False","21","global_speed","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.DynamicAppendNode, AmplifyShaderEditor","id":39,"pos":[-5040,640],"params":["Inherit","False","FLOAT2","4","0","FLOAT","0","False","1","FLOAT","0","False","2","FLOAT","0","False","3","FLOAT","0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":41,"pos":[-5104,1648],"params":["Inherit","False","Property","_Noise_02_Scale","Noise_02_Scale","11","0","Create","True","0","0","0","False","0","False","Object","-1","","1,1","1,3","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":42,"pos":[-5040,1168],"params":["Inherit","False","Property","_Noise_01_Scale","Noise_01_Scale","10","0","Create","True","0","0","0","False","0","False","Object","-1","","0.8,0.8","2,5","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.PannerNode, AmplifyShaderEditor","id":40,"pos":[-4848,464],"params":["Inherit","False","3","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","1","FLOAT","1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":43,"pos":[-4688,304],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":45,"pos":[-4848,1904],"params":["Inherit","False","21","global_speed","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":46,"pos":[-4896,1632],"params":["Inherit","False","0","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":47,"pos":[-4848,1296],"params":["Inherit","False","Property","_Noise_01_Speed","Noise_01_Speed","13","0","Create","True","0","0","0","False","0","False","Object","-1","","0.5,0.5","-0.2,0.4","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":48,"pos":[-4864,1760],"params":["Inherit","False","Property","_Noise_02_Speed","Noise_02_Speed","15","0","Create","True","0","0","0","False","0","False","Object","-1","","-0.2,0.4","-0.5,0","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":49,"pos":[-4832,1152],"params":["Inherit","False","0","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":50,"pos":[-4832,1440],"params":["Inherit","False","21","global_speed","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":44,"pos":[-4576,448],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.PannerNode, AmplifyShaderEditor","id":52,"pos":[-4624,1632],"params":["Inherit","False","3","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","1","FLOAT","1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.PannerNode, AmplifyShaderEditor","id":54,"pos":[-4576,1200],"params":["Inherit","False","3","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","1","FLOAT","1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":55,"pos":[-4512,1008],"params":["Inherit","False","34","Distortion","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":56,"pos":[-4512,1408],"params":["Inherit","False","34","Distortion","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":16,"pos":[-4864,-192],"params":["Inherit","False","Property","_Global_Speed","Global_Speed","33","0","Create","True","0","0","0","False","0","False","Object","-1","","1","0.5","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleTimeNode, AmplifyShaderEditor","id":17,"pos":[-4864,-112],"params":["Inherit","False","1","0","FLOAT","1","False","5","FLOAT","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":51,"pos":[-4192,672],"params":["Inherit","False","Property","_Mask_Power","Mask_Power","29","0","Create","True","0","0","0","False","0","False","Object","-1","","1","1","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor","id":53,"pos":[-4384,432],"params":["Inherit","True","Property","_TextureSample0","Texture Sample 0","4","0","Create","True","0","0","0","False","0","False","","-1","None","None","True","0","False","white","Auto","False","Object","-1","Auto","Texture2D","False","8","0","SAMPLER2D","","False","1","FLOAT2","0,0","False","2","FLOAT","0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT","1","False","6","FLOAT","0","False","7","SAMPLERSTATE","","False","6","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4","FLOAT3","5"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":58,"pos":[-4352,1568],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":59,"pos":[-4320,1200],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.CommentaryNode, AmplifyShaderEditor","id":18,"pos":[-5344,-880],"params":["Inherit","False","2038.752","588.1584","DISTORTION","11","34","30","29","28","27","26","25","24","23","22","20","","0.4669811,0.9251378,1,1","0","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":19,"pos":[-4704,-192],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":60,"pos":[-4000,464],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor","id":63,"pos":[-4160,1184],"params":["Inherit","True","Property","_Noise_01_Texture","Noise_01_Texture","3","0","Create","True","0","0","0","False","0","False","","-1","301564cad965bbb4da5072b5cf9406cb","301564cad965bbb4da5072b5cf9406cb","True","0","False","white","Auto","False","Object","-1","Auto","Texture2D","False","8","0","SAMPLER2D","","False","1","FLOAT2","0,0","False","2","FLOAT","0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT","1","False","6","FLOAT","0","False","7","SAMPLERSTATE","","False","6","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4","FLOAT3","5"]}
{"type":"AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor","id":64,"pos":[-4192,1568],"params":["Inherit","True","Property","_Noise_02_Texture","Noise_02_Texture","5","0","Create","True","0","0","0","False","0","False","","-1","2f822f6dfbe26f44eadb94a1b925409d","2f822f6dfbe26f44eadb94a1b925409d","True","0","False","white","Auto","False","Object","-1","Auto","Texture2D","False","8","0","SAMPLER2D","","False","1","FLOAT2","0,0","False","2","FLOAT","0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT","1","False","6","FLOAT","0","False","7","SAMPLERSTATE","","False","6","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4","FLOAT3","5"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":57,"pos":[-3936,672],"params":["Inherit","False","Property","_Mask_Multiply","Mask_Multiply","23","0","Create","True","0","0","0","False","0","False","Object","-1","","1","1","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":20,"pos":[-5312,-784],"params":["Inherit","False","Property","_NoiseDistortion_Scale","NoiseDistortion_Scale","12","0","Create","True","0","0","0","False","0","False","Object","-1","","1,1","1,1","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":21,"pos":[-4544,-208],"params":["Inherit","False","global_speed","-1","True","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":65,"pos":[-3792,1392],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":62,"pos":[-3760,464],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":22,"pos":[-5056,-800],"params":["Inherit","False","0","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":23,"pos":[-5120,-672],"params":["Inherit","False","Property","_NoiseDistortion_Speed","NoiseDistortion_Speed","20","0","Create","True","0","0","0","False","0","False","Object","-1","","0.2,0.25","0.5,0","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":24,"pos":[-5072,-528],"params":["Inherit","False","21","global_speed","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":126,"pos":[-3616,1376],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":66,"pos":[-3584,464],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.PannerNode, AmplifyShaderEditor","id":25,"pos":[-4800,-800],"params":["Inherit","False","3","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","1","FLOAT","1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":73,"pos":[-3376,464],"params":["Inherit","True","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor","id":26,"pos":[-4608,-832],"params":["Inherit","True","Property","_NoiseDistortion_Texture","NoiseDistortion_Texture","6","0","Create","True","0","0","0","False","0","False","","-1","02b0d0a96eedb3d4fa5664350b35ba23","02b0d0a96eedb3d4fa5664350b35ba23","True","0","False","white","Auto","False","Object","-1","Auto","Texture2D","False","8","0","SAMPLER2D","","False","1","FLOAT2","0,0","False","2","FLOAT","0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT","1","False","6","FLOAT","0","False","7","SAMPLERSTATE","","False","6","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4","FLOAT3","5"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":27,"pos":[-4320,-672],"params":["Inherit","False","Constant","_Float0","Float 0","8","0","Create","True","0","0","0","False","0","False","Object","-1","","0.1","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":61,"pos":[-3264,-128],"params":["Inherit","False","Property","_DepthFade_Distance","DepthFade_Distance","31","0","Create","True","0","0","0","False","0","False","Object","-1","","1","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":68,"pos":[-2944,576],"params":["Inherit","False","Property","_Opacity_Power","Opacity_Power","24","0","Create","True","0","0","0","False","0","False","Object","-1","","1","0.6","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":129,"pos":[-3120,464],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":28,"pos":[-4176,-800],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0.1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":29,"pos":[-4256,-560],"params":["Inherit","False","Property","_NoiseDistortion_Intensity","NoiseDistortion_Intensity","21","0","Create","True","0","0","0","False","0","False","Object","-1","","1","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":69,"pos":[-2832,-272],"params":["Inherit","False","Property","_Fresnel_Power","Fresnel_Power","26","0","Create","True","0","0","0","False","0","False","Object","-1","","5","1","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":70,"pos":[-2832,-352],"params":["Inherit","False","Property","_Fresnel_Scale","Fresnel_Scale","25","0","Create","True","0","0","0","False","0","False","Object","-1","","1","1","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.TexCoordVertexDataNode, AmplifyShaderEditor","id":71,"pos":[-2880,-608],"params":["Inherit","False","0","4","0","5","FLOAT4","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.DepthFade, AmplifyShaderEditor","id":67,"pos":[-2944,-160],"params":["Inherit","False","True","True","False","2","1","FLOAT3","0,0,0","False","0","FLOAT","1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.PowerNode, AmplifyShaderEditor","id":74,"pos":[-2944,464],"params":["Inherit","False","False","2","0","FLOAT","0","False","1","FLOAT","1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":30,"pos":[-3952,-800],"params":["Inherit","True","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.FresnelNode, AmplifyShaderEditor","id":75,"pos":[-2576,-416],"params":["Inherit","True","Standard","WorldNormal","ViewDir","False","False","5","0","FLOAT3","0,0,1","False","4","FLOAT3","0,0,0","False","1","FLOAT","0","False","2","FLOAT","1","False","3","FLOAT","5","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.OneMinusNode, AmplifyShaderEditor","id":72,"pos":[-2624,-144],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":76,"pos":[-2672,592],"params":["Inherit","False","Property","_Opacity_Boost","Opacity_Boost","22","0","Create","True","0","0","0","False","0","False","Object","-1","","10","2.5","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":127,"pos":[-2752,464],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":114,"pos":[-2864,-1008],"params":["Inherit","False","Property","_NoiseColor_Scale","NoiseColor_Scale","9","0","Create","True","0","0","0","False","0","False","Object","-1","","1,1","1,1","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":34,"pos":[-3536,-816],"params":["Inherit","False","Distortion","-1","True","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":78,"pos":[-2176,-384],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":79,"pos":[-2480,464],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":117,"pos":[-2656,-1024],"params":["Inherit","False","0","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":118,"pos":[-2656,-880],"params":["Inherit","False","Property","_NoiseColor_Speed","NoiseColor_Speed","14","0","Create","True","0","0","0","False","0","False","Object","-1","","0,0","0,0","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":124,"pos":[-2064,-288],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":128,"pos":[-2320,464],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.PannerNode, AmplifyShaderEditor","id":106,"pos":[-2400,-976],"params":["Inherit","False","3","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","1","FLOAT","1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":108,"pos":[-2336,-1152],"params":["Inherit","False","34","Distortion","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":82,"pos":[-2160,416],"params":["Inherit","True","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.TexCoordVertexDataNode, AmplifyShaderEditor","id":81,"pos":[-2048,768],"params":["Inherit","False","0","4","0","5","FLOAT4","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":80,"pos":[-1920,1024],"params":["Inherit","False","Property","_Dissolve","Dissolve","34","0","Create","True","0","0","0","False","0","False","Object","-1","","0","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":119,"pos":[-2144,-992],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":86,"pos":[-1728,624],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":125,"pos":[-1872,432],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":93,"pos":[-1872,-544],"params":["Inherit","False","Property","_NoiseColor_Intensity","NoiseColor_Intensity","18","0","Create","True","0","0","0","False","0","False","Object","-1","","1","1","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor","id":111,"pos":[-1984,-1008],"params":["Inherit","True","Property","_Noise_Color_Texture","Noise_Color_Texture","2","0","Create","True","0","0","0","False","0","False","","-1","301564cad965bbb4da5072b5cf9406cb","301564cad965bbb4da5072b5cf9406cb","True","0","False","white","Auto","False","Object","-1","Auto","Texture2D","False","8","0","SAMPLER2D","","False","1","FLOAT2","0,0","False","2","FLOAT","0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT","1","False","6","FLOAT","0","False","7","SAMPLERSTATE","","False","6","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4","FLOAT3","5"]}
{"type":"AmplifyShaderEditor.SimpleSubtractOpNode, AmplifyShaderEditor","id":88,"pos":[-1488,432],"params":["Inherit","True","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":83,"pos":[-1408,896],"params":["Inherit","False","Property","_Opacity_DepthFade_Intensity","Opacity_DepthFade_Intensity","30","0","Create","True","0","0","0","False","0","False","Object","-1","","1","2.5","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":94,"pos":[-1584,-560],"params":["Inherit","False","Property","_NoiseColor_Power","NoiseColor_Power","16","0","Create","True","0","0","0","False","0","False","Object","-1","","1","1","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":110,"pos":[-1648,-656],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":122,"pos":[-1248,432],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.DepthFade, AmplifyShaderEditor","id":85,"pos":[-1408,768],"params":["Inherit","False","True","True","False","2","1","FLOAT3","0,0,0","False","0","FLOAT","1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.PowerNode, AmplifyShaderEditor","id":113,"pos":[-1376,-656],"params":["Inherit","True","False","2","0","FLOAT","0","False","1","FLOAT","1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.ColorNode, AmplifyShaderEditor","id":115,"pos":[-1568,-848],"params":["Inherit","False","Property","_Color_2","Color_2","27","0","Create","True","0","0","0","False","0","False","Object","-1","","1,1,1,0","1,1,1,0","True","True","0","6","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4","FLOAT3","5"]}
{"type":"AmplifyShaderEditor.ColorNode, AmplifyShaderEditor","id":121,"pos":[-1568,-1072],"params":["Inherit","False","Property","_Color_1","Color_1","28","0","Create","True","0","0","0","False","0","False","Object","-1","","1,1,1,0","1,1,1,0","True","True","0","6","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4","FLOAT3","5"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":89,"pos":[-896,512],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.VertexColorNode, AmplifyShaderEditor","id":90,"pos":[-1024,-128],"params":["Inherit","False","0","5","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.ClampOpNode, AmplifyShaderEditor","id":96,"pos":[-1104,-656],"params":["Inherit","False","3","0","FLOAT","0","False","1","FLOAT","0","False","2","FLOAT","1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.ComponentMaskNode, AmplifyShaderEditor","id":102,"pos":[-1280,-848],"params":["Inherit","False","True","True","True","False","1","0","COLOR","0,0,0,0","False","1","FLOAT3","0"]}
{"type":"AmplifyShaderEditor.ComponentMaskNode, AmplifyShaderEditor","id":116,"pos":[-1296,-1040],"params":["Inherit","False","True","True","True","False","1","0","COLOR","0,0,0,0","False","1","FLOAT3","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":92,"pos":[-736,432],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.LerpOp, AmplifyShaderEditor","id":97,"pos":[-944,-960],"params":["Inherit","False","3","0","FLOAT3","0,0,0","False","1","FLOAT3","0,0,0","False","2","FLOAT","0","False","1","FLOAT3","0"]}
{"type":"AmplifyShaderEditor.ComponentMaskNode, AmplifyShaderEditor","id":95,"pos":[-768,-128],"params":["Inherit","False","True","True","True","False","1","0","COLOR","0,0,0,0","False","1","FLOAT3","0"]}
{"type":"AmplifyShaderEditor.CommentaryNode, AmplifyShaderEditor","id":10,"pos":[464,-48],"params":["Inherit","False","1252","163.3674","Ge Lush was here! <3","5","15","14","13","12","11","Ge Lush was here! <3","0.4902092,0.3301886,1,1","0","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":99,"pos":[-528,288],"params":["Inherit","True","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":120,"pos":[-512,-128],"params":["Inherit","False","2","2","0","FLOAT3","0,0,0","False","1","FLOAT3","0,0,0","False","1","FLOAT3","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":112,"pos":[-640,0],"params":["Inherit","False","Property","_Emissive_Intensity","Emissive_Intensity","35","0","Create","True","0","0","0","False","0","False","Object","-1","","1","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":11,"pos":[512,0],"params":["Inherit","False","Property","_Cull","Cull","36","0","Create","True","0","0","0","True","3","Space(33)","Header(AR)","Space(13)","False","Object","-1","","2","2","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":12,"pos":[768,0],"params":["Inherit","False","Property","_Src","Src","37","0","Create","True","0","0","0","True","0","False","Object","-1","","5","5","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":13,"pos":[1024,0],"params":["Inherit","False","Property","_Dst","Dst","38","0","Create","True","0","0","0","True","0","False","Object","-1","","10","10","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":14,"pos":[1280,0],"params":["Inherit","False","Property","_ZWrite","ZWrite","39","0","Create","True","0","0","0","True","0","False","Object","-1","","0","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":15,"pos":[1536,0],"params":["Inherit","False","Property","_ZTest","ZTest","40","0","Create","True","0","0","0","True","0","False","Object","-1","","2","2","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":100,"pos":[-6864,-320],"params":["Inherit","False","Property","_Mask_Scale","Mask_Scale","7","0","Create","True","0","0","0","False","0","False","Object","-1","","1,1","1,1","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":101,"pos":[-5952,-256],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":103,"pos":[-6672,-224],"params":["Inherit","False","0","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.PannerNode, AmplifyShaderEditor","id":104,"pos":[-6320,-224],"params":["Inherit","False","3","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","1","FLOAT","1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":105,"pos":[-6128,-384],"params":["Inherit","False","34","Distortion","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":107,"pos":[-6544,-80],"params":["Inherit","False","Property","_Mask_Speed","Mask_Speed","8","0","Create","True","0","0","0","False","0","False","Object","-1","","0,0","0,0","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor","id":109,"pos":[-5744,-272],"params":["Inherit","True","Property","_Mask_Texture","Mask_Texture","1","0","Create","True","0","0","0","False","0","False","","-1","2b03b59c1f786984297d70163e795d57","2b03b59c1f786984297d70163e795d57","True","0","False","white","Auto","False","Object","-1","Auto","Texture2D","False","8","0","SAMPLER2D","","False","1","FLOAT2","0,0","False","2","FLOAT","0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT","1","False","6","FLOAT","0","False","7","SAMPLERSTATE","","False","6","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4","FLOAT3","5"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":98,"pos":[-384,0],"params":["Inherit","False","2","2","0","FLOAT3","0,0,0","False","1","FLOAT","0","False","1","FLOAT3","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":123,"pos":[-255.7173,287.5169],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.StandardSurfaceOutputNode, AmplifyShaderEditor","id":131,"pos":[0,0],"params":["Float","False","True","-1","3","AmplifyShaderEditor.MaterialInspector","0","0","Unlit","Vefects/SH_Vefects_VFX_Fresnel_Newest_BIRP","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","Back","0","True","_ZWrite","0","True","_ZTest","False","0","False","","0","False","","False","0","0","False","","0","Custom","0.5","True","False","0","True","Transparent","","Transparent","All","14","all","True","True","True","True","0","False","","False","0","False","","255","False","","255","False","","0","False","","0","False","","0","False","","0","False","","0","False","","0","False","","0","False","","0","False","","False","2","15","10","25","False","0.5","False","1","5","True","_Src","10","True","_Dst","0","0","False","","0","False","","0","False","","0","False","","0","False","0","0,0,0,0","VertexOffset","True","False","Cylindrical","False","True","Relative","0","","0","-1","-1","-1","0","False","0","0","True","_Cull","-1","0","False","","0","0","0","False","0.1","False","","0","False","","False","16","0","FLOAT3","0,0,0","False","1","FLOAT3","0,0,0","False","2","FLOAT3","0,0,0","False","3","FLOAT","0","False","4","FLOAT","0","False","6","FLOAT3","0,0,0","False","7","FLOAT3","0,0,0","False","8","FLOAT","0","False","9","FLOAT","0","False","10","FLOAT","0","False","13","FLOAT3","0,0,0","False","11","FLOAT3","0,0,0","False","12","FLOAT3","0,0,0","False","16","FLOAT4","0,0,0,0","False","14","FLOAT4","0,0,0,0","False","15","FLOAT3","0,0,0","False","0"]}
{"wire":[36,0,33,0]}
{"wire":[36,1,31,0]}
{"wire":[39,0,32,0]}
{"wire":[40,0,36,0]}
{"wire":[40,2,39,0]}
{"wire":[40,1,38,0]}
{"wire":[43,0,35,0]}
{"wire":[43,1,37,0]}
{"wire":[46,0,41,0]}
{"wire":[49,0,42,0]}
{"wire":[44,0,43,0]}
{"wire":[44,1,40,0]}
{"wire":[52,0,46,0]}
{"wire":[52,2,48,0]}
{"wire":[52,1,45,0]}
{"wire":[54,0,49,0]}
{"wire":[54,2,47,0]}
{"wire":[54,1,50,0]}
{"wire":[53,1,44,0]}
{"wire":[58,0,56,0]}
{"wire":[58,1,52,0]}
{"wire":[59,0,55,0]}
{"wire":[59,1,54,0]}
{"wire":[19,0,16,0]}
{"wire":[19,1,17,0]}
{"wire":[60,0,53,1]}
{"wire":[60,1,51,0]}
{"wire":[63,1,59,0]}
{"wire":[64,1,58,0]}
{"wire":[21,0,19,0]}
{"wire":[65,0,63,1]}
{"wire":[65,1,64,1]}
{"wire":[62,0,60,0]}
{"wire":[62,1,57,0]}
{"wire":[22,0,20,0]}
{"wire":[126,0,65,0]}
{"wire":[66,0,62,0]}
{"wire":[25,0,22,0]}
{"wire":[25,2,23,0]}
{"wire":[25,1,24,0]}
{"wire":[73,0,66,0]}
{"wire":[73,1,126,0]}
{"wire":[26,1,25,0]}
{"wire":[129,0,73,0]}
{"wire":[28,0,26,1]}
{"wire":[28,1,27,0]}
{"wire":[67,0,61,0]}
{"wire":[74,0,129,0]}
{"wire":[74,1,68,0]}
{"wire":[30,0,28,0]}
{"wire":[30,1,29,0]}
{"wire":[75,1,71,3]}
{"wire":[75,2,70,0]}
{"wire":[75,3,69,0]}
{"wire":[72,0,67,0]}
{"wire":[127,0,74,0]}
{"wire":[34,0,30,0]}
{"wire":[78,0,75,0]}
{"wire":[78,1,72,0]}
{"wire":[79,0,127,0]}
{"wire":[79,1,76,0]}
{"wire":[117,0,114,0]}
{"wire":[124,0,78,0]}
{"wire":[128,0,79,0]}
{"wire":[106,0,117,0]}
{"wire":[106,2,118,0]}
{"wire":[82,0,124,0]}
{"wire":[82,1,128,0]}
{"wire":[119,0,108,0]}
{"wire":[119,1,106,0]}
{"wire":[86,0,81,4]}
{"wire":[86,1,80,0]}
{"wire":[125,0,82,0]}
{"wire":[111,1,119,0]}
{"wire":[88,0,125,0]}
{"wire":[88,1,86,0]}
{"wire":[110,0,111,1]}
{"wire":[110,1,93,0]}
{"wire":[122,0,88,0]}
{"wire":[85,0,83,0]}
{"wire":[113,0,110,0]}
{"wire":[113,1,94,0]}
{"wire":[89,0,122,0]}
{"wire":[89,1,85,0]}
{"wire":[96,0,113,0]}
{"wire":[102,0,115,0]}
{"wire":[116,0,121,0]}
{"wire":[92,0,89,0]}
{"wire":[97,0,116,0]}
{"wire":[97,1,102,0]}
{"wire":[97,2,96,0]}
{"wire":[95,0,90,0]}
{"wire":[99,0,90,4]}
{"wire":[99,1,92,0]}
{"wire":[120,0,97,0]}
{"wire":[120,1,95,0]}
{"wire":[101,0,105,0]}
{"wire":[101,1,104,0]}
{"wire":[103,0,100,0]}
{"wire":[104,0,103,0]}
{"wire":[104,2,107,0]}
{"wire":[109,1,101,0]}
{"wire":[98,0,120,0]}
{"wire":[98,1,112,0]}
{"wire":[123,0,99,0]}
{"wire":[131,2,98,0]}
{"wire":[131,9,123,0]}
ASEEND*/
//CHKSM=71E955152CEF8ED3E10943174744CFD3098529F5