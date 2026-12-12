using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Double-precision weighted sum of points.</summary>
    internal struct WeightedSum
    {
        double x, y, z;
        internal double Weight;

        internal void Add(Vector3 p, double weight)
        {
            x += p.X * weight;
            y += p.Y * weight;
            z += p.Z * weight;
            Weight += weight;
        }

        internal Vector3 Mean => Weight > 0 ? new Vector3((float)(x / Weight), (float)(y / Weight), (float)(z / Weight)) : Vector3.Zero;
    }
}
