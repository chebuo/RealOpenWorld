using UnityEngine;
using Unity.Entities;

public struct Planet : IComponentData
{
    public float rotSpeed;
    public float size;
}

public class PlanetAuthoring:MonoBehaviour
{
    public float _rotSpeed;
    public float _size;
    class Baker : Baker<PlanetAuthoring>
    {
        public override void Bake(PlanetAuthoring src)
        {
            var data=new Planet()
            {
                rotSpeed=src._rotSpeed,
                size=src._size
            };
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, data);
            AddComponent(entity, default(OrbitChain));
        }
    }
}
