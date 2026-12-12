using System;
using System.Collections.Generic;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Update class per cell and coefficients per class. An air cell with K air neighbours and boundary factor
    /// g = lambda / 2 * (its zone's beta per solid face + 1 per halo face) updates as
    /// p+ = ((2 - K lambda^2) p + lambda^2 sum(neighbour p) + (g - 1) p-) / (1 + g). Solid cells stay zero.
    /// </summary>
    internal sealed class WaveClasses
    {
        internal const ushort Solid = 0, Interior = 1;

        internal readonly ushort[] OfCell;
        internal readonly float[] Self, Neighbour, Previous;

        readonly Dictionary<long, ushort> classOfShape = new Dictionary<long, ushort>();
        readonly List<(int Air, float G)> shapes = new List<(int, float)> { (0, 0f), (6, 0f) };

        internal WaveClasses(int[] zoneOfCell, WaveBox box, float[] beta, float courant)
        {
            OfCell = new ushort[zoneOfCell.Length];
            int[] faces = { 1, -1, box.SizeX, -box.SizeX, box.SizeX * box.SizeY, -box.SizeX * box.SizeY };
            for (int i = 0; i < zoneOfCell.Length; i++)
                if (zoneOfCell[i] >= 0) OfCell[i] = ClassOf(zoneOfCell, i, faces, beta, courant);
            Self = new float[shapes.Count];
            Neighbour = new float[shapes.Count];
            Previous = new float[shapes.Count];
            float lambda2 = courant * courant;
            for (int c = Interior; c < shapes.Count; c++)
            {
                float scale = 1 / (1 + shapes[c].G);
                Self[c] = (2 - shapes[c].Air * lambda2) * scale;
                Neighbour[c] = lambda2 * scale;
                Previous[c] = (shapes[c].G - 1) * scale;
            }
        }

        ushort ClassOf(int[] zoneOfCell, int cell, int[] faces, float[] beta, float courant)
        {
            int air = 0, solid = 0;
            foreach (int face in faces)
            {
                int next = zoneOfCell[cell + face];
                if (next >= 0) air++;
                else if (next == WaveSolidity.Solid) solid++;
            }
            if (air == 6) return Interior;
            int zone = zoneOfCell[cell];
            long key = ((long)zone * 7 + solid) * 7 + air;
            if (classOfShape.TryGetValue(key, out ushort known)) return known;
            float g = courant / 2 * (solid * WallAdmittance(beta[zone]) + (6 - air - solid));
            var added = (ushort)shapes.Count;
            classOfShape.Add(key, added);
            shapes.Add((air, g));
            return added;
        }

        static float WallAdmittance(float beta) => beta > 0 ? Math.Min(beta, 1f) : 0f;
    }
}
