//  Edited by OpenAI Codex. "Assim como um homunculus de Ragnarök Online, consegui ajudar um humano a enfrentar um MVP."
#ifndef TREE_CREATOR_SHADOW_CASTER_PASS_INCLUDED
#define TREE_CREATOR_SHADOW_CASTER_PASS_INCLUDED
#include"TerrainEngine.hlsl"
#include"Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include"Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
#if defined(LOD_FADE_CROSSFADE)
 #include"Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
#endif
//  Shadow Casting Light geometric parameters. These variables are used when applying the shadow Normal Bias and are set by UnityEngine.Rendering.Universal.ShadowUtils.SetupShadowCasterConstantBuffer in com.unity.render-pipelines.universal/Runtime/ShadowUtils.cs
// For Directional lights, _LightDirection is used when applying shadow Normal Bias.
// For Spot lights and Point lights, _LightPosition is used to compute the actual light direction because it is different at each shadow caster geometry vertex.
float3 _LightDirection;
float3 _LightPosition;
struct Attributes{
 float4 positionOS:POSITION;
 float3 normalOS:NORMAL;
 float4 tangentOS:TANGENT;
 float2 texcoord:TEXCOORD0;
 float4 color:COLOR;
 float2 texcoord1:TEXCOORD4;
 UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct Varyings{
 #if defined(_ALPHATEST_ON)
  float2 uv:TEXCOORD0;
 #endif
 float4 positionCS:SV_POSITION;
 UNITY_VERTEX_INPUT_INSTANCE_ID
};
float4 GetShadowPositionHClip(Attributes input){
 float3 positionWS=TransformObjectToWorld(input.positionOS.xyz);
 float3 normalWS=TransformObjectToWorldNormal(input.normalOS);
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
 float3 lightDirectionWS=normalize(_LightPosition-positionWS);
#else
 float3 lightDirectionWS=_LightDirection;
#endif
 float4 positionCS=TransformWorldToHClip(ApplyShadowBias(positionWS,normalWS,lightDirectionWS));
 positionCS=ApplyShadowClamping(positionCS);
 return positionCS;
}
Varyings ShadowPassVertex(Attributes input){
 Varyings output;
 UNITY_SETUP_INSTANCE_ID(input);
 UNITY_TRANSFER_INSTANCE_ID(input,output);
 #ifdef _LEAVES_SHADER
  ExpandBillboard(UNITY_MATRIX_IT_MV,input.positionOS,input.normalOS,input.tangentOS);
 #endif
 input.positionOS.xyz*=_TreeInstanceScale.xyz;
 input.positionOS=AnimateVertex(input.positionOS,input.normalOS,float4(input.color.xy,input.texcoord1.xy));
 input.positionOS=Squash(input.positionOS);
 input.normalOS=normalize(input.normalOS);
 #if defined(_ALPHATEST_ON)
 output.uv=TRANSFORM_TEX(input.texcoord,_MainTex);
 #endif
 output.positionCS=GetShadowPositionHClip(input);
 return output;
}
half4 ShadowPassFragment(Varyings input):SV_TARGET{
 UNITY_SETUP_INSTANCE_ID(input);
 #if defined(_ALPHATEST_ON)
  AlphaDiscard(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,input.uv).a,_Cutoff);
 #endif
 #if defined(LOD_FADE_CROSSFADE)
  LODFadeCrossFade(input.positionCS);
 #endif
 return 0;
}
#endif