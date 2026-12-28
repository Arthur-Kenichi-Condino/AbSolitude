using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Doc.CodeSamples.Tests.DebuggingScenarios
{
    #region system-update-order-problem
    public partial struct AnchorPositionSystem : ISystem
    {
        public void OnUpdate(ref SystemState state)
        {
            foreach (var localToWorld in
                SystemAPI.Query<RefRO<LocalToWorld>>())
            {
                // If TransformSystemGroup hasn't updated yet,
                // this is the previous frame's position
                float3 worldPos = localToWorld.ValueRO.Position;
                // ... use worldPos for calculations
            }
        }
    }
    #endregion

    #region system-update-order-fix
    [UpdateAfter(typeof(TransformSystemGroup))]
    public partial struct AnchorPositionSystemFixed : ISystem
    {
        public void OnUpdate(ref SystemState state)
        {
            foreach (var localToWorld in
                SystemAPI.Query<RefRO<LocalToWorld>>())
            {
                // TransformSystemGroup has updated at this point,
                // so this is this frame's current position
                float3 worldPos = localToWorld.ValueRO.Position;
                // ... use worldPos for calculations
            }
        }
    }
    #endregion
}
