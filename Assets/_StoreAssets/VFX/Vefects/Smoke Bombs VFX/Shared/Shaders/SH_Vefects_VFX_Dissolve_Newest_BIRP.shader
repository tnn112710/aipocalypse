// Made with Amplify Shader Editor v1.9.9.12
// Available at the Unity Asset Store - http://u3d.as/y3X 
Shader "Vefects/SH_Vefects_VFX_Dissolve_Newest_BIRP"
{
	Properties
	{
		_IsAdd( "Is Add", Float ) = 0
		_Color( "Color", Color ) = ( 1, 1, 1, 0 )
		_Emissive( "Emissive", Float ) = 1
		_GlobalSpeed( "Global Speed", Float ) = 1
		_Dissolve( "Dissolve", Float ) = 0
		_OpacityBoost( "Opacity Boost", Float ) = 5
		_DepthFade( "Depth Fade", Float ) = 1
		[Space(33)][Header(Noise 01)][Space(13)] _Noise01Texture( "Noise 01 Texture", 2D ) = "white" {}
		_Noise01UVScale( "Noise 01 UV Scale", Vector ) = ( 0.8, 0.8, 0, 0 )
		_Noise01PanSpeed( "Noise 01 Pan Speed", Vector ) = ( 0.5, 0.5, 0, 0 )
		[Space(33)][Header(Noise 02)][Space(13)] _Noise02Texture( "Noise 02 Texture", 2D ) = "white" {}
		_Noise02UVScale( "Noise 02 UV Scale", Vector ) = ( 1, 1, 0, 0 )
		_Noise02PanSpeed( "Noise 02 Pan Speed", Vector ) = ( -0.2, 0.4, 0, 0 )
		_NoisesPower( "Noises Power", Float ) = 1
		_NoisesMultiply( "Noises Multiply", Float ) = 1
		[Space(33)][Header(Mask)][Space(13)] _MaskTexture( "Mask Texture", 2D ) = "white" {}
		_MaskUVScale( "Mask UV Scale", Vector ) = ( 1, 1, 0, 0 )
		_MaskUVOffset( "Mask UV Offset", Vector ) = ( 0, 0, 0, 0 )
		_MasksSpeed( "Masks Speed", Float ) = 0
		_MaskPower( "Mask Power", Float ) = 1
		_MaskMultiply( "Mask Multiply", Float ) = 1
		_MaskDistortion( "Mask Distortion", Float ) = 0
		[Space(33)][Header(Mask Move)][Space(13)] _MaskMoveTexture( "Mask Move Texture", 2D ) = "white" {}
		_MaskMoveUVScale( "Mask Move UV Scale", Vector ) = ( 1, 1, 0, 0 )
		_MaskMovePower( "Mask Move Power", Float ) = 1
		_MaskMoveMultiply( "Mask Move Multiply", Float ) = 1
		[Space(33)][Header(Noise Distortion)][Space(13)] _DistortionTexture( "Distortion Texture", 2D ) = "white" {}
		_DistortionUVScale( "Distortion UV Scale", Vector ) = ( 1, 1, 0, 0 )
		_DistortionPanSpeed( "Distortion Pan Speed", Vector ) = ( 0.2, 0.25, 0, 0 )
		_DistortionMultiply( "Distortion Multiply", Float ) = 1
		_IsFresnel( "Is Fresnel", Float ) = 0
		_IsFresnelInverted( "Is Fresnel Inverted", Float ) = 0
		_FresnelScale( "Fresnel Scale", Float ) = 1
		_FresnelPower( "Fresnel Power", Float ) = 1
		[Space(33)][Header(AR)][Space(13)] _Cull( "Cull", Float ) = 2
		_Src( "Src", Float ) = 5
		_Dst( "Dst", Float ) = 10
		_ZWrite( "ZWrite", Float ) = 0
		_ZTest( "ZTest", Float ) = 2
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
			float4 vertexColor : COLOR;
			float3 worldPos;
			float3 worldNormal;
			float2 uv_texcoord;
			float4 uv2_texcoord2;
			float4 screenPos;
		};

		uniform float _Cull;
		uniform float _Src;
		uniform float _Dst;
		uniform float _ZWrite;
		uniform float _ZTest;
		uniform float4 _Color;
		uniform float _FresnelScale;
		uniform float _FresnelPower;
		uniform float _IsFresnelInverted;
		uniform float _IsFresnel;
		uniform sampler2D _MaskTexture;
		uniform sampler2D _DistortionTexture;
		uniform float _GlobalSpeed;
		uniform float2 _DistortionPanSpeed;
		uniform float2 _DistortionUVScale;
		uniform float _DistortionMultiply;
		uniform float _MaskDistortion;
		uniform float _MasksSpeed;
		uniform float2 _MaskUVScale;
		uniform float2 _MaskUVOffset;
		uniform float _MaskPower;
		uniform float _MaskMultiply;
		uniform sampler2D _MaskMoveTexture;
		uniform float2 _MaskMoveUVScale;
		uniform float _MaskMovePower;
		uniform float _MaskMoveMultiply;
		uniform sampler2D _Noise01Texture;
		uniform float2 _Noise01PanSpeed;
		uniform float2 _Noise01UVScale;
		uniform sampler2D _Noise02Texture;
		uniform float2 _Noise02PanSpeed;
		uniform float2 _Noise02UVScale;
		uniform float _NoisesPower;
		uniform float _NoisesMultiply;
		uniform float _OpacityBoost;
		uniform float _Dissolve;
		UNITY_DECLARE_DEPTH_TEXTURE( _CameraDepthTexture );
		uniform float4 _CameraDepthTexture_TexelSize;
		uniform float _DepthFade;
		uniform float _IsAdd;
		uniform float _Emissive;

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
			float fresnelNdotV134 = dot( ase_normalWS, ase_viewDirWS );
			float fresnelNode134 = ( 0.0 + _FresnelScale * pow( max( 1.0 - fresnelNdotV134 , 0.0001 ), _FresnelPower ) );
			float temp_output_137_0 = saturate( fresnelNode134 );
			float lerpResult144 = lerp( temp_output_137_0 , ( 1.0 - temp_output_137_0 ) , _IsFresnelInverted);
			float lerpResult138 = lerp( 1.0 , lerpResult144 , _IsFresnel);
			float global_speed22 = ( _GlobalSpeed * _Time.y );
			float2 uv_TexCoord23 = i.uv_texcoord * _DistortionUVScale;
			float2 panner26 = ( global_speed22 * _DistortionPanSpeed + uv_TexCoord23);
			float Distortion36 = ( ( tex2D( _DistortionTexture, panner26 ).g * 0.1 ) * _DistortionMultiply );
			float2 appendResult44 = (float2(_MasksSpeed , 0.0));
			float2 uv_TexCoord47 = i.uv_texcoord * _MaskUVScale + _MaskUVOffset;
			float2 panner56 = ( global_speed22 * appendResult44 + uv_TexCoord47);
			float2 uv_TexCoord59 = i.uv_texcoord * _MaskMoveUVScale;
			float2 appendResult57 = (float2(i.uv2_texcoord2.z , i.uv2_texcoord2.w));
			float4 tex2DNode68 = tex2D( _MaskMoveTexture, ( uv_TexCoord59 + appendResult57 ) );
			float temp_output_83_0 = ( saturate( ( saturate( pow( tex2D( _MaskTexture, ( ( Distortion36 * _MaskDistortion ) + panner56 ) ).g , _MaskPower ) ) * _MaskMultiply ) ) * saturate( ( pow( tex2DNode68.g , _MaskMovePower ) * _MaskMoveMultiply ) ) );
			float2 uv_TexCoord40 = i.uv_texcoord * _Noise01UVScale;
			float2 panner48 = ( global_speed22 * _Noise01PanSpeed + uv_TexCoord40);
			float2 uv_TexCoord38 = i.uv_texcoord * _Noise02UVScale;
			float2 panner54 = ( global_speed22 * _Noise02PanSpeed + uv_TexCoord38);
			float temp_output_65_0 = ( tex2D( _Noise01Texture, ( Distortion36 + panner48 ) ).g * tex2D( _Noise02Texture, ( Distortion36 + panner54 ) ).g );
			float noise84 = saturate( ( saturate( pow( saturate( temp_output_65_0 ) , _NoisesPower ) ) * _NoisesMultiply ) );
			float temp_output_87_0 = ( saturate( temp_output_83_0 ) * noise84 );
			float4 ase_positionSS = float4( i.screenPos.xyz , i.screenPos.w + 1e-7 );
			float4 ase_positionSSNorm = ase_positionSS / ase_positionSS.w;
			ase_positionSSNorm.z = ( UNITY_NEAR_CLIP_VALUE >= 0 ) ? ase_positionSSNorm.z : ase_positionSSNorm.z * 0.5 + 0.5;
			float screenDepth94 = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE( _CameraDepthTexture, ase_positionSSNorm.xy ));
			float distanceDepth94 = saturate( ( screenDepth94 - LinearEyeDepth( ase_positionSSNorm.z ) ) / ( _DepthFade ) );
			float temp_output_120_0 = saturate( ( ( saturate( ( temp_output_87_0 * _OpacityBoost ) ) - ( i.uv2_texcoord2.x + _Dissolve ) ) * distanceDepth94 ) );
			float temp_output_121_0 = saturate( ( i.vertexColor.a * ( lerpResult138 * temp_output_120_0 ) ) );
			float4 lerpResult131 = lerp( i.vertexColor , float4( ( ( (_Color).rgb * (i.vertexColor).rgb ) * temp_output_121_0 ) , 0.0 ) , _IsAdd);
			o.Emission = ( lerpResult131 * _Emissive ).rgb;
			o.Alpha = temp_output_121_0;
		}

		ENDCG
	}
	Fallback Off
	CustomEditor "AmplifyShaderEditor.MaterialInspector"
}
/*ASEBEGIN
Version=19912
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":19,"pos":[-7552,384],"params":["Inherit","False","Property","_GlobalSpeed","Global Speed","5","0","Create","True","0","0","0","False","0","False","Object","-1","","1","1","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleTimeNode, AmplifyShaderEditor","id":18,"pos":[-7552,512],"params":["Inherit","False","1","0","FLOAT","1","False","5","FLOAT","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.CommentaryNode, AmplifyShaderEditor","id":16,"pos":[-5216,-1152],"params":["Inherit","False","2184.752","611.1584","DISTORTION","11","36","31","30","29","28","27","26","25","24","23","21","","0,0,0,1","0","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":20,"pos":[-7296,384],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":22,"pos":[-7040,384],"params":["Inherit","False","global_speed","-1","True","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":21,"pos":[-5184,-1056],"params":["Inherit","False","Property","_DistortionUVScale","Distortion UV Scale","29","0","Create","True","0","0","0","False","0","False","Object","-1","","1,1","2,1","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":23,"pos":[-4928,-1072],"params":["Inherit","False","0","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":24,"pos":[-4832,-768],"params":["Inherit","False","22","global_speed","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":25,"pos":[-4960,-912],"params":["Inherit","False","Property","_DistortionPanSpeed","Distortion Pan Speed","30","0","Create","True","0","0","0","False","0","False","Object","-1","","0.2,0.25","0,0","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.PannerNode, AmplifyShaderEditor","id":26,"pos":[-4672,-1072],"params":["Inherit","False","3","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","1","FLOAT","1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.CommentaryNode, AmplifyShaderEditor","id":17,"pos":[-8368,-1184],"params":["Inherit","False","2458.886","1220.625","NOISE","28","84","80","77","75","71","69","65","62","61","60","58","54","51","48","46","43","42","41","40","39","38","33","32","146","147","148","149","150","","0,0,0,1","0","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":28,"pos":[-4208,-944],"params":["Inherit","False","Constant","_Float0","Float 0","8","0","Create","True","0","0","0","False","0","False","Object","-1","","0.1","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor","id":27,"pos":[-4496,-1104],"params":["Inherit","True","Property","_DistortionTexture","Distortion Texture","28","0","Create","True","0","0","0","False","3","Space(33)","Header(Noise Distortion)","Space(13)","False","","-1","02b0d0a96eedb3d4fa5664350b35ba23","02b0d0a96eedb3d4fa5664350b35ba23","True","0","False","white","Auto","False","Object","-1","Auto","Texture2D","False","8","0","SAMPLER2D","","False","1","FLOAT2","0,0","False","2","FLOAT","0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT","1","False","6","FLOAT","0","False","7","SAMPLERSTATE","","False","6","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4","FLOAT3","5"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":29,"pos":[-4064,-1072],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0.1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":30,"pos":[-4000,-944],"params":["Inherit","False","Property","_DistortionMultiply","Distortion Multiply","31","0","Create","True","0","0","0","False","0","False","Object","-1","","1","1.5","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":33,"pos":[-8304,-1040],"params":["Inherit","False","Property","_Noise01UVScale","Noise 01 UV Scale","10","0","Create","True","0","0","0","False","0","False","Object","-1","","0.8,0.8","2,1","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":32,"pos":[-8160,-400],"params":["Inherit","False","Property","_Noise02UVScale","Noise 02 UV Scale","13","0","Create","True","0","0","0","False","0","False","Object","-1","","1,1","1,1","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":31,"pos":[-3824,-1072],"params":["Inherit","True","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":38,"pos":[-7936,-416],"params":["Inherit","False","0","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":40,"pos":[-8096,-1056],"params":["Inherit","False","0","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":41,"pos":[-7856,-80],"params":["Inherit","False","22","global_speed","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":42,"pos":[-8080,-688],"params":["Inherit","False","22","global_speed","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":43,"pos":[-7904,-240],"params":["Inherit","False","Property","_Noise02PanSpeed","Noise 02 Pan Speed","14","0","Create","True","0","0","0","False","0","False","Object","-1","","-0.2,0.4","0,0","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":39,"pos":[-8080,-864],"params":["Inherit","False","Property","_Noise01PanSpeed","Noise 01 Pan Speed","11","0","Create","True","0","0","0","False","0","False","Object","-1","","0.5,0.5","0.5,0.5","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":36,"pos":[-3584,-1072],"params":["Inherit","False","Distortion","-1","True","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":37,"pos":[-5824,-336],"params":["Inherit","False","Property","_MaskUVScale","Mask UV Scale","18","0","Create","True","0","0","0","False","0","False","Object","-1","","1,1","1,1","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":34,"pos":[-5808,-160],"params":["Inherit","False","Property","_MaskUVOffset","Mask UV Offset","19","0","Create","True","0","0","0","False","0","False","Object","-1","","0,0","0,0","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.PannerNode, AmplifyShaderEditor","id":48,"pos":[-7856,-1008],"params":["Inherit","False","3","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","1","FLOAT","1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":51,"pos":[-7568,-1136],"params":["Inherit","False","36","Distortion","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.PannerNode, AmplifyShaderEditor","id":54,"pos":[-7680,-416],"params":["Inherit","False","3","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","1","FLOAT","1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":46,"pos":[-7664,-512],"params":["Inherit","False","36","Distortion","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":35,"pos":[-5568,-128],"params":["Inherit","False","Property","_MasksSpeed","Masks Speed","20","0","Create","True","0","0","0","False","0","False","Object","-1","","0","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":47,"pos":[-5584,-272],"params":["Inherit","False","0","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0.28,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":49,"pos":[-5264,-512],"params":["Inherit","False","36","Distortion","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":45,"pos":[-5296,-384],"params":["Inherit","False","Property","_MaskDistortion","Mask Distortion","23","0","Create","True","0","0","0","False","0","False","Object","-1","","0","3.65","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":53,"pos":[-5248,48],"params":["Inherit","False","22","global_speed","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.DynamicAppendNode, AmplifyShaderEditor","id":44,"pos":[-5392,-112],"params":["Inherit","False","FLOAT2","4","0","FLOAT","0","False","1","FLOAT","0","False","2","FLOAT","0","False","3","FLOAT","0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":58,"pos":[-7360,-1040],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":60,"pos":[-7472,-448],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":55,"pos":[-5056,-416],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.PannerNode, AmplifyShaderEditor","id":56,"pos":[-5200,-272],"params":["Inherit","False","3","0","FLOAT2","0,0","False","2","FLOAT2","0,0","False","1","FLOAT","1","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.TexCoordVertexDataNode, AmplifyShaderEditor","id":50,"pos":[-5280,624],"params":["Inherit","False","1","4","0","5","FLOAT4","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor","id":61,"pos":[-7248,-480],"params":["Inherit","True","Property","_Noise02Texture","Noise 02 Texture","12","0","Create","True","0","0","0","False","3","Space(33)","Header(Noise 02)","Space(13)","False","","-1","2f822f6dfbe26f44eadb94a1b925409d","2f822f6dfbe26f44eadb94a1b925409d","True","0","False","white","Auto","False","Object","-1","Auto","Texture2D","False","8","0","SAMPLER2D","","False","1","FLOAT2","0,0","False","2","FLOAT","0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT","1","False","6","FLOAT","0","False","7","SAMPLERSTATE","","False","6","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4","FLOAT3","5"]}
{"type":"AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor","id":62,"pos":[-7216,-864],"params":["Inherit","True","Property","_Noise01Texture","Noise 01 Texture","9","0","Create","True","0","0","0","False","3","Space(33)","Header(Noise 01)","Space(13)","False","","-1","301564cad965bbb4da5072b5cf9406cb","301564cad965bbb4da5072b5cf9406cb","True","0","False","white","Auto","False","Object","-1","Auto","Texture2D","False","8","0","SAMPLER2D","","False","1","FLOAT2","0,0","False","2","FLOAT","0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT","1","False","6","FLOAT","0","False","7","SAMPLERSTATE","","False","6","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4","FLOAT3","5"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":52,"pos":[-5520,272],"params":["Inherit","False","Property","_MaskMoveUVScale","Mask Move UV Scale","25","0","Create","True","0","0","0","False","0","False","Object","-1","","1,1","1,1","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":64,"pos":[-4944,-288],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.DynamicAppendNode, AmplifyShaderEditor","id":57,"pos":[-5056,688],"params":["Inherit","False","FLOAT2","4","0","FLOAT","0","False","1","FLOAT","0","False","2","FLOAT","0","False","3","FLOAT","0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":59,"pos":[-5264,256],"params":["Inherit","False","0","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":65,"pos":[-6912,-768],"params":["Inherit","True","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":63,"pos":[-4944,272],"params":["Inherit","False","2","2","0","FLOAT2","0,0","False","1","FLOAT2","0,0","False","1","FLOAT2","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":69,"pos":[-6864,-432],"params":["Inherit","False","Property","_NoisesPower","Noises Power","15","0","Create","True","0","0","0","False","0","False","Object","-1","","1","1","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":150,"pos":[-6864,-848],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor","id":70,"pos":[-4736,-288],"params":["Inherit","True","Property","_MaskTexture","Mask Texture","17","0","Create","True","0","0","0","False","3","Space(33)","Header(Mask)","Space(13)","False","","-1","None","None","True","0","False","white","Auto","False","Object","-1","Auto","Texture2D","False","8","0","SAMPLER2D","","False","1","FLOAT2","0,0","False","2","FLOAT","0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT","1","False","6","FLOAT","0","False","7","SAMPLERSTATE","","False","6","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4","FLOAT3","5"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":66,"pos":[-4544,-64],"params":["Inherit","False","Property","_MaskPower","Mask Power","21","0","Create","True","0","0","0","False","0","False","Object","-1","","1","1","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.PowerNode, AmplifyShaderEditor","id":126,"pos":[-4368,-384],"params":["Inherit","False","False","2","0","FLOAT","0","False","1","FLOAT","1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.PowerNode, AmplifyShaderEditor","id":146,"pos":[-6912,-1024],"params":["Inherit","False","False","2","0","FLOAT","0","False","1","FLOAT","1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor","id":68,"pos":[-4800,240],"params":["Inherit","True","Property","_MaskMoveTexture","Mask Move Texture","24","0","Create","True","0","0","0","False","3","Space(33)","Header(Mask Move)","Space(13)","False","","-1","None","None","True","0","False","white","Auto","False","Object","-1","Auto","Texture2D","False","8","0","SAMPLER2D","","False","1","FLOAT2","0,0","False","2","FLOAT","0","False","3","FLOAT2","0,0","False","4","FLOAT2","0,0","False","5","FLOAT","1","False","6","FLOAT","0","False","7","SAMPLERSTATE","","False","6","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4","FLOAT3","5"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":67,"pos":[-4592,496],"params":["Inherit","False","Property","_MaskMovePower","Mask Move Power","26","0","Create","True","0","0","0","False","0","False","Object","-1","","1","1","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":130,"pos":[-4181.181,-375.602],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.PowerNode, AmplifyShaderEditor","id":125,"pos":[-4389.101,183.8754],"params":["Inherit","False","False","2","0","FLOAT","0","False","1","FLOAT","1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":71,"pos":[-6640,-416],"params":["Inherit","False","Property","_NoisesMultiply","Noises Multiply","16","0","Create","True","0","0","0","False","0","False","Object","-1","","1","1","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":147,"pos":[-6784,-1024],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":74,"pos":[-4352,-48],"params":["Inherit","False","Property","_MaskMultiply","Mask Multiply","22","0","Create","True","0","0","0","False","0","False","Object","-1","","1","1","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":76,"pos":[-4304,544],"params":["Inherit","False","Property","_MaskMoveMultiply","Mask Move Multiply","27","0","Create","True","0","0","0","False","0","False","Object","-1","","1","1","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":78,"pos":[-4176,-272],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":79,"pos":[-4128,304],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":148,"pos":[-6528,-1024],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":82,"pos":[-3952,-256],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":81,"pos":[-3952,320],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":149,"pos":[-6272,-1024],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RegisterLocalVarNode, AmplifyShaderEditor","id":84,"pos":[-6144,-656],"params":["Inherit","False","noise","-1","True","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":83,"pos":[-3728,272],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.GetLocalVarNode, AmplifyShaderEditor","id":86,"pos":[-3456,432],"params":["Inherit","False","84","noise","1","0","OBJECT","","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":124,"pos":[-3518.101,184.8754],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":87,"pos":[-3248,272],"params":["Inherit","True","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.WireNode, AmplifyShaderEditor","id":89,"pos":[-3056,800],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":88,"pos":[-3104,944],"params":["Inherit","False","Property","_OpacityBoost","Opacity Boost","7","0","Create","True","0","0","0","False","0","False","Object","-1","","5","1","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":135,"pos":[-640,768],"params":["Inherit","False","Property","_FresnelScale","Fresnel Scale","34","0","Create","True","0","0","0","False","0","False","Object","-1","","1","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":136,"pos":[-640,896],"params":["Inherit","False","Property","_FresnelPower","Fresnel Power","35","0","Create","True","0","0","0","False","0","False","Object","-1","","1","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":92,"pos":[-2624,1248],"params":["Inherit","False","Property","_Dissolve","Dissolve","6","0","Create","True","0","0","0","False","0","False","Object","-1","","0","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.TexCoordVertexDataNode, AmplifyShaderEditor","id":93,"pos":[-2688,1056],"params":["Inherit","False","1","4","0","5","FLOAT4","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":90,"pos":[-2864,752],"params":["Inherit","True","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.FresnelNode, AmplifyShaderEditor","id":134,"pos":[-384,768],"params":["Inherit","False","Standard","WorldNormal","ViewDir","True","True","5","0","FLOAT3","0,0,1","False","4","FLOAT3","0,0,0","False","1","FLOAT","0","False","2","FLOAT","1","False","3","FLOAT","5","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":96,"pos":[-2464,1072],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":95,"pos":[-2592,768],"params":["Inherit","True","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":91,"pos":[-1664,1280],"params":["Inherit","False","Property","_DepthFade","Depth Fade","8","0","Create","True","0","0","0","False","0","False","Object","-1","","1","1","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":137,"pos":[-160,768],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleSubtractOpNode, AmplifyShaderEditor","id":98,"pos":[-2272,976],"params":["Inherit","True","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.OneMinusNode, AmplifyShaderEditor","id":142,"pos":[-128,896],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":143,"pos":[128,1024],"params":["Inherit","False","Property","_IsFresnelInverted","Is Fresnel Inverted","33","0","Create","True","0","0","0","False","0","False","Object","-1","","0","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.DepthFade, AmplifyShaderEditor","id":94,"pos":[-1664,1152],"params":["Inherit","False","True","True","False","2","1","FLOAT3","0,0,0","False","0","FLOAT","1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":139,"pos":[384,640],"params":["Inherit","False","Constant","_Float1","Float 1","38","0","Create","True","0","0","0","False","0","False","Object","-1","","1","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":140,"pos":[384,896],"params":["Inherit","False","Property","_IsFresnel","Is Fresnel","32","0","Create","True","0","0","0","False","0","False","Object","-1","","0","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.LerpOp, AmplifyShaderEditor","id":144,"pos":[128,896],"params":["Inherit","False","3","0","FLOAT","0","False","1","FLOAT","0","False","2","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":105,"pos":[-1664,1024],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.LerpOp, AmplifyShaderEditor","id":138,"pos":[384,768],"params":["Inherit","False","3","0","FLOAT","0","False","1","FLOAT","0","False","2","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":120,"pos":[-1280,1024],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.WireNode, AmplifyShaderEditor","id":107,"pos":[-1792,208],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":141,"pos":[-672.3269,596.7025],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.ColorNode, AmplifyShaderEditor","id":114,"pos":[-1808,-400],"params":["Inherit","False","Property","_Color","Color","3","0","Create","True","0","0","0","False","0","False","Object","-1","","1,1,1,0","1,1,1,0","True","True","0","6","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4","FLOAT3","5"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":111,"pos":[-512,192],"params":["Inherit","True","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.ComponentMaskNode, AmplifyShaderEditor","id":115,"pos":[-1552,-400],"params":["Inherit","False","True","True","True","False","1","0","COLOR","0,0,0,0","False","1","FLOAT3","0"]}
{"type":"AmplifyShaderEditor.ComponentMaskNode, AmplifyShaderEditor","id":119,"pos":[-1616,-176],"params":["Inherit","False","True","True","True","False","1","0","COLOR","0,0,0,0","False","1","FLOAT3","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":112,"pos":[-1344,-176],"params":["Inherit","False","2","2","0","FLOAT3","0,0,0","False","1","FLOAT3","0,0,0","False","1","FLOAT3","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":121,"pos":[-272,192],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.VertexColorNode, AmplifyShaderEditor","id":103,"pos":[-1920,-160],"params":["Inherit","False","0","5","COLOR","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":132,"pos":[-768,-384],"params":["Inherit","False","Property","_IsAdd","Is Add","1","0","Create","True","0","0","0","False","0","False","Object","-1","","0","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":118,"pos":[-1536,0],"params":["Inherit","True","2","2","0","FLOAT3","0,0,0","False","1","FLOAT","0","False","1","FLOAT3","0"]}
{"type":"AmplifyShaderEditor.CommentaryNode, AmplifyShaderEditor","id":10,"pos":[464,-48],"params":["Inherit","False","1252","163.3674","Ge Lush was here! <3","5","15","14","13","12","11","Ge Lush was here! <3","0.4902092,0.3301886,1,1","0","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":116,"pos":[-960,160],"params":["Inherit","False","Property","_Emissive","Emissive","4","0","Create","True","0","0","0","False","0","False","Object","-1","","1","40","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.LerpOp, AmplifyShaderEditor","id":131,"pos":[-768,-288],"params":["Inherit","False","3","0","COLOR","0,0,0,0","False","1","COLOR","0,0,0,0","False","2","FLOAT","0","False","1","COLOR","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":128,"pos":[-1536,480],"params":["Inherit","True","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor","id":97,"pos":[-1184,2000],"params":["Inherit","False","3","-1","2","3","2","SAMPLER2D","","False","0","FLOAT2","1,1","False","1","FLOAT2","0,0","False","5","FLOAT2","0","FLOAT","1","FLOAT","2","FLOAT","3","FLOAT","4"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":100,"pos":[-1184,1840],"params":["Inherit","False","Property","_CameraOffset","Camera Offset","2","0","Create","True","0","0","0","False","0","False","Object","-1","","0","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.WorldPosInputsNode, AmplifyShaderEditor","id":101,"pos":[-1200,1360],"params":["Inherit","False","0","4","FLOAT3","0","FLOAT","1","FLOAT","2","FLOAT","3"]}
{"type":"AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor","id":102,"pos":[-912,1920],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.WorldSpaceCameraPos, AmplifyShaderEditor","id":104,"pos":[-1216,1600],"params":["Inherit","False","0","4","FLOAT3","0","FLOAT","1","FLOAT","2","FLOAT","3"]}
{"type":"AmplifyShaderEditor.SimpleSubtractOpNode, AmplifyShaderEditor","id":108,"pos":[-928,1504],"params":["Inherit","False","2","0","FLOAT3","0,0,0","False","1","FLOAT3","0,0,0","False","1","FLOAT3","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":109,"pos":[-720,1920],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0.01","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":77,"pos":[-6480,-656],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":127,"pos":[-2896,480],"params":["Inherit","True","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":129,"pos":[-1248,496],"params":["Inherit","True","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":73,"pos":[-4384,272],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":11,"pos":[512,0],"params":["Inherit","False","Property","_Cull","Cull","36","0","Create","True","0","0","0","True","3","Space(33)","Header(AR)","Space(13)","False","Object","-1","","2","2","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":12,"pos":[768,0],"params":["Inherit","False","Property","_Src","Src","37","0","Create","True","0","0","0","True","0","False","Object","-1","","5","5","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":13,"pos":[1024,0],"params":["Inherit","False","Property","_Dst","Dst","38","0","Create","True","0","0","0","True","0","False","Object","-1","","10","10","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":14,"pos":[1280,0],"params":["Inherit","False","Property","_ZWrite","ZWrite","39","0","Create","True","0","0","0","True","0","False","Object","-1","","0","0","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor","id":15,"pos":[1536,0],"params":["Inherit","False","Property","_ZTest","ZTest","40","0","Create","True","0","0","0","True","0","False","Object","-1","","2","2","0","0","0","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":110,"pos":[-768,0],"params":["Inherit","False","2","2","0","COLOR","0,0,0,0","False","1","FLOAT","0","False","1","COLOR","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":117,"pos":[-592,1504],"params":["Inherit","False","2","2","0","FLOAT3","0,0,0","False","1","FLOAT","0","False","1","FLOAT3","0"]}
{"type":"AmplifyShaderEditor.ClampOpNode, AmplifyShaderEditor","id":85,"pos":[-3520,272],"params":["Inherit","False","3","0","FLOAT","0","False","1","FLOAT","0","False","2","FLOAT","1","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":133,"pos":[-1152,0],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.Vector2Node, AmplifyShaderEditor","id":145,"pos":[-5504,0],"params":["Inherit","False","Constant","_MaskSpeed","Mask Speed","40","0","Create","True","0","0","0","False","0","False","Object","-1","","0,0","0,0","0","3","FLOAT2","0","FLOAT","1","FLOAT","2"]}
{"type":"AmplifyShaderEditor.SaturateNode, AmplifyShaderEditor","id":80,"pos":[-6304,-656],"params":["Inherit","False","1","0","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor","id":75,"pos":[-6656,-656],"params":["Inherit","False","2","2","0","FLOAT","0","False","1","FLOAT","0","False","1","FLOAT","0"]}
{"type":"AmplifyShaderEditor.StandardSurfaceOutputNode, AmplifyShaderEditor","id":152,"pos":[0,0],"params":["Float","False","True","-1","3","AmplifyShaderEditor.MaterialInspector","0","0","Unlit","Vefects/SH_Vefects_VFX_Dissolve_Newest_BIRP","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","False","Back","0","True","_ZWrite","0","True","_ZTest","False","0","False","","0","False","","False","0","0","False","","0","Custom","0.5","True","False","0","True","Transparent","","Transparent","All","14","all","True","True","True","True","0","False","","False","0","False","","255","False","","255","False","","0","False","","0","False","","0","False","","0","False","","0","False","","0","False","","0","False","","0","False","","False","2","15","10","25","False","0.5","False","1","5","True","_Src","10","True","_Dst","0","0","False","","0","False","","0","False","","0","False","","0","False","0","0,0,0,0","VertexOffset","True","False","Cylindrical","False","True","Relative","0","","0","-1","-1","-1","0","False","0","0","True","_Cull","-1","0","False","","0","0","0","False","0.1","False","","0","False","","False","16","0","FLOAT3","0,0,0","False","1","FLOAT3","0,0,0","False","2","FLOAT3","0,0,0","False","3","FLOAT","0","False","4","FLOAT","0","False","6","FLOAT3","0,0,0","False","7","FLOAT3","0,0,0","False","8","FLOAT","0","False","9","FLOAT","0","False","10","FLOAT","0","False","13","FLOAT3","0,0,0","False","11","FLOAT3","0,0,0","False","12","FLOAT3","0,0,0","False","16","FLOAT4","0,0,0,0","False","14","FLOAT4","0,0,0,0","False","15","FLOAT3","0,0,0","False","0"]}
{"wire":[20,0,19,0]}
{"wire":[20,1,18,0]}
{"wire":[22,0,20,0]}
{"wire":[23,0,21,0]}
{"wire":[26,0,23,0]}
{"wire":[26,2,25,0]}
{"wire":[26,1,24,0]}
{"wire":[27,1,26,0]}
{"wire":[29,0,27,2]}
{"wire":[29,1,28,0]}
{"wire":[31,0,29,0]}
{"wire":[31,1,30,0]}
{"wire":[38,0,32,0]}
{"wire":[40,0,33,0]}
{"wire":[36,0,31,0]}
{"wire":[48,0,40,0]}
{"wire":[48,2,39,0]}
{"wire":[48,1,42,0]}
{"wire":[54,0,38,0]}
{"wire":[54,2,43,0]}
{"wire":[54,1,41,0]}
{"wire":[47,0,37,0]}
{"wire":[47,1,34,0]}
{"wire":[44,0,35,0]}
{"wire":[58,0,51,0]}
{"wire":[58,1,48,0]}
{"wire":[60,0,46,0]}
{"wire":[60,1,54,0]}
{"wire":[55,0,49,0]}
{"wire":[55,1,45,0]}
{"wire":[56,0,47,0]}
{"wire":[56,2,44,0]}
{"wire":[56,1,53,0]}
{"wire":[61,1,60,0]}
{"wire":[62,1,58,0]}
{"wire":[64,0,55,0]}
{"wire":[64,1,56,0]}
{"wire":[57,0,50,3]}
{"wire":[57,1,50,4]}
{"wire":[59,0,52,0]}
{"wire":[65,0,62,2]}
{"wire":[65,1,61,2]}
{"wire":[63,0,59,0]}
{"wire":[63,1,57,0]}
{"wire":[150,0,65,0]}
{"wire":[70,1,64,0]}
{"wire":[126,0,70,2]}
{"wire":[126,1,66,0]}
{"wire":[146,0,150,0]}
{"wire":[146,1,69,0]}
{"wire":[68,1,63,0]}
{"wire":[130,0,126,0]}
{"wire":[125,0,68,2]}
{"wire":[125,1,67,0]}
{"wire":[147,0,146,0]}
{"wire":[78,0,130,0]}
{"wire":[78,1,74,0]}
{"wire":[79,0,125,0]}
{"wire":[79,1,76,0]}
{"wire":[148,0,147,0]}
{"wire":[148,1,71,0]}
{"wire":[82,0,78,0]}
{"wire":[81,0,79,0]}
{"wire":[149,0,148,0]}
{"wire":[84,0,149,0]}
{"wire":[83,0,82,0]}
{"wire":[83,1,81,0]}
{"wire":[124,0,83,0]}
{"wire":[87,0,124,0]}
{"wire":[87,1,86,0]}
{"wire":[89,0,87,0]}
{"wire":[90,0,89,0]}
{"wire":[90,1,88,0]}
{"wire":[134,2,135,0]}
{"wire":[134,3,136,0]}
{"wire":[96,0,93,1]}
{"wire":[96,1,92,0]}
{"wire":[95,0,90,0]}
{"wire":[137,0,134,0]}
{"wire":[98,0,95,0]}
{"wire":[98,1,96,0]}
{"wire":[142,0,137,0]}
{"wire":[94,0,91,0]}
{"wire":[144,0,137,0]}
{"wire":[144,1,142,0]}
{"wire":[144,2,143,0]}
{"wire":[105,0,98,0]}
{"wire":[105,1,94,0]}
{"wire":[138,0,139,0]}
{"wire":[138,1,144,0]}
{"wire":[138,2,140,0]}
{"wire":[120,0,105,0]}
{"wire":[107,0,103,4]}
{"wire":[141,0,138,0]}
{"wire":[141,1,120,0]}
{"wire":[111,0,107,0]}
{"wire":[111,1,141,0]}
{"wire":[115,0,114,0]}
{"wire":[119,0,103,0]}
{"wire":[112,0,115,0]}
{"wire":[112,1,119,0]}
{"wire":[121,0,111,0]}
{"wire":[118,0,112,0]}
{"wire":[118,1,121,0]}
{"wire":[131,0,103,0]}
{"wire":[131,1,118,0]}
{"wire":[131,2,132,0]}
{"wire":[128,0,88,0]}
{"wire":[128,1,120,0]}
{"wire":[102,0,100,0]}
{"wire":[102,1,97,2]}
{"wire":[108,0,101,0]}
{"wire":[108,1,104,0]}
{"wire":[109,0,102,0]}
{"wire":[77,0,75,0]}
{"wire":[77,1,71,0]}
{"wire":[127,0,87,0]}
{"wire":[129,0,128,0]}
{"wire":[73,0,68,2]}
{"wire":[73,1,67,0]}
{"wire":[110,0,131,0]}
{"wire":[110,1,116,0]}
{"wire":[117,0,108,0]}
{"wire":[117,1,109,0]}
{"wire":[85,0,83,0]}
{"wire":[80,0,77,0]}
{"wire":[75,0,65,0]}
{"wire":[75,1,69,0]}
{"wire":[152,2,110,0]}
{"wire":[152,9,121,0]}
ASEEND*/
//CHKSM=90F109C7E53266C63E83AD36118AE698BE6E0B16