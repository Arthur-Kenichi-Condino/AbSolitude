#include"WorldChunkTerrain.Material.HLSL.Input.cginc"
#include"Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
float3 _LightDirection;
float3 _LightPosition;
struct TerrainShadowVaryings{
 UNITY_VERTEX_INPUT_INSTANCE_ID
 float4 positionCS:SV_POSITION;
 float3 positionWS:TEXCOORD0;
};
TerrainShadowVaryings TerrainShadowVertexShader(TerrainVertexInput input){
 TerrainShadowVaryings output=(TerrainShadowVaryings)0;
 UNITY_SETUP_INSTANCE_ID(input);
 UNITY_TRANSFER_INSTANCE_ID(input,output);
 output.positionWS=TransformObjectToWorld(input.positionOS.xyz);
 float3 normalWS=TransformObjectToWorldNormal(input.normalOS);
 #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
  float3 lightDirectionWS=normalize(_LightPosition-output.positionWS);
 #else
  float3 lightDirectionWS=_LightDirection;
 #endif
 output.positionCS=TransformWorldToHClip(ApplyShadowBias(output.positionWS,normalWS,lightDirectionWS));
 output.positionCS=ApplyShadowClamping(output.positionCS);
 return output;
}
float4 TerrainShadowFragmentShader(TerrainShadowVaryings input):SV_Target{
 UNITY_SETUP_INSTANCE_ID(input);
 float viewDistance=distance(GetCameraPositionWS(),input.positionWS);
 float opacity=(_fadeEndDis-viewDistance)/(_fadeEndDis-_fadeStartDis);
 clip(opacity);
 clip(saturate(opacity)-_cutoff);
 return 0;
}