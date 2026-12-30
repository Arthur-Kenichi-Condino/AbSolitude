#include"WorldChunkTerrain.Material.HLSL.Input.cginc"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
float3 _LightDirection;
float3 _LightPosition;
struct ShadowInterpolators{
 UNITY_VERTEX_INPUT_INSTANCE_ID
 float4 pos:SV_POSITION;
 float3 worldPos:TEXCOORD0;
};
ShadowInterpolators ShadowVertexToFragmentProgram(VertexData v){
 ShadowInterpolators i=(ShadowInterpolators)0;
 UNITY_SETUP_INSTANCE_ID(v);
 UNITY_TRANSFER_INSTANCE_ID(v,i);
 i.worldPos=TransformObjectToWorld(v.vertex.xyz);
 float3 normalWS=TransformObjectToWorldNormal(v.normal);
 #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
  float3 lightDirectionWS=normalize(_LightPosition-i.worldPos);
 #else
  float3 lightDirectionWS=_LightDirection;
 #endif
 i.pos=TransformWorldToHClip(ApplyShadowBias(i.worldPos,normalWS,lightDirectionWS));
 i.pos=ApplyShadowClamping(i.pos);
 return i;
}
float4 ShadowFragmentToColorProgram(ShadowInterpolators i):SV_Target{
 UNITY_SETUP_INSTANCE_ID(i);
 float viewDistance=distance(GetCameraPositionWS(),i.worldPos);
 float opacity=(_fadeEndDis-viewDistance)/(_fadeEndDis-_fadeStartDis);
 clip(opacity);
 clip(saturate(opacity)-_cutoff);
 return 0;
}