using System;
using System.Numerics;
using System.Threading.Tasks;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// What each cell of a wave grid holds: the zone of its air, Solid when at least 4 of its 8 octant centres lie outside
    /// kept space (solid or dropped leaves), or Halo. Points outside the tree are air.
    /// </summary>
    internal static class WaveSolidity
    {
        internal const int Solid = -1, Halo = -2;
        const int SolidOctants = 4;

        static readonly Vector3[] Octants = MakeOctants();

        /// <summary>Per cell index of the box: zone, Solid or Halo. Air the tree has no zone for takes fallbackZone.</summary>
        internal static int[] ZonesOfCells(RoomSpace space, RoomZoning zoning, WaveBox box, int fallbackZone)
        {
            var zones = new int[box.SizeX * box.SizeY * box.SizeZ];
            Array.Fill(zones, Halo);
            Parallel.For(1, box.SizeZ - 1, z =>
            {
                for (int y = 1; y <= box.CountY; y++)
                    for (int x = 1; x <= box.CountX; x++)
                        zones[box.Index(x, y, z)] = CellZone(space, zoning, box.Corner(x, y, z), box.Cell, fallbackZone);
            });
            return zones;
        }

        static int CellZone(RoomSpace space, RoomZoning zoning, Vector3 corner, float cell, int fallbackZone)
        {
            int solid = 0, zone = -1;
            foreach (var octant in Octants)
            {
                int leaf = space.Tree.LeafAt(corner + octant * cell);
                if (leaf < 0) continue;
                if (!space.Kept[leaf]) solid++;
                else if (zone < 0) zone = zoning.ZoneOfLeaf[leaf];
            }
            if (solid >= SolidOctants) return Solid;
            return zone >= 0 ? zone : fallbackZone;
        }

        static Vector3[] MakeOctants()
        {
            var octants = new Vector3[8];
            for (int k = 0; k < 8; k++)
                octants[k] = new Vector3((k & 1) != 0 ? 0.75f : 0.25f, (k & 2) != 0 ? 0.75f : 0.25f, (k & 4) != 0 ? 0.75f : 0.25f);
            return octants;
        }
    }
}
