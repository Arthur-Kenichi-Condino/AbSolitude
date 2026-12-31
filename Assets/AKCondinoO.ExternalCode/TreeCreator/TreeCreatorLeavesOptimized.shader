Shader"AKCondinoO.ExternalCode/Universal Render Pipeline/Tree Creator Leaves Optimized"{
 Properties{
  _TranslucencyColor ("Translucency Color", Color) = (0.73,0.85,0.41,1) // (187,219,106,255)
  _Cutoff ("Alpha Clipping", Range(0,1)) = 0.3
  _TranslucencyViewDependency ("View dependency", Range(0,1)) = 0.7
  _ShadowStrength("Shadow Strength", Range(0,1)) = 0.8
  _ShadowOffsetScale ("Shadow Offset Scale", Float) = 1
  _Color ("Main Color", Color) = (1,1,1,1)
  _MainTex ("Base (RGB) Alpha (A)", 2D) = "white" {}
  _ShadowTex ("Shadow (RGB)", 2D) = "white" {}
  _BumpSpecMap ("Normalmap (GA) Spec (R)", 2D) = "bump" {}
  _TranslucencyMap ("Trans (RGB) Gloss(A)", 2D) = "white" {}
  _SpecColor("Specular Color", Color) = (0.5, 0.5, 0.5, 0.5)
  // Blending state
  _Surface("__surface", Float) = 0.0
  _Blend("__blend", Float) = 0.0
  _Cull("__cull", Float) = 0.0
  [ToggleUI] _AlphaClip("__clip", Float) = 1.0
  [HideInInspector] _SrcBlend("__src", Float) = 1.0
  [HideInInspector] _DstBlend("__dst", Float) = 0.0
  [HideInInspector] _SrcBlendAlpha("__srcA", Float) = 1.0
  [HideInInspector] _DstBlendAlpha("__dstA", Float) = 0.0
  [HideInInspector] _ZWrite("__zw", Float) = 1.0
  [HideInInspector] _BlendModePreserveSpecular("_BlendModePreserveSpecular", Float) = 1.0
  [HideInInspector] _AlphaToMask("__alphaToMask", Float) = 0.0
  [HideInInspector] _AddPrecomputedVelocity("_AddPrecomputedVelocity", Float) = 0.0
  [HideInInspector] _TreeInstanceColor ("TreeInstanceColor", Vector) = (1,1,1,1)
  [HideInInspector] _TreeInstanceScale ("TreeInstanceScale", Vector) = (1,1,1,1)
  [HideInInspector] _SquashAmount ("Squash", Float) = 1
  [ToggleUI] _ReceiveShadows("Receive Shadows", Float) = 1.0
  // Editmode props
  _QueueOffset("Queue offset", Float) = 0.0
  [HideInInspector][NoScaleOffset]unity_Lightmaps("unity_Lightmaps", 2DArray) = "" {}
  [HideInInspector][NoScaleOffset]unity_LightmapsInd("unity_LightmapsInd", 2DArray) = "" {}
  [HideInInspector][NoScaleOffset]unity_ShadowMasks("unity_ShadowMasks", 2DArray) = "" {}
 }
 SubShader
 {
  Tags
  {
   "RenderType" = "Opaque"
   "RenderPipeline" = "UniversalPipeline"
   "UniversalMaterialType" = "SimpleLit"
   "IgnoreProjector" = "True"
  }
  LOD 300
  Pass
  {
   Name "ForwardLit"
   Tags
   {
    "LightMode" = "UniversalForward"
   }
   // -------------------------------------
   // Render State Commands
   // Use same blending / depth states as Standard shader
   Blend[_SrcBlend][_DstBlend], [_SrcBlendAlpha][_DstBlendAlpha]
   ZWrite[_ZWrite]
   Cull[_Cull]
   AlphaToMask[_AlphaToMask]
   HLSLPROGRAM
   #pragma target 2.0
   // -------------------------------------
   // Shader Stages
   #pragma vertex LitPassVertexSimple
   #pragma fragment LitPassFragmentSimple
   // -------------------------------------
   // Material Keywords
   #define _ALPHATEST_ON
   #pragma shader_feature_local _NORMALMAP
   #pragma shader_feature_local_fragment _EMISSION
   #pragma shader_feature_local _RECEIVE_SHADOWS_OFF
   #pragma shader_feature_local_fragment _SURFACE_TYPE_TRANSPARENT
   #pragma shader_feature_local_fragment _ _ALPHAPREMULTIPLY_ON _ALPHAMODULATE_ON
   #pragma shader_feature_local_fragment _ _SPECGLOSSMAP _SPECULAR_COLOR
   #pragma shader_feature_local_fragment _GLOSSINESS_FROM_BASE_ALPHA
   // -------------------------------------
   // Universal Pipeline keywords
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
   #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
   #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
   #pragma multi_compile _ SHADOWS_SHADOWMASK
   #pragma multi_compile _ _LIGHT_LAYERS
   #pragma multi_compile _ _FORWARD_PLUS
   #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
   #pragma multi_compile_fragment _ _LIGHT_COOKIES
   #include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
   #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
   #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
   // -------------------------------------
   // Unity defined keywords
   #pragma multi_compile _ DIRLIGHTMAP_COMBINED
   #pragma multi_compile _ LIGHTMAP_ON
   #pragma multi_compile _ DYNAMICLIGHTMAP_ON
   #pragma multi_compile _ USE_LEGACY_LIGHTMAPS
   #pragma multi_compile_fog
   #pragma multi_compile_fragment _ DEBUG_DISPLAY
   #pragma multi_compile _ LOD_FADE_CROSSFADE
   //--------------------------------------
   // GPU Instancing
   #pragma multi_compile_instancing
   #pragma instancing_options renderinglayer
   #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
   //--------------------------------------
   // Defines
   #define BUMP_SCALE_NOT_SUPPORTED 1
   // -------------------------------------
   // Includes
   #include "TreeCreatorLeavesOptimizedInput.hlsl"
   #include "TreeCreatorLeavesOptimizedForwardPass.hlsl"
   ENDHLSL
  }
  Pass
  {
   Name "ShadowCaster"
   Tags
   {
    "LightMode" = "ShadowCaster"
   }
   // -------------------------------------
   // Render State Commands
   ZWrite On
   ZTest LEqual
   ColorMask 0
   Cull[_Cull]
   HLSLPROGRAM
   #pragma target 2.0
   // -------------------------------------
   // Shader Stages
   #pragma vertex ShadowPassVertex
   #pragma fragment ShadowPassFragment
   // -------------------------------------
   // Material Keywords
   #define _ALPHATEST_ON
   #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
   //--------------------------------------
   // GPU Instancing
   #pragma multi_compile_instancing
   #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
   #define _LEAVES_SHADER
   // -------------------------------------
   // Universal Pipeline keywords
   // -------------------------------------
   // Unity defined keywords
   #pragma multi_compile _ LOD_FADE_CROSSFADE
   // This is used during shadow map generation to differentiate between directional and punctual light shadows, as they use different formulas to apply Normal Bias
   #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
   // -------------------------------------
   // Includes
   #include "TreeCreatorLeavesOptimizedInput.hlsl"
   #include "TreeCreatorShadowCasterPass.hlsl"
   ENDHLSL
  }
 }
 Dependency "BillboardShader" = "Hidden/Nature/Tree Creator Leaves Rendertex"
 FallBack "Universal Render Pipeline/Lit"
 CustomEditor "FloodCity.TreeCreatorLeaf"
}
