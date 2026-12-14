using System;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Cell centres of a grid over a rectangle (half extents round its middle): at most MaxSamples, no finer than the finest leaf.</summary>
    internal readonly struct SampleGrid
    {
        const int MaxSamples = 4096;

        internal readonly int Nu, Nv;
        internal readonly float Du, Dv;
        readonly Vector2 half;

        internal SampleGrid(Vector2 half, float finestLeaf)
        {
            this.half = half;
            float spacing = Math.Max(finestLeaf, MathF.Sqrt(4 * half.X * half.Y / MaxSamples));
            Nu = Math.Max(1, (int)MathF.Ceiling(2 * half.X / spacing));
            Nv = Math.Max(1, (int)MathF.Ceiling(2 * half.Y / spacing));
            Du = 2 * half.X / Nu;
            Dv = 2 * half.Y / Nv;
        }

        internal float U(int u) => -half.X + Du * (u + 0.5f);

        internal float V(int v) => -half.Y + Dv * (v + 0.5f);
    }
}
