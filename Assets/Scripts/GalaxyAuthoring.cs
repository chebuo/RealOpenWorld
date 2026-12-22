using UnityEngine;
using Unity.Entities;

public struct Galaxy : IComponentData
{
    public int galaxyNum;
    public int planetNum;
    public Entity galaxy;
    public Entity planet;
    public int depth;
    public int maxDepth;
}

public class GalaxyAuthoring:MonoBehaviour
{
    public int _galaxyNum;
    public int _planetNum;
    public GameObject _galaxy;
    public GameObject _planet;
    public int _depth;
    public int _maxDepth;
    class Baker : Baker<GalaxyAuthoring>
    {
        public override void Bake(GalaxyAuthoring src)
        {
            var data=new Galaxy()
            {
                galaxyNum=src._galaxyNum,
                planetNum=src._planetNum,
                galaxy=GetEntity(src._galaxy, TransformUsageFlags.Dynamic),
                planet=GetEntity(src._planet, TransformUsageFlags.Dynamic),
                depth=src._depth,
                maxDepth=src._maxDepth,
            };
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, data);
            AddComponent(entity, new SpawnCounter { spawnedCount = 0 });
        }
    }
}
