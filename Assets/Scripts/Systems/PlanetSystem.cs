using Unity.Burst;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;

partial struct PlanetSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        float deltaTime=SystemAPI.Time.DeltaTime;

        var job=new PlanetRotationJob
        {
            DeltaTime=deltaTime
        };
        state.Dependency=job.ScheduleParallel(state.Dependency);
    }
}

[BurstCompile]
partial struct PlanetRotationJob:IJobEntity
{
    public float DeltaTime;
    private void Execute(ref LocalTransform transform,in Planet planet)
    {
        transform.Scale=planet.size;
        quaternion rot=quaternion.AxisAngle(math.up(),planet.rotSpeed*DeltaTime);
        transform.Rotation=math.mul(transform.Rotation,rot);
    }
}