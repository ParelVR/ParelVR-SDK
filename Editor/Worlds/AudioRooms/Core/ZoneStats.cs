using System.Collections.Generic;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Per-zone volume, bounds, centre and flags from the kept leaves.</summary>
    internal static class ZoneStats
    {
        internal static RoomZone[] Measure(RoomTree tree, bool[] kept, int[] zone, List<int> forcedOfZone, List<bool> openOfZone, IReadOnlyList<ForcedRoom> rooms)
        {
            int count = forcedOfZone.Count;
            var zones = new RoomZone[count];
            var centre = new WeightedSum[count];
            for (int z = 0; z < count; z++)
            {
                zones[z].Min = new Vector3(float.PositiveInfinity);
                zones[z].Max = new Vector3(float.NegativeInfinity);
                zones[z].Forced = forcedOfZone[z] >= 0;
                zones[z].ForcedOutdoors = forcedOfZone[z] >= 0 && rooms[forcedOfZone[z]].Outdoors;
                zones[z].Open = openOfZone[z];
            }
            for (int i = 0; i < tree.LeafCount; i++)
            {
                if (!kept[i]) continue;
                int z = zone[i];
                var corner = tree.Corner(i);
                zones[z].Min = Vector3.Min(zones[z].Min, corner);
                zones[z].Max = Vector3.Max(zones[z].Max, corner + new Vector3(tree.Edge(i)));
                zones[z].TouchesBounds |= TouchesRoot(tree, i);
                centre[z].Add(tree.Centre(i), tree.Volume(i));
            }
            for (int z = 0; z < count; z++)
            {
                zones[z].Volume = (float)centre[z].Weight;
                zones[z].Centre = centre[z].Mean;
            }
            return zones;
        }

        static bool TouchesRoot(RoomTree tree, int i)
        {
            int far = tree.RootUnits - tree.Size[i];
            return tree.X[i] == 0 || tree.Y[i] == 0 || tree.Z[i] == 0 || tree.X[i] == far || tree.Y[i] == far || tree.Z[i] == far;
        }
    }
}
