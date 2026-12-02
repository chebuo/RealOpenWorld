using Unity.Entities;
using UnityEngine;

public struct SpawnCounter : IComponentData
{
    public int spawnedCount;
}

public class SpawnCounterAuthoring : MonoBehaviour
{
    public int _spawnedCount;
    public class Baker : Baker<SpawnCounterAuthoring>
    {
        public override void Bake(SpawnCounterAuthoring src)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);

            AddComponent(entity, new SpawnCounter
            {
                spawnedCount = src._spawnedCount
            });
        }
    }
}