using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

partial struct PlanetSystem : ISystem
{
    // Pure planet chunks update once every UpdateStride frames (1 = every frame).
    // Skipping a chunk before calling GetNativeArray keeps its ChangeVersion untouched,
    // which skips LocalToWorld, RenderBounds, GPU upload, and chunk updates for that frame.
    private const int PlanetUpdateStride = 4;

    private EntityQuery m_Query;
    private ComponentTypeHandle<LocalTransform> m_TransformHandle;
    private ComponentTypeHandle<Planet> m_PlanetHandle;
    private ComponentTypeHandle<OrbitChain> m_OrbitHandle;
    private ComponentTypeHandle<Galaxy> m_GalaxyHandle;
    private int m_FrameIndex;

    public void OnCreate(ref SystemState state)
    {
        m_Query = SystemAPI.QueryBuilder()
            .WithAllRW<LocalTransform>()
            .WithAll<Planet, OrbitChain>()
            .Build();

        m_TransformHandle = state.GetComponentTypeHandle<LocalTransform>(false);
        m_PlanetHandle = state.GetComponentTypeHandle<Planet>(true);
        m_OrbitHandle = state.GetComponentTypeHandle<OrbitChain>(true);
        m_GalaxyHandle = state.GetComponentTypeHandle<Galaxy>(true);
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        m_TransformHandle.Update(ref state);
        m_PlanetHandle.Update(ref state);
        m_OrbitHandle.Update(ref state);
        m_GalaxyHandle.Update(ref state);

        var job = new PlanetOrbitUpdateJob
        {
            ElapsedTime = (float)SystemAPI.Time.ElapsedTime,
            FrameIndex = m_FrameIndex++,
            UpdateStride = PlanetUpdateStride,
            TransformHandle = m_TransformHandle,
            PlanetHandle = m_PlanetHandle,
            OrbitHandle = m_OrbitHandle,
            GalaxyHandle = m_GalaxyHandle
        };

        state.Dependency = job.ScheduleParallel(m_Query, state.Dependency);
    }
}

[BurstCompile]
partial struct PlanetOrbitUpdateJob : IJobChunk
{
    public float ElapsedTime;
    public int FrameIndex;
    public int UpdateStride;

    public ComponentTypeHandle<LocalTransform> TransformHandle;
    [ReadOnly] public ComponentTypeHandle<Planet> PlanetHandle;
    [ReadOnly] public ComponentTypeHandle<OrbitChain> OrbitHandle;
    [ReadOnly] public ComponentTypeHandle<Galaxy> GalaxyHandle;

    public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
    {
        // Always update Galaxy chunks every frame; throttle pure-planet chunks by stride.
        if (UpdateStride > 1 && !chunk.Has(ref GalaxyHandle))
        {
            if ((unfilteredChunkIndex % UpdateStride) != (FrameIndex % UpdateStride))
                return;
        }

        // Only acquire writable LocalTransform array after passing the stride check
        // so skipped chunks do NOT bump ChangeVersion.
        var transforms = chunk.GetNativeArray(ref TransformHandle);
        var planets = chunk.GetNativeArray(ref PlanetHandle);
        var orbits = chunk.GetNativeArray(ref OrbitHandle);

        int count = chunk.Count;
        for (int i = 0; i < count; i++)
        {
            var transform = transforms[i];
            var planet = planets[i];
            var orbit = orbits[i];

            if (orbit.Depth >= 1)
            {
                transform.Position = orbit.EvaluatePosition(ElapsedTime, out float accumAngle);
                transform.Rotation = quaternion.RotateY(accumAngle + planet.rotSpeed * ElapsedTime);
            }
            else
            {
                transform.Rotation = quaternion.RotateY(planet.rotSpeed * ElapsedTime);
            }

            transforms[i] = transform;
        }
    }
}
