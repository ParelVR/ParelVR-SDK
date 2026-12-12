using System;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>One zone's wave grid: its cell lattice and each cell's update class, plus the scheme's time step.</summary>
    internal sealed class WaveGrid
    {
        internal const float SpeedOfSound = 343f;

        /// <summary>Courant number just under the rectilinear scheme's stability limit 1/sqrt(3).</summary>
        internal static readonly float Courant = 0.999f / MathF.Sqrt(3f);

        internal readonly WaveBox Box;
        internal readonly WaveClasses Classes;

        WaveGrid(WaveBox box, WaveClasses classes)
        {
            Box = box;
            Classes = classes;
        }

        internal static WaveGrid Build(RoomSpace space, RoomZoning zoning, int zone, WaveBox box, float[] beta)
        {
            var zones = WaveSolidity.ZonesOfCells(space, zoning, box, zone);
            return new WaveGrid(box, new WaveClasses(zones, box, beta, Courant));
        }

        internal static double TimeStepFor(float cell) => Courant * (double)cell / SpeedOfSound;

        internal double TimeStep => TimeStepFor(Box.Cell);

        internal int StepsFor(double seconds) => (int)Math.Ceiling(seconds / TimeStep);

        /// <summary>The cell holding the point when it is air, else the nearest air cell of its 26 neighbours; -1 if none or outside.</summary>
        internal int AirCellNear(Vector3 point)
        {
            var u = (point - Box.Min) / Box.Cell;
            int x = (int)MathF.Floor(u.X) + 1, y = (int)MathF.Floor(u.Y) + 1, z = (int)MathF.Floor(u.Z) + 1;
            if (x < 1 || y < 1 || z < 1 || x > Box.CountX || y > Box.CountY || z > Box.CountZ) return -1;
            int own = Box.Index(x, y, z);
            if (Classes.OfCell[own] != WaveClasses.Solid) return own;
            int best = -1;
            float bestDistance = float.PositiveInfinity;
            for (int k = 0; k < 27; k++)
            {
                int cell = Box.Index(x + k % 3 - 1, y + k / 3 % 3 - 1, z + k / 9 - 1);
                float distance = Vector3.DistanceSquared(Box.CentreOf(cell), point);
                if (Classes.OfCell[cell] == WaveClasses.Solid || distance >= bestDistance) continue;
                best = cell;
                bestDistance = distance;
            }
            return best;
        }
    }
}
