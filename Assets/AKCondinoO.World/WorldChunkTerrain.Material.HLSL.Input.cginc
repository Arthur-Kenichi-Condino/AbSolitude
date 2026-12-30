#pragma require 2darray
#include"Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include"Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include"Packages/com.unity.render-pipelines.core/ShaderLibrary/ParallaxMapping.hlsl"
UNITY_INSTANCING_BUFFER_START(InstanceProperties)
 UNITY_DEFINE_INSTANCED_PROP(float4,_Color)
UNITY_INSTANCING_BUFFER_END  (InstanceProperties)
float _columns;
TEXTURE2D_ARRAY(_albedos);
SAMPLER(sampler_albedos);
TEXTURE2D_ARRAY(_bumps);
SAMPLER(sampler_bumps);
TEXTURE2D_ARRAY(_heights);
SAMPLER(sampler_heights);
float _heightDistortion;
float _scale;
float _fadeStartDis;
float _fadeEndDis;
float _cutoff;
struct TerrainVertexInput{
 UNITY_VERTEX_INPUT_INSTANCE_ID
 float4 positionOS:POSITION;
 float3 normalOS:NORMAL;
 float4 materialTileCoords01:TEXCOORD0;
 float4 materialTileCoords23:TEXCOORD1;
 float4 materialTileCoords45:TEXCOORD2;
 float4 materialTileCoords67:TEXCOORD3;
 float4 materialWeights0123:TEXCOORD6;
 float4 materialWeights4567:TEXCOORD7;
 float4 tangentOS:TANGENT;
};
struct TerrainVertexOutput{
 UNITY_VERTEX_INPUT_INSTANCE_ID
 float4 positionCS:SV_POSITION;
 float fogFactor:TEXCOORD20;
 float4 worldPositionAndClipDepth:TEXCOORD0;
 float3 normalWS:TEXCOORD1;
 float4 tangentWS:TEXCOORD2;
 float3 bitangentWS:TEXCOORD3;
 float4 mainLightShadowCoord:TEXCOORD4;
 float4 materialTileCoords01:TEXCOORD8;
 float4 materialTileCoords23:TEXCOORD9;
 float4 materialTileCoords45:TEXCOORD10;
 float4 materialTileCoords67:TEXCOORD11;
 float4 materialWeights0123:TEXCOORD14;
 float4 materialWeights4567:TEXCOORD15;
 //  XYZ stores a tangent frame row. W stores the corresponding world position component.
 float4 tangentFrameRowX:TEXCOORD17;
 float4 tangentFrameRowY:TEXCOORD18;
 float4 tangentFrameRowZ:TEXCOORD19;
};
struct TerrainFragmentInput{
 UNITY_VERTEX_INPUT_INSTANCE_ID
 float4 positionCS:SV_POSITION;
 float fogFactor:TEXCOORD20;
 float4 worldPositionAndClipDepth:TEXCOORD0;
 float3 normalWS:TEXCOORD1;
 float4 tangentWS:TEXCOORD2;
 float3 bitangentWS:TEXCOORD3;
 float4 mainLightShadowCoord:TEXCOORD4;
 float4 materialTileCoords01:TEXCOORD8;
 float4 materialTileCoords23:TEXCOORD9;
 float4 materialTileCoords45:TEXCOORD10;
 float4 materialTileCoords67:TEXCOORD11;
 float4 materialWeights0123:TEXCOORD14;
 float4 materialWeights4567:TEXCOORD15;
 // XYZ stores a tangent frame row. W stores the corresponding world position component.
 float4 tangentFrameRowX:TEXCOORD17;
 float4 tangentFrameRowY:TEXCOORD18;
 float4 tangentFrameRowZ:TEXCOORD19;
};