using Unity.Burst;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;

partial struct GalaxySystem : ISystem
{
    private const int MaxTotalSpawnPerFrame = 5000;

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
            .CreateCommandBuffer(state.WorldUnmanaged);

        float elapsedTime = (float)SystemAPI.Time.ElapsedTime;
        int remainingBudget = MaxTotalSpawnPerFrame;

        foreach (var (transform, planet, galaxy, spawnCounter, orbit, entity) in
            SystemAPI.Query<RefRO<LocalTransform>, RefRO<Planet>, RefRO<Galaxy>, RefRW<SpawnCounter>, RefRO<OrbitChain>>()
                .WithEntityAccess()
                .WithNone<InitializeTag>())
        {
            if (galaxy.ValueRO.depth >= galaxy.ValueRO.maxDepth)
            {
                ecb.AddComponent<InitializeTag>(entity);
                continue;
            }

            int totalCount = galaxy.ValueRO.galaxyNum + galaxy.ValueRO.planetNum;
            int startIndex = spawnCounter.ValueRO.spawnedCount;
            if (startIndex >= totalCount)
            {
                ecb.AddComponent<InitializeTag>(entity);
                continue;
            }

            if (remainingBudget <= 0)
            {
                break;
            }

            // Apply initial root galaxy scale once (avoids writing Scale every frame in PlanetSystem).
            if (startIndex == 0 && orbit.ValueRO.Depth == 0)
            {
                ecb.SetComponent(entity, LocalTransform.FromPositionRotationScale(
                    transform.ValueRO.Position,
                    transform.ValueRO.Rotation,
                    planet.ValueRO.size));
            }

            int endIndex = math.min(startIndex + remainingBudget, totalCount);
            int spawnedThisGalaxy = endIndex - startIndex;
            remainingBudget -= spawnedThisGalaxy;

            OrbitChain baseChildOrbit = orbit.ValueRO;
            if (baseChildOrbit.Depth == 0)
            {
                baseChildOrbit.RootPos = transform.ValueRO.Position;
            }

            int nextDepth = math.min(baseChildOrbit.Depth + 1, 3);
            float parentSize = planet.ValueRO.size;
            float parentRotSpeed = planet.ValueRO.rotSpeed;

            for (int i = startIndex; i < endIndex; i++)
            {
                uint seed = math.hash(new uint3(
                    (uint)entity.Index,
                    (uint)entity.Version,
                    (uint)i));
                var random = Random.CreateFromIndex(seed);

                Entity satellite;
                Planet childPlanet = planet.ValueRO;
                if (i < galaxy.ValueRO.galaxyNum)
                {
                    satellite = ecb.Instantiate(galaxy.ValueRO.galaxy);
                    var childGalaxy = galaxy.ValueRO;
                    childGalaxy.depth++;
                    childPlanet.size = random.NextFloat(50f, childPlanet.size);
                    ecb.SetComponent(satellite, childGalaxy);
                    ecb.SetComponent(satellite, childPlanet);
                }
                else
                {
                    satellite = ecb.Instantiate(galaxy.ValueRO.planet);
                    childPlanet.size = random.NextFloat(1f, childPlanet.size * 0.7f);
                    ecb.SetComponent(satellite, childPlanet);
                }

                float baseAngle = math.PI * 2f * i / totalCount;
                float height = random.NextFloat(-parentSize / 4f, parentSize / 4f * 3f);
                float angle = baseAngle + random.NextFloat(-1f, 1f);
                float radius = parentSize / 2f + random.NextFloat(parentSize / 30f, parentSize * 300f);
                float3 localOffset = new float3(math.cos(angle) * radius, height, math.sin(angle) * radius);

                OrbitChain childOrbit = baseChildOrbit;
                childOrbit.Depth = nextDepth;
                if (baseChildOrbit.Depth == 0)
                {
                    childOrbit.Offset1 = localOffset;
                    childOrbit.Speeds.x = parentRotSpeed;
                }
                else if (baseChildOrbit.Depth == 1)
                {
                    childOrbit.Offset2 = localOffset;
                    childOrbit.Speeds.y = parentRotSpeed;
                }
                else if (baseChildOrbit.Depth == 2)
                {
                    childOrbit.Offset3 = localOffset;
                    childOrbit.Speeds.z = parentRotSpeed;
                }
                else
                {
                    childOrbit.Offset3 += localOffset;
                }

                float3 worldPos = childOrbit.EvaluatePosition(elapsedTime, out float accumAngle);
                quaternion initialRot = quaternion.RotateY(accumAngle + childPlanet.rotSpeed * elapsedTime);

                // Flat world-space entity: no Parent and no PostTransformMatrix.
                ecb.SetComponent(satellite, childOrbit);
                ecb.SetComponent(satellite, LocalTransform.FromPositionRotationScale(worldPos, initialRot, childPlanet.size));
            }

            spawnCounter.ValueRW.spawnedCount = endIndex;
            if (endIndex >= totalCount)
            {
                ecb.AddComponent<InitializeTag>(entity);
            }
        }
    }
}
