using Unity.Burst;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;
using Unity.Collections;

partial struct PlanetSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        float deltaTime=SystemAPI.Time.DeltaTime;

        foreach(var (transform,planet) in SystemAPI.Query<RefRW<LocalTransform>,RefRO<Planet>>())
        {
            transform.ValueRW.Scale= planet.ValueRO.size;
            quaternion rot =quaternion.AxisAngle(math.up(),planet.ValueRO.rotSpeed*deltaTime);
            transform.ValueRW.Rotation=math.mul(transform.ValueRO.Rotation,rot);
        }
    }
}