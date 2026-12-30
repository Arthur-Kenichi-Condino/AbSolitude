#include"WorldChunkTerrain.Material.HLSL.Input.cginc"
struct TerrainSurfaceData{
 float3 albedo,emission,normal;
 float alpha,metallic,occlusion,smoothness;
};
struct TerrainSurfaceParameters{
 float3 normal,position;
};