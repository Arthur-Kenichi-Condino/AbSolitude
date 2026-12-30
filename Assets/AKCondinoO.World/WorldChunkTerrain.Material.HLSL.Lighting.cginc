#include"WorldChunkTerrain.Material.HLSL.Util.cginc"
TerrainVertexOutput TerrainVertexShader(TerrainVertexInput input){
 TerrainVertexOutput output=(TerrainVertexOutput)0;
 UNITY_SETUP_INSTANCE_ID(input);
 UNITY_TRANSFER_INSTANCE_ID(input,output);
 VertexPositionInputs positionInputs=GetVertexPositionInputs(input.positionOS.xyz);
 output.positionCS=positionInputs.positionCS;
 output.fogFactor=ComputeFogFactor(output.positionCS.z);
 output.mainLightShadowCoord=GetShadowCoord(positionInputs,false);
 output.worldPositionAndClipDepth.xyz=mul(unity_ObjectToWorld,input.positionOS).xyz;
 output.worldPositionAndClipDepth.w=output.positionCS.z;
 output.normalWS=TransformObjectToWorldNormal(input.normalOS);
 output.tangentWS=float4(TransformObjectToWorldDir(input.tangentOS.xyz),input.tangentOS.w);
 output.bitangentWS=CalculateWorldBitangent(output.normalWS,output.tangentWS.xyz,input.tangentOS.w);
 output.materialTileCoords01=input.materialTileCoords01;
 output.materialTileCoords23=input.materialTileCoords23;
 output.materialTileCoords45=input.materialTileCoords45;
 output.materialTileCoords67=input.materialTileCoords67;
 output.materialWeights0123=input.materialWeights0123;
 output.materialWeights4567=input.materialWeights4567;
 output.tangentFrameRowX=float4(output.tangentWS.x,output.bitangentWS.x,output.normalWS.x,output.worldPositionAndClipDepth.x);
 output.tangentFrameRowY=float4(output.tangentWS.y,output.bitangentWS.y,output.normalWS.y,output.worldPositionAndClipDepth.y);
 output.tangentFrameRowZ=float4(output.tangentWS.z,output.bitangentWS.z,output.normalWS.z,output.worldPositionAndClipDepth.z);
 return output;
}
void AccumulateTerrainLayer(float atlasColumn,float atlasRow,float layerWeight,TriplanarUVs triplanarUVs,float3 projectionWeights,float3 viewDirectionTS,
 inout float3 albedoAlongX,
 inout float3 albedoAlongY,
 inout float3 albedoAlongZ,
 inout float4 packedNormalAlongX,
 inout float4 packedNormalAlongY,
 inout float4 packedNormalAlongZ
){
 float textureSlice=atlasColumn+_columns*atlasRow;
 half4 heightAlongX=layerWeight*SAMPLE_TEXTURE2D_ARRAY(_heights,sampler_heights,frac(triplanarUVs.x),textureSlice);
 half4 heightAlongY=layerWeight*SAMPLE_TEXTURE2D_ARRAY(_heights,sampler_heights,frac(triplanarUVs.y),textureSlice);
 half4 heightAlongZ=layerWeight*SAMPLE_TEXTURE2D_ARRAY(_heights,sampler_heights,frac(triplanarUVs.z),textureSlice);
 half4 blendedHeight=heightAlongX*projectionWeights.x+
          heightAlongY*projectionWeights.y+
          heightAlongZ*projectionWeights.z;
 float2 parallaxOffset=ParallaxOffset1Step(blendedHeight.r,_heightDistortion,viewDirectionTS);
 albedoAlongX+=layerWeight*SAMPLE_TEXTURE2D_ARRAY(_albedos,sampler_albedos,frac(triplanarUVs.x)+parallaxOffset,textureSlice).rgb;
 albedoAlongY+=layerWeight*SAMPLE_TEXTURE2D_ARRAY(_albedos,sampler_albedos,frac(triplanarUVs.y)+parallaxOffset,textureSlice).rgb;
 albedoAlongZ+=layerWeight*SAMPLE_TEXTURE2D_ARRAY(_albedos,sampler_albedos,frac(triplanarUVs.z)+parallaxOffset,textureSlice).rgb;
 packedNormalAlongX  +=layerWeight*SAMPLE_TEXTURE2D_ARRAY(_bumps,sampler_bumps,frac(triplanarUVs.x)+parallaxOffset,textureSlice);
 packedNormalAlongY  +=layerWeight*SAMPLE_TEXTURE2D_ARRAY(_bumps,sampler_bumps,frac(triplanarUVs.y)+parallaxOffset,textureSlice);
 packedNormalAlongZ  +=layerWeight*SAMPLE_TEXTURE2D_ARRAY(_bumps,sampler_bumps,frac(triplanarUVs.z)+parallaxOffset,textureSlice);
}
float4 TerrainFragmentShader(TerrainFragmentInput input):SV_Target{
 UNITY_SETUP_INSTANCE_ID(input);
 input.normalWS=normalize(input.normalWS);
 float3 lightingViewDirectionWS=normalize(GetWorldSpaceViewDir(input.worldPositionAndClipDepth.xyz));
 TerrainSurfaceData terrainSurface;
 terrainSurface.normal=input.normalWS;
 terrainSurface.albedo=1;
 terrainSurface.alpha=1;
 terrainSurface.emission=0;
 terrainSurface.metallic=0;
 terrainSurface.occlusion=1;
 terrainSurface.smoothness=0.5;
 TerrainSurfaceParameters surfaceParameters;
 surfaceParameters.normal=input.normalWS;
 surfaceParameters.position=input.worldPositionAndClipDepth.xyz;
 TriplanarUVs triplanarUVs=GetTriplanarUVs(surfaceParameters);
 float4 projectionMaterialDataX=0;
 float4 projectionMaterialDataY=0;
 float4 projectionMaterialDataZ=0;
 float3 projectionWeights=GetTriplanarWeights(surfaceParameters,projectionMaterialDataX.z,projectionMaterialDataY.z,projectionMaterialDataZ.z);
 float3 parallaxWorldPosition=float3(input.tangentFrameRowX.w,input.tangentFrameRowY.w,input.tangentFrameRowZ.w);
 float3 parallaxViewDirectionWS=normalize(GetWorldSpaceViewDir(parallaxWorldPosition));
 float3 viewDirectionTS=input.tangentFrameRowX.xyz*parallaxViewDirectionWS.x+
                 input.tangentFrameRowY.xyz*parallaxViewDirectionWS.y+
                 input.tangentFrameRowZ.xyz*parallaxViewDirectionWS.z;
 float3 albedoAlongX=0;
 float3 albedoAlongY=0;
 float3 albedoAlongZ=0;
 float4 packedNormalAlongX=0;
 float4 packedNormalAlongY=0;
 float4 packedNormalAlongZ=0;
 AccumulateTerrainLayer(input.materialTileCoords01.x,input.materialTileCoords01.y,input.materialWeights0123.x,triplanarUVs,projectionWeights,viewDirectionTS,albedoAlongX,albedoAlongY,albedoAlongZ,packedNormalAlongX,packedNormalAlongY,packedNormalAlongZ);
 AccumulateTerrainLayer(input.materialTileCoords01.z,input.materialTileCoords01.w,input.materialWeights0123.y,triplanarUVs,projectionWeights,viewDirectionTS,albedoAlongX,albedoAlongY,albedoAlongZ,packedNormalAlongX,packedNormalAlongY,packedNormalAlongZ);
 AccumulateTerrainLayer(input.materialTileCoords23.x,input.materialTileCoords23.y,input.materialWeights0123.z,triplanarUVs,projectionWeights,viewDirectionTS,albedoAlongX,albedoAlongY,albedoAlongZ,packedNormalAlongX,packedNormalAlongY,packedNormalAlongZ);
 AccumulateTerrainLayer(input.materialTileCoords23.z,input.materialTileCoords23.w,input.materialWeights0123.w,triplanarUVs,projectionWeights,viewDirectionTS,albedoAlongX,albedoAlongY,albedoAlongZ,packedNormalAlongX,packedNormalAlongY,packedNormalAlongZ);
 AccumulateTerrainLayer(input.materialTileCoords45.x,input.materialTileCoords45.y,input.materialWeights4567.x,triplanarUVs,projectionWeights,viewDirectionTS,albedoAlongX,albedoAlongY,albedoAlongZ,packedNormalAlongX,packedNormalAlongY,packedNormalAlongZ);
 AccumulateTerrainLayer(input.materialTileCoords45.z,input.materialTileCoords45.w,input.materialWeights4567.y,triplanarUVs,projectionWeights,viewDirectionTS,albedoAlongX,albedoAlongY,albedoAlongZ,packedNormalAlongX,packedNormalAlongY,packedNormalAlongZ);
 AccumulateTerrainLayer(input.materialTileCoords67.x,input.materialTileCoords67.y,input.materialWeights4567.z,triplanarUVs,projectionWeights,viewDirectionTS,albedoAlongX,albedoAlongY,albedoAlongZ,packedNormalAlongX,packedNormalAlongY,packedNormalAlongZ);
 AccumulateTerrainLayer(input.materialTileCoords67.z,input.materialTileCoords67.w,input.materialWeights4567.w,triplanarUVs,projectionWeights,viewDirectionTS,albedoAlongX,albedoAlongY,albedoAlongZ,packedNormalAlongX,packedNormalAlongY,packedNormalAlongZ);
 float3 tangentNormalX=UnpackNormal(packedNormalAlongX);
 float4 rawNormalY=packedNormalAlongY;
 float3 tangentNormalZ=UnpackNormal(packedNormalAlongZ);
 float3 tangentNormalY=UnpackNormal(rawNormalY);
 if(surfaceParameters.normal.x<0 ){tangentNormalX.x=-tangentNormalX.x;}
 if(surfaceParameters.normal.y<0 ){tangentNormalY.x=-tangentNormalY.x;}
 if(surfaceParameters.normal.z>=0){tangentNormalZ.x=-tangentNormalZ.x;}
 float3 projectedNormalX=BlendProjectedNormal(tangentNormalX,surfaceParameters.normal.zyx).zyx;
 float3 projectedNormalY=BlendProjectedNormal(tangentNormalY,surfaceParameters.normal.xzy).xzy;
 float3 projectedNormalZ=BlendProjectedNormal(tangentNormalZ,surfaceParameters.normal);
 terrainSurface.albedo=albedoAlongX*projectionWeights.x+
                albedoAlongY*projectionWeights.y+
                albedoAlongZ*projectionWeights.z;
 terrainSurface.normal=normalize(
  projectedNormalX*projectionWeights.x+
  projectedNormalY*projectionWeights.y+
  projectedNormalZ*projectionWeights.z
 );
 input.normalWS=terrainSurface.normal;
 float viewDistance=distance(GetCameraPositionWS(),input.worldPositionAndClipDepth.xyz);
 float opacity=(_fadeEndDis-viewDistance)/(_fadeEndDis-_fadeStartDis);
 clip(opacity);
 float alpha=terrainSurface.alpha*saturate(opacity);
 clip(alpha-_cutoff);
 BRDFData brdfData=InitializeBRDFData(
  terrainSurface.albedo,terrainSurface.metallic,0,terrainSurface.smoothness,alpha,false,false
 );
 float oneMinusReflectivity=OneMinusReflectivityMetallic(terrainSurface.metallic);
 alpha=1-oneMinusReflectivity+alpha*oneMinusReflectivity;
 brdfData.diffuse*=alpha;
 float4 shadowCoord=ShadowCoordInterpolatorAvailable()
  ?input.mainLightShadowCoord:TransformWorldToShadowCoord(input.worldPositionAndClipDepth.xyz,false);
 Light mainLight=GetMainLight(shadowCoord,input.worldPositionAndClipDepth.xyz,half4(1,1,1,1),true,false);
 float3 colorRGB=LightingPhysicallyBased(brdfData,mainLight,input.normalWS,lightingViewDirectionWS,true,false);
 InputData inputData=(InputData)0;
 inputData.positionWS=input.worldPositionAndClipDepth.xyz;
 inputData.normalWS=input.normalWS;
 inputData.viewDirectionWS=lightingViewDirectionWS;
 inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(input.positionCS);
 #if defined(_ADDITIONAL_LIGHTS)
  #if USE_CLUSTER_LIGHT_LOOP
   [loop]for(uint lightIndex=0;lightIndex<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS);lightIndex++){
    CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
    Light light=GetAdditionalLight(lightIndex,inputData.positionWS,half4(1,1,1,1),true);
    colorRGB+=LightingPhysicallyBased(brdfData,light,input.normalWS,lightingViewDirectionWS,true,false);
   }
  #endif
  uint lightCount=GetAdditionalLightsCount();
  LIGHT_LOOP_BEGIN(lightCount)
   Light light=GetAdditionalLight(lightIndex,inputData.positionWS,half4(1,1,1,1),true);
   colorRGB+=LightingPhysicallyBased(brdfData,light,input.normalWS,lightingViewDirectionWS,true,false);
  LIGHT_LOOP_END
 #endif
 colorRGB+=GlobalIllumination(
  brdfData,(BRDFData)0,0,SampleSH(input.normalWS),terrainSurface.occlusion,
  input.worldPositionAndClipDepth.xyz,input.normalWS,lightingViewDirectionWS,GetNormalizedScreenSpaceUV(input.positionCS),false,true
 );
 colorRGB+=terrainSurface.emission;
 float4 color=float4(colorRGB,alpha);
 color.rgb=MixFog(color.rgb,input.fogFactor);
 return color;
}