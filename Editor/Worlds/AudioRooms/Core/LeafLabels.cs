using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Zone labels per leaf: kept leaves from their probe, the rest from the nearest kept leaf.</summary>
    internal static class LeafLabels
    {
        /// <summary>Kept leaves take their probe's zone; all others get -1.</summary>
        internal static int[] FromProbes(RoomSpace space, int[] zoneOfProbe)
        {
            var zone = new int[space.Tree.LeafCount];
            for (int i = 0; i < zone.Length; i++) zone[i] = space.Kept[i] ? zoneOfProbe[space.ProbeOfLeaf[i]] : -1;
            return zone;
        }

        /// <summary>Solid and dropped leaves take the zone of the nearest kept leaf through solid and dropped leaves, so walls split at their mid-plane.</summary>
        internal static void FloodHidden(RoomTree tree, bool[] kept, int[] zone)
        {
            var flood = new LeafNearest(tree);
            for (int i = 0; i < tree.LeafCount; i++)
            {
                if (!kept[i]) continue;
                Vector3 min = tree.Corner(i), max = min + new Vector3(tree.Edge(i));
                for (int k = tree.AdjStart[i]; k < tree.AdjStart[i + 1]; k++)
                    if (!kept[tree.Adj[k]]) flood.Seed(tree.Adj[k], min, max, zone[i], zone);
            }
            flood.Spread(zone, j => !kept[j]);
        }
    }
}
