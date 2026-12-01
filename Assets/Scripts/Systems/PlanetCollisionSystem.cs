// using Unity.Burst;
// using Unity.Entities;
// using Unity.Collections;
// using Unity.Physics;
// using Unity.Physics.Systems;

// [UpdateInGroup(typeof(FixedStepSimulationSystemGroup))]
// [UpdateAfter(typeof(PhysicsSimulationGroup))]
// public partial struct PlanetCollisionSystem : ISystem
// {
//     // 衝突したEntityのペア
//     public struct CollisionPair
//     {
//         public Entity EntityA;
//         public Entity EntityB;
//     }

//     // CollisionEventsを取得するJob
//     [BurstCompile]
//     public struct CollisionJob : ICollisionEventsJob
//     {
//         public NativeQueue<CollisionPair>.ParallelWriter Pairs;

//         public void Execute(CollisionEvent collisionEvent)
//         {
//             Pairs.Enqueue(new CollisionPair
//             {
//                 EntityA = collisionEvent.EntityA,
//                 EntityB = collisionEvent.EntityB
//             });
//         }
//     }

//     public void OnUpdate(ref SystemState state)
//     {
//         var pairs = new NativeQueue<CollisionPair>(Allocator.TempJob);

//         // 物理演算の衝突イベントを取得
//         var jobHandle = new CollisionJob
//         {
//             Pairs = pairs.AsParallelWriter()
//         }.Schedule(
//             SystemAPI.GetSingleton<SimulationSingleton>(),
//             state.Dependency
//         );

//         // Jobの完了を待つ
//         jobHandle.Complete();

//         // 衝突したEntityを取得
//         while (pairs.TryDequeue(out var pair))
//         {
//             UnityEngine.Debug.Log(
//                 $"Collision: {pair.EntityA.Index} <-> {pair.EntityB.Index}"
//             );
//         }

//         pairs.Dispose();
//     }
// }