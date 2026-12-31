//  Unity built-in shader source. Copyright (c) 2016 Unity Technologies. MIT license (see license.txt)
#ifndef TERRAIN_ENGINE_INCLUDED
#define TERRAIN_ENGINE_INCLUDED
//  Terrain engine shader helpers
CBUFFER_START(UnityTerrain)
//  trees
float4 _TreeInstanceColor;
float4 _TreeInstanceScale;
float4x4 _TerrainEngineBendTree;
float4 _SquashPlaneNormal;
float _SquashAmount;
CBUFFER_END
//  Tree helpers
float4 _Wind;
//  Expand billboard and modify normal + tangent to fit
inline void ExpandBillboard(in float4x4 mat,inout float4 pos,inout float3 normal,inout float4 tangent){
 //  tangent.w=0 if this is a billboard
 float isBillboard=1.0f-abs(tangent.w);
 //  billboard normal
 float3 norb = normalize(mul(float4(normal, 0), mat)).xyz;
 //  billboard tangent
 float3 tanb = normalize(mul(float4(tangent.xyz, 0.0f), mat)).xyz;
 pos += mul(float4(normal.xy, 0, 0), mat) * isBillboard;
 normal = lerp(normal, norb, isBillboard);
 tangent = lerp(tangent, float4(tanb, -1.0f), isBillboard);
}
float4 Squash(in float4 pos)
{
 // To squash the tree the vertex needs to be moved in the direction
 // of the squash plane. The plane is defined by the the:
 // plane point - point lying on the plane, defined in model space
 // plane normal - _SquashPlaneNormal.xyz
 // we're pushing squashed tree plane in direction of planeNormal by amount of _SquashPlaneNormal.w
 // this squashing has to match logic of tree billboards
 float3 planeNormal = _SquashPlaneNormal.xyz;
 // unoptimized version:
 //float3 planePoint = -planeNormal * _SquashPlaneNormal.w;
 //float3 projectedVertex = pos.xyz + dot(planeNormal, (planePoint - pos)) * planeNormal;
 // optimized version:
 float3 projectedVertex = pos.xyz - (dot(planeNormal.xyz, pos.xyz) + _SquashPlaneNormal.w) * planeNormal;
 pos = float4(lerp(projectedVertex, pos.xyz, _SquashAmount), 1);
 return pos;
}
float4 SmoothCurve( float4 x ) {
 return x * x *( 3.0 - 2.0 * x );
}
float4 TriangleWave( float4 x ) {
 return abs( frac( x + 0.5 ) * 2.0 - 1.0 );
}
float4 SmoothTriangleWave( float4 x ) {
 return SmoothCurve( TriangleWave( x ) );
}
// Detail bending
float4 AnimateVertex(float4 pos, float3 normal, float4 animParams)
{
 // animParams stored in color
 // animParams.x = branch phase
 // animParams.y = edge flutter factor
 // animParams.z = primary factor
 // animParams.w = secondary factor
 float fDetailAmp = 0.1f;
 float fBranchAmp = 0.3f;
 // Phases (object, vertex, branch)
 float fObjPhase = dot(unity_ObjectToWorld._14_24_34, 1);
 float fBranchPhase = fObjPhase + animParams.x;
 float fVtxPhase = dot(pos.xyz, animParams.y + fBranchPhase);
 // x is used for edges; y is used for branches
 float2 vWavesIn = _Time.yy + float2(fVtxPhase, fBranchPhase );
 // 1.975, 0.793, 0.375, 0.193 are good frequencies
 float4 vWaves = (frac( vWavesIn.xxyy * float4(1.975, 0.793, 0.375, 0.193) ) * 2.0 - 1.0);
 vWaves = SmoothTriangleWave( vWaves );
 float2 vWavesSum = vWaves.xz + vWaves.yw;
 // Edge (xz) and branch bending (y)
 float3 bend = animParams.y * fDetailAmp * normal.xyz;
 bend.y = animParams.w * fBranchAmp;
 pos.xyz += ((vWavesSum.xyx * bend) + (_Wind.xyz * vWavesSum.y * animParams.w)) * _Wind.w;
 // Primary bending
 // Displace position
 pos.xyz += animParams.z * _Wind.xyz;
 return pos;
}
#endif
