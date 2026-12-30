#include"WorldChunkTerrain.Material.HLSL.Output.cginc"
float3 CalculateWorldBitangent(float3 normalWS,float3 tangentWS,float tangentSign){
 return cross(normalWS,tangentWS)*(tangentSign*GetOddNegativeScale());
}
struct TriplanarUVs{
 float2 x,y,z;
};
TriplanarUVs GetTriplanarUVs(TerrainSurfaceParameters surfaceParameters){
 TriplanarUVs triplanarUVs;
 float3 scaledPosition=surfaceParameters.position*_scale;
 triplanarUVs.x=scaledPosition.zy;
 triplanarUVs.y=scaledPosition.xz;
 triplanarUVs.z=scaledPosition.xy;
 if(surfaceParameters.normal.x<0 ){triplanarUVs.x.x=-triplanarUVs.x.x;}
 if(surfaceParameters.normal.y<0 ){triplanarUVs.y.x=-triplanarUVs.y.x;}
 if(surfaceParameters.normal.z>=0){triplanarUVs.z.x=-triplanarUVs.z.x;}
 triplanarUVs.x.y+=0.5;
 triplanarUVs.z.x+=0.5;
 return triplanarUVs;
}
float3 GetTriplanarWeights(TerrainSurfaceParameters surfaceParameters,float heightX,float heightY,float heightZ){
 float3 projectionWeights=abs(surfaceParameters.normal);
 projectionWeights=saturate(projectionWeights-.5);
 projectionWeights*=lerp(1,float3(heightX,heightY,heightZ),.5);
 projectionWeights=pow(projectionWeights,8);
 return projectionWeights/(projectionWeights.x+projectionWeights.y+projectionWeights.z);
}
float3 BlendProjectedNormal(float3 mappedNormal,float3 surfaceNormal){
 float3 n;
 n.xy=mappedNormal.xy+surfaceNormal.xy;
 n.z=mappedNormal.z*surfaceNormal.z;
 return n;
}