#include"WorldChunkTerrain.Material.HLSL.Util.cginc"
InterpolatorsVertex VertexToFragmentProgram(VertexData v){
 InterpolatorsVertex i=(InterpolatorsVertex)0;
 UNITY_SETUP_INSTANCE_ID(v);
 UNITY_TRANSFER_INSTANCE_ID(v,i);
 VertexPositionInputs positionInputs=GetVertexPositionInputs(v.vertex.xyz);
 i.pos=positionInputs.positionCS;
 i.fogFactor=ComputeFogFactor(i.pos.z);
 i.shadowCoord=GetShadowCoord(positionInputs,false);
 i.worldPos.xyz=mul(unity_ObjectToWorld,v.vertex).xyz;
 i.worldPos.w=i.pos.z;
 i.normal=TransformObjectToWorldNormal(v.normal);
 i.tangent=float4(TransformObjectToWorldDir(v.tangent.xyz),v.tangent.w);
 i.binormal=DoBinormal(i.normal,i.tangent.xyz,v.tangent.w);
 i.color=v.color;
 i.uv0=v.texCoord0;
 i.uv1=v.texCoord1;
 i.uv2=v.texCoord2;
 i.uv3=v.texCoord3;
 i.uv4=v.texCoord4;
 i.uv5=v.texCoord5;
 i.uv6=v.texCoord6;
 i.uv7=v.texCoord7;
 i.vNormal=v.normal;
 i.tSpace0=float4(i.tangent.x,i.binormal.x,i.normal.x,i.worldPos.x);
 i.tSpace1=float4(i.tangent.y,i.binormal.y,i.normal.y,i.worldPos.y);
 i.tSpace2=float4(i.tangent.z,i.binormal.z,i.normal.z,i.worldPos.z);
 return i;
}
void AddSample(float x,float y,float strenght,TriplanarUV triUV,float3 triW,float3 tViewDir,
 inout float3 albedoX,
 inout float3 albedoY,
 inout float3 albedoZ,
 inout float4 bumpX,
 inout float4 bumpY,
 inout float4 bumpZ
){
 float textureIndex=x+_columns*y;
 half4 heightX=strenght*SAMPLE_TEXTURE2D_ARRAY(_heights,sampler_heights,frac(triUV.x),textureIndex);
 half4 heightY=strenght*SAMPLE_TEXTURE2D_ARRAY(_heights,sampler_heights,frac(triUV.y),textureIndex);
 half4 heightZ=strenght*SAMPLE_TEXTURE2D_ARRAY(_heights,sampler_heights,frac(triUV.z),textureIndex);
 half4 h=heightX*triW.x+
          heightY*triW.y+
          heightZ*triW.z;
 float2 texOffset=ParallaxOffset1Step(h.r,_heightDistortion,tViewDir);
 albedoX+=strenght*SAMPLE_TEXTURE2D_ARRAY(_albedos,sampler_albedos,frac(triUV.x)+texOffset,textureIndex).rgb;
 albedoY+=strenght*SAMPLE_TEXTURE2D_ARRAY(_albedos,sampler_albedos,frac(triUV.y)+texOffset,textureIndex).rgb;
 albedoZ+=strenght*SAMPLE_TEXTURE2D_ARRAY(_albedos,sampler_albedos,frac(triUV.z)+texOffset,textureIndex).rgb;
 bumpX  +=strenght*SAMPLE_TEXTURE2D_ARRAY(_bumps,sampler_bumps,frac(triUV.x)+texOffset,textureIndex);
 bumpY  +=strenght*SAMPLE_TEXTURE2D_ARRAY(_bumps,sampler_bumps,frac(triUV.y)+texOffset,textureIndex);
 bumpZ  +=strenght*SAMPLE_TEXTURE2D_ARRAY(_bumps,sampler_bumps,frac(triUV.z)+texOffset,textureIndex);
}
float4 FragmentToColorProgram(Interpolators i):SV_Target{
 UNITY_SETUP_INSTANCE_ID(i);
 InitializeFragmentNormal(i);
 float3 viewDir=normalize(GetWorldSpaceViewDir(i.worldPos.xyz));
 TerrainSurfaceData surface;
 surface.normal=i.normal;
 surface.albedo=1;
 surface.alpha=1;
 surface.emission=0;
 surface.metallic=0;
 surface.occlusion=1;
 surface.smoothness=0.5;
 TerrainSurfaceParameters parameters;
 parameters.normal=i.normal;
 parameters.position=i.worldPos.xyz;
 TriplanarUV triUV=GetTriplanarUV(parameters);
 float4 mohsX=0;
 float4 mohsY=0;
 float4 mohsZ=0;
 float3 triW=GetTriplanarWeights(parameters,mohsX.z,mohsY.z,mohsZ.z);
 float3 tWorldPos=float3(i.tSpace0.w,i.tSpace1.w,i.tSpace2.w);
 float3 tWorldViewDir=normalize(GetWorldSpaceViewDir(tWorldPos));
 float3 tViewDir=i.tSpace0.xyz*tWorldViewDir.x+
                 i.tSpace1.xyz*tWorldViewDir.y+
                 i.tSpace2.xyz*tWorldViewDir.z;
 float3 albedoX=0;
 float3 albedoY=0;
 float3 albedoZ=0;
 float4 bumpX=0;
 float4 bumpY=0;
 float4 bumpZ=0;
 AddSample(i.uv0.x,i.uv0.y,i.uv6.x,triUV,triW,tViewDir,albedoX,albedoY,albedoZ,bumpX,bumpY,bumpZ);
 AddSample(i.uv0.z,i.uv0.w,i.uv6.y,triUV,triW,tViewDir,albedoX,albedoY,albedoZ,bumpX,bumpY,bumpZ);
 AddSample(i.uv1.x,i.uv1.y,i.uv6.z,triUV,triW,tViewDir,albedoX,albedoY,albedoZ,bumpX,bumpY,bumpZ);
 AddSample(i.uv1.z,i.uv1.w,i.uv6.w,triUV,triW,tViewDir,albedoX,albedoY,albedoZ,bumpX,bumpY,bumpZ);
 AddSample(i.uv2.x,i.uv2.y,i.uv7.x,triUV,triW,tViewDir,albedoX,albedoY,albedoZ,bumpX,bumpY,bumpZ);
 AddSample(i.uv2.z,i.uv2.w,i.uv7.y,triUV,triW,tViewDir,albedoX,albedoY,albedoZ,bumpX,bumpY,bumpZ);
 AddSample(i.uv3.x,i.uv3.y,i.uv7.z,triUV,triW,tViewDir,albedoX,albedoY,albedoZ,bumpX,bumpY,bumpZ);
 AddSample(i.uv3.z,i.uv3.w,i.uv7.w,triUV,triW,tViewDir,albedoX,albedoY,albedoZ,bumpX,bumpY,bumpZ);
 float3 tangentNormalX=UnpackNormal(bumpX);
 float4 rawNormalY=bumpY;
 float3 tangentNormalZ=UnpackNormal(bumpZ);
 float3 tangentNormalY=UnpackNormal(rawNormalY);
 if(parameters.normal.x<0 ){tangentNormalX.x=-tangentNormalX.x;}
 if(parameters.normal.y<0 ){tangentNormalY.x=-tangentNormalY.x;}
 if(parameters.normal.z>=0){tangentNormalZ.x=-tangentNormalZ.x;}
 float3 worldNormalX=BlendTriplanarNormal(tangentNormalX,parameters.normal.zyx).zyx;
 float3 worldNormalY=BlendTriplanarNormal(tangentNormalY,parameters.normal.xzy).xzy;
 float3 worldNormalZ=BlendTriplanarNormal(tangentNormalZ,parameters.normal);
 surface.albedo=albedoX*triW.x+
                albedoY*triW.y+
                albedoZ*triW.z;
 surface.normal=normalize(
  worldNormalX*triW.x+
  worldNormalY*triW.y+
  worldNormalZ*triW.z
 );
 i.normal=surface.normal;
 float viewDistance=distance(GetCameraPositionWS(),i.worldPos.xyz);
 float opacity=(_fadeEndDis-viewDistance)/(_fadeEndDis-_fadeStartDis);
 clip(opacity);
 float alpha=surface.alpha*saturate(opacity);
 clip(alpha-_cutoff);
 BRDFData brdfData=InitializeBRDFData(
  surface.albedo,surface.metallic,0,surface.smoothness,alpha,false,false
 );
 float oneMinusReflectivity=OneMinusReflectivityMetallic(surface.metallic);
 alpha=1-oneMinusReflectivity+alpha*oneMinusReflectivity;
 brdfData.diffuse*=alpha;
 float4 shadowCoord=ShadowCoordInterpolatorAvailable()
  ?i.shadowCoord:TransformWorldToShadowCoord(i.worldPos.xyz,false);
 Light mainLight=GetMainLight(shadowCoord,i.worldPos.xyz,half4(1,1,1,1),true,false);
 float3 colorRGB=LightingPhysicallyBased(brdfData,mainLight,i.normal,viewDir,true,false);
 InputData inputData=(InputData)0;
 inputData.positionWS=i.worldPos.xyz;
 inputData.normalWS=i.normal;
 inputData.viewDirectionWS=viewDir;
 inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
 #if defined(_ADDITIONAL_LIGHTS)
  #if USE_CLUSTER_LIGHT_LOOP
   [loop]for(uint lightIndex=0;lightIndex<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS);lightIndex++){
    CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
    Light light=GetAdditionalLight(lightIndex,inputData.positionWS,half4(1,1,1,1),true);
    colorRGB+=LightingPhysicallyBased(brdfData,light,i.normal,viewDir,true,false);
   }
  #endif
  uint lightCount=GetAdditionalLightsCount();
  LIGHT_LOOP_BEGIN(lightCount)
   Light light=GetAdditionalLight(lightIndex,inputData.positionWS,half4(1,1,1,1),true);
   colorRGB+=LightingPhysicallyBased(brdfData,light,i.normal,viewDir,true,false);
  LIGHT_LOOP_END
 #endif
 colorRGB+=GlobalIllumination(
  brdfData,(BRDFData)0,0,SampleSH(i.normal),surface.occlusion,
  i.worldPos.xyz,i.normal,viewDir,GetNormalizedScreenSpaceUV(i.pos),false,true
 );
 colorRGB+=surface.emission;
 float4 color=float4(colorRGB,alpha);
 color.rgb=MixFog(color.rgb,i.fogFactor);
 return color;
}