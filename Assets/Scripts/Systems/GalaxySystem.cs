using Unity.Burst;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;
using Unity.Collections;

partial struct GalaxySystem : ISystem
{
    private const int MaxSpawnCount=1000;

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var ecb=SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged);
        

        foreach(var (transform,planet,galaxy,spawnCounter,entity) in SystemAPI.Query<RefRW<LocalTransform>,RefRO<Planet>,RefRO<Galaxy>,RefRW<SpawnCounter>>().WithEntityAccess().WithNone<InitializeTag>())
        {
            if(SystemAPI.HasComponent<InitializeTag>(entity))continue;
            if (galaxy.ValueRO.depth >= galaxy.ValueRO.maxDepth)
            {
                ecb.AddComponent<InitializeTag>(entity);
                continue;
            }
            int totalCount=galaxy.ValueRO.galaxyNum+galaxy.ValueRO.planetNum;
            int startIndex=spawnCounter.ValueRO.spawnedCount;
            int endIndex=math.min(startIndex+MaxSpawnCount,totalCount);
            if(startIndex>=endIndex)
            {
                ecb.AddComponent<InitializeTag>(entity);
                continue;
            }
            for(int i = startIndex; i < endIndex; i++)
            {
                uint seed=math.hash(new uint3(
                (uint)entity.Index,
                (uint)entity.Version,
                (uint)i
                ));
                var random=Random.CreateFromIndex(seed);
                Entity satellite;
                if(i<galaxy.ValueRO.galaxyNum)
                {
                    satellite=ecb.Instantiate(galaxy.ValueRO.galaxy);
                    var childGalaxy=galaxy.ValueRO;
                    var childPlanet=planet.ValueRO;
                    childGalaxy.depth++;
                    childPlanet.size=random.NextFloat(50,childPlanet.size);
                    ecb.SetComponent(satellite,childGalaxy);
                    ecb.SetComponent(satellite,childPlanet);
                }
                else
                {
                    satellite=ecb.Instantiate(galaxy.ValueRO.planet);
                    var childPlanet=planet.ValueRO;
                    childPlanet.size=random.NextFloat(1,childPlanet.size*0.7f);
                    ecb.SetComponent(satellite,childPlanet);
                }
                float baseAngle=math.PI*2*i/(galaxy.ValueRO.galaxyNum+galaxy.ValueRO.planetNum);
                float height=random.NextFloat(-planet.ValueRO.size/4,planet.ValueRO.size/4*3);
                float angle=baseAngle+random.NextFloat(-1,1);
                float radius=planet.ValueRO.size/2+random.NextFloat(planet.ValueRO.size/30,planet.ValueRO.size*300);
                
                float parentScale=math.max(planet.ValueRO.size,0.001f);
                float inverseScale=1f/parentScale;
                float localHeight=height*inverseScale;
                float localRadius=radius*inverseScale;
                float3 pos=new float3(math.cos(angle)*localRadius,localHeight,math.sin(angle)*localRadius);
                ecb.AddComponent(satellite,new PostTransformMatrix
                {
                    Value=float4x4.Scale(inverseScale)
                });
                ecb.SetComponent(satellite,LocalTransform.FromPosition(pos));
                ecb.AddComponent(satellite,new Parent
                {
                    Value=entity
                });

                
            }
            spawnCounter.ValueRW.spawnedCount=endIndex;
            if(endIndex>=totalCount)ecb.AddComponent<InitializeTag>(entity);
        }
    }
}