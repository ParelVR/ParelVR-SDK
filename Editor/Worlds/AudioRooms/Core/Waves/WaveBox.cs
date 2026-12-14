using System;
using System.Numerics;
using ParelVR.WorldSDK;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// The cell lattice of one zone's wave grid: the box of the zone and its opening-linked zones grown by a wall margin,
    /// clipped to the zone's box grown by the reach, aligned to the tree origin. Indices include a one-cell halo around the
    /// counted cells, so cell (1, 1, 1) is the first counted one.
    /// </summary>
    internal readonly struct WaveBox
    {
        /// <summary>Cells past the air bounds, so the walls round the air lie in the grid.</summary>
        const int WallMargin = 2;

        internal readonly Vector3 Min;
        internal readonly float Cell;
        internal readonly int CountX, CountY, CountZ;

        WaveBox(Vector3 origin, Vector3 min, Vector3 max, float cell)
        {
            var low = Floor((min - origin) / cell);
            var high = Ceiling((max - origin) / cell);
            Min = origin + low * cell;
            Cell = cell;
            CountX = Math.Max(1, (int)(high.X - low.X));
            CountY = Math.Max(1, (int)(high.Y - low.Y));
            CountZ = Math.Max(1, (int)(high.Z - low.Z));
        }

        internal static WaveBox For(RoomSpace space, RoomZoning zoning, int zone, ParelAudioRoomsSettings.Waves settings)
        {
            var own = zoning.Zones[zone];
            Vector3 min = own.Min, max = own.Max;
            foreach (var opening in zoning.Openings)
            {
                if (opening.A != zone && opening.B != zone) continue;
                var linked = zoning.Zones[opening.A == zone ? opening.B : opening.A];
                min = Vector3.Min(min, linked.Min);
                max = Vector3.Max(max, linked.Max);
            }
            var margin = new Vector3(WallMargin * settings.cell);
            var reach = new Vector3(settings.reach);
            min = Vector3.Max(min - margin, own.Min - reach);
            max = Vector3.Min(max + margin, own.Max + reach);
            return new WaveBox(space.Tree.Origin, min, max, settings.cell);
        }

        internal long Cells => (long)CountX * CountY * CountZ;

        internal int SizeX => CountX + 2;
        internal int SizeY => CountY + 2;
        internal int SizeZ => CountZ + 2;

        internal int Index(int x, int y, int z) => x + SizeX * (y + SizeY * z);

        internal Vector3 Corner(int x, int y, int z) => Min + new Vector3(x - 1, y - 1, z - 1) * Cell;

        internal Vector3 CentreOf(int index)
        {
            int x = index % SizeX, y = index / SizeX % SizeY, z = index / (SizeX * SizeY);
            return Corner(x, y, z) + new Vector3(Cell / 2);
        }

        static Vector3 Floor(Vector3 v) => new Vector3(MathF.Floor(v.X), MathF.Floor(v.Y), MathF.Floor(v.Z));

        static Vector3 Ceiling(Vector3 v) => new Vector3(MathF.Ceiling(v.X), MathF.Ceiling(v.Y), MathF.Ceiling(v.Z));
    }
}
