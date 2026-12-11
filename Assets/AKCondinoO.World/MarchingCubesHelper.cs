using AKCondinoO.Bootstrap;
using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using static AKCondinoO.World.BiomesConfigurationSnapshot;
using static AKCondinoO.World.MarchingCubes.MarchingCubesCore;
using static AKCondinoO.World.WorldChunkManagerConst;
namespace AKCondinoO.World.MarchingCubes{
    internal static class MarchingCubesHelper{
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryFindSurfaceTopDown(
         Vector3Int vCoord,
         Vector2Int cCoord,
         int startY,
         int bottomY,
         out Vector3 hitPoint,
         out Vector3 normal,
         float isoLevel=-50.0f,
         bool upwardsNormal=true
        ){
         return TryFindSurfaceHeight(
          vCoord,
          cCoord,
          startY,
          bottomY,
          out hitPoint,
          out normal,
          isoLevel,
          true,
          upwardsNormal
         );
        }
        internal static float GetMarchingSurfaceHeight(Vector3 worldPos,float isoLevel=-50f,bool upwardsNormal=false){
         var gridPos=worldPos+new Vector3(Width/2f,0,Depth/2f);
         gridPos.y=Height-1;
         var cCoord=vecPosTocCoord(gridPos);
         var vCoord=vecPosTovCoord(gridPos);
         return GetMarchingSurfaceHeight(cCoord,vCoord,isoLevel,upwardsNormal);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static float GetMarchingSurfaceHeight(
         Vector2Int cCoord,
         Vector3Int vCoord,
         float isoLevel=-50.0f,
         bool upwardsNormal=false
        ){
         if(!TryFindSurfaceHeight(
          vCoord,
          cCoord,
          Height-1,
          0,
          out Vector3 surface,
          out _,
          isoLevel,
          true,
          upwardsNormal
         )){
          return 0f;
         }
         return surface.y;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryFindSurfaceHeight(
         Vector3Int vCoord,
         Vector2Int cCoord,
         int startY,
         int bottomY,
         out Vector3 hitPoint,
         out Vector3 normal,
         float isoLevel=-50.0f,
         bool useFallback=true,
         bool upwardsNormal=false
        ){
         hitPoint=default;
         normal=default;
         var startCoord=new Vector3Int(vCoord.x,startY,vCoord.z);
         var sampleInput=new SampleContext(startCoord,cCoord);
         var sampleDensityContext=new SampleDensityContext(sampleInput);
         SampleTerrainHeight(ref sampleDensityContext,out double terrainDensityStartHeight);
         double heightValue=sampleDensityContext.heightValue;
         float terrainSmoothingHeight=(float)(terrainDensityStartHeight-heightValue);
         float surfaceEstimate=(float)(
          heightValue+
          terrainSmoothingHeight*(isoLevel/100f)
         );
         int y=Mathf.FloorToInt(surfaceEstimate);
         if(y>=bottomY&&y+1<=startY&&TryGetSurface(y,out hitPoint,out normal)){
          return true;
         }
         if(useFallback){
          sampleDensityContext=new SampleDensityContext(sampleInput);
          double prevDensity=SampleDensity(ref sampleDensityContext,out _);
          for(y=startY-1;y>=bottomY;y--){
           var coord=new Vector3Int(vCoord.x,y,vCoord.z);
           var context=new SampleDensityContext(
            new SampleContext(coord,cCoord)
           ){
            hasHeight=sampleDensityContext.hasHeight,
            heightValue=sampleDensityContext.heightValue,
           };
           double d=SampleDensity(ref context,out _);
           bool prevInside=(-prevDensity<isoLevel);
           bool currInside=(-d<isoLevel);
           if(prevInside!=currInside){
            if(TryGetSurface(y,out hitPoint,out normal,(float)d,(float)prevDensity,true)){
             return true;
            }
           }
           prevDensity=d;
          }
         }
         hitPoint=default;
         return false;
            bool TryGetSurface(
             int surfaceY,
             out Vector3 surface,
             out Vector3 normal,
             float density0=0f,
             float density1=0f,
             bool hasDensities=false
            ){
             normal=default;
             if(!hasDensities){
              sampleDensityContext.SetvCoordY(surfaceY);
              density0=SampleDensity(ref sampleDensityContext,heightValue);
              sampleDensityContext.SetvCoordY(surfaceY+1);
              density1=SampleDensity(ref sampleDensityContext,heightValue);
             }
             if((-density0<isoLevel)==(-density1<isoLevel)){
              surface=default;
              return false;
             }
             var coord=new Vector3Int(vCoord.x,surfaceY,vCoord.z);
             if(upwardsNormal){
              sampleDensityContext.SetvCoordY(surfaceY);
              SampleNormalContext normalContext=default;
              SampleNormalContext.Build(
               coord,cCoord,
               ref sampleDensityContext,
               ref normalContext
              );
              normal=-SampleNormal(ref normalContext);
              if(Vector3.Dot(normal,Vector3.up)<=0f){
               normal=default;
               surface=default;
               return false;
              }
             }
             surface=GetInterpolatedSurface(
              cCoord,
              coord,
              new(vCoord.x,surfaceY+1,vCoord.z),
              density0,
              density1,
              isoLevel
             );
             return true;
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static Vector3 GetInterpolatedSurface(
         Vector2Int cCoord,
         Vector3Int vCoord0,
         Vector3Int vCoord1,
         float density0,
         float density1,
          float isoLevel=-50.0f
        ){
         Vector3 interpolation=InterpolateVertex(
          new Vector3(vCoord0.x,vCoord0.y,vCoord0.z),
          new Vector3(vCoord1.x,vCoord1.y,vCoord1.z),
          -density0,
          -density1,
          isoLevel
         );
         Vector2Int cnkRgn=cCoordTocnkRgn(cCoord);
         return interpolation+new Vector3(0.5f,0f,0.5f)-new Vector3(Width/2f,0f,Depth/2f)
          +new Vector3(cnkRgn.x,0,cnkRgn.y);
        }
    }
}