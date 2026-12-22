using Unity.Entities;
using Unity.Mathematics;

public struct OrbitChain : IComponentData
{
    public float3 RootPos;
    public float3 Offset1;
    public float3 Offset2;
    public float3 Offset3;
    public float3 Speeds;
    public int Depth;

    public static float3 RotateY(float3 v, float angle)
    {
        math.sincos(angle, out float s, out float c);
        return new float3(v.x * c + v.z * s, v.y, -v.x * s + v.z * c);
    }

    public readonly float3 EvaluatePosition(float elapsedTime, out float accumAngle)
    {
        float3 pos = RootPos;
        accumAngle = 0f;

        if (Depth >= 1)
        {
            accumAngle += Speeds.x * elapsedTime;
            pos += RotateY(Offset1, accumAngle);
        }
        if (Depth >= 2)
        {
            accumAngle += Speeds.y * elapsedTime;
            pos += RotateY(Offset2, accumAngle);
        }
        if (Depth >= 3)
        {
            accumAngle += Speeds.z * elapsedTime;
            pos += RotateY(Offset3, accumAngle);
        }

        return pos;
    }
}
