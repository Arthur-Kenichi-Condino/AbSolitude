Shader"AKCondinoO/World/WorldChunkTerrain/CatlikeCoding"{
 Properties{
  [HideInInspector]_Color("tint",Color)=(1,1,1,1)
  _columns("atlas columns",float)=3
  _rows   ("atlas rows"   ,float)=3
  _albedos("albedos",2DArray)="white"{}
  _bumps  ("bumps"  ,2DArray)="bump" {}
  _heights("heights",2DArray)="white"{}
  _heightDistortion("height map distortion",Range(0,.08))=.05//  "distortion" level
  _scale("scale",float)=1  
  _sharpness("triplanar blend sharpness",float)=1
  _fadeStartDis("fade start distance",float)=32
  _fadeEndDis("fade end distance",float)=40
  _cutoff("alpha cutoff",Range(0,1))=0.0
  [HideInInspector]_SrcBlend("_SrcBlend",Float)=1
  [HideInInspector]_DstBlend("_DstBlend",Float)=0
  [HideInInspector]_ZWrite("_ZWrite",Float)=1
 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass{
   Tags{"LightMode"="UniversalForwardOnly"}
   Blend[_SrcBlend][_DstBlend]
   ZWrite[_ZWrite]
   HLSLPROGRAM
    #pragma target 5.0
    #pragma multi_compile_instancing
    #pragma multi_compile_fog
    #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
    #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
    #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
    #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
    #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
    #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
    #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
    #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
    #pragma vertex TerrainVertexShader
    #pragma fragment TerrainFragmentShader
    #include"WorldChunkTerrain.Material.HLSL.Lighting.cginc"
   ENDHLSL
  }
  Pass{
   Tags{"LightMode"="ShadowCaster"}
   ZWrite On
   ZTest LEqual
   ColorMask 0
   HLSLPROGRAM
    #pragma target 5.0
    #pragma multi_compile_instancing
    #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
    #pragma vertex TerrainShadowVertexShader
    #pragma fragment TerrainShadowFragmentShader
    #include"WorldChunkTerrain.Material.HLSL.Shadows.cginc"
   ENDHLSL
  }
 }
 CustomEditor"WorldChunkTerrainShaderGUI"
}