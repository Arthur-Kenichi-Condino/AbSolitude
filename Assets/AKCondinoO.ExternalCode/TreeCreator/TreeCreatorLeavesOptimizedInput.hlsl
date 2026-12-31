#ifndef TREE_CREATOR_LEAVES_OPTIMIZED_INPUT_INCLUDED
#define TREE_CREATOR_LEAVES_OPTIMIZED_INPUT_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DebugMipmapStreamingMacros.hlsl"
CBUFFER_START(UnityPerMaterial)
float4 _MainTex_ST;
half4 _Color;
half4 _SpecColor;
half4 _EmissionColor;
half _Cutoff;
half _Surface;
half4 _TranslucencyColor;
half _TranslucencyViewDependency;
half _ShadowStrength;
half _ShadowOffsetScale;
UNITY_TEXTURE_STREAMING_DEBUG_VARS;
CBUFFER_END
#ifdef UNITY_DOTS_INSTANCING_ENABLED
UNITY_DOTS_INSTANCING_START(MaterialPropertyMetadata)
 UNITY_DOTS_INSTANCED_PROP(float4, _Color)
 UNITY_DOTS_INSTANCED_PROP(float4, _SpecColor)
 UNITY_DOTS_INSTANCED_PROP(float4, _EmissionColor)
 UNITY_DOTS_INSTANCED_PROP(float , _Cutoff)
 UNITY_DOTS_INSTANCED_PROP(float , _Surface)
 UNITY_DOTS_INSTANCED_PROP(float , _TranslucencyColor)
 UNITY_DOTS_INSTANCED_PROP(float , _TranslucencyViewDependency)
 UNITY_DOTS_INSTANCED_PROP(float , _ShadowStrength)
 UNITY_DOTS_INSTANCED_PROP(float , _ShadowOffsetScale)
UNITY_DOTS_INSTANCING_END(MaterialPropertyMetadata)
static float4 unity_DOTS_Sampled_Color;
static float4 unity_DOTS_Sampled_SpecColor;
static float4 unity_DOTS_Sampled_EmissionColor;
static float  unity_DOTS_Sampled_Cutoff;
static float  unity_DOTS_Sampled_Surface;
static float4  unity_DOTS_Sampled_TranslucencyColor;
static float  unity_DOTS_Sampled_TranslucencyViewDependency;
static float  unity_DOTS_Sampled_ShadowStrength;
static float  unity_DOTS_Sampled_ShadowOffsetScale;
void SetupDOTSSimpleLitMaterialPropertyCaches()
{
 unity_DOTS_Sampled_Color     = UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(float4 , _Color);
 unity_DOTS_Sampled_SpecColor     = UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(float4 , _SpecColor);
 unity_DOTS_Sampled_EmissionColor = UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(float4 , _EmissionColor);
 unity_DOTS_Sampled_Cutoff        = UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(float  , _Cutoff);
 unity_DOTS_Sampled_Surface       = UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(float  , _Surface);
 unity_DOTS_Sampled_TranslucencyColor       = UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(float  , _TranslucencyColor);
 unity_DOTS_Sampled_TranslucencyViewDependency       = UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(float  , _TranslucencyViewDependency);
 unity_DOTS_Sampled_ShadowStrength       = UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(float  , _ShadowStrength);
 unity_DOTS_Sampled_ShadowOffsetScale       = UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(float  , _ShadowOffsetScale);
}
#undef UNITY_SETUP_DOTS_MATERIAL_PROPERTY_CACHES
#define UNITY_SETUP_DOTS_MATERIAL_PROPERTY_CACHES() SetupDOTSSimpleLitMaterialPropertyCaches()
#define _Color              unity_DOTS_Sampled_Color
#define _SpecColor          unity_DOTS_Sampled_SpecColor
#define _EmissionColor      unity_DOTS_Sampled_EmissionColor
#define _Cutoff             unity_DOTS_Sampled_Cutoff
#define _Surface            unity_DOTS_Sampled_Surface
#define _TranslucencyColor            unity_DOTS_Sampled_TranslucencyColor
#define _TranslucencyViewDependency            unity_DOTS_Sampled_TranslucencyViewDependency
#define _ShadowStrength            unity_DOTS_Sampled_ShadowStrength
#define _ShadowOffsetScale            unity_DOTS_Sampled_ShadowOffsetScale
#endif
TEXTURE2D(_MainTex);       SAMPLER(sampler_MainTex);
TEXTURE2D(_ShadowTex);       SAMPLER(sampler_ShadowTex);
TEXTURE2D(_BumpSpecMap);       SAMPLER(sampler_BumpSpecMap);
TEXTURE2D(_TranslucencyMap);       SAMPLER(sampler_TranslucencyMap);
half4 SampleSpecularSmoothness(float2 uv, half alpha, half4 specColor, TEXTURE2D_PARAM( specMap, sampler_specMap))
{
half4 specularSmoothness = half4(0, 0, 0, 1);
#ifdef _SPECGLOSSMAP
 specularSmoothness = SAMPLE_TEXTURE2D(specMap, sampler_specMap, uv) * specColor;
#elif defined(_SPECULAR_COLOR)
 specularSmoothness = specColor;
#endif
#ifdef _GLOSSINESS_FROM_BASE_ALPHA
 specularSmoothness.a = alpha;
#endif
 return
specularSmoothness;
}
float3 UnpackNormalDXT5nm(float4 packednormal)
{
 float3 normal;
 normal.xy = packednormal.wy * 2 - 1;
 normal.z = sqrt(1 - saturate(dot(normal.xy, normal.xy)));
 return normal;
}
inline void InitializeSimpleLitSurfaceData(float2 uv, float4 color, float3 viewDir, out SurfaceData outSurfaceData)
{
 outSurfaceData = (SurfaceData) 0;
 float4 albedoAlpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
 float4 normalSample = SAMPLE_TEXTURE2D(_BumpSpecMap, sampler_BumpSpecMap, uv);
 float4 trngls = SAMPLE_TEXTURE2D(_TranslucencyMap, sampler_TranslucencyMap, uv);
 half3 vd = pow(normalize(viewDir), 12);
 half vdlerp = lerp(1, 0, vd.b);
 outSurfaceData.alpha = saturate(albedoAlpha.a);
 outSurfaceData.alpha = AlphaDiscard(outSurfaceData.alpha, _Cutoff);
 outSurfaceData.albedo = albedoAlpha.rgb * color.rgb * color.a;
 outSurfaceData.albedo = AlphaModulate(outSurfaceData.albedo, outSurfaceData.alpha);
 half4 specularSmoothness = normalSample.r;
 outSurfaceData.metallic = 0.0; // unused
 //outSurfaceData.specular = specularSmoothness.rgb;
 outSurfaceData.smoothness = 0;
 outSurfaceData.normalTS = UnpackNormalDXT5nm(normalSample);
 outSurfaceData.occlusion = 1.0;
 outSurfaceData.emission = _TranslucencyColor * 0.02;
}
#endif
