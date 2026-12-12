using System;
using System.Collections.Generic;
using System.Linq;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Finds the faces between leaves of different zones, grouped by zone pair.</summary>
    internal static class ZoneFaces
    {
        /// <summary>Faces whose two leaves pass the filter and lie in different zones. Each face is (leaf in the lower zone, leaf in the higher zone).</summary>
        internal static Dictionary<(int Low, int High), List<(int Low, int High)>> Collect(RoomTree tree, int[] zone, Func<int, bool> include)
        {
            var faces = new Dictionary<(int, int), List<(int, int)>>();
            for (int i = 0; i < tree.LeafCount; i++)
            {
                if (zone[i] < 0 || !include(i)) continue;
                for (int k = tree.AdjStart[i]; k < tree.AdjStart[i + 1]; k++)
                {
                    int j = tree.Adj[k];
                    if (zone[j] <= zone[i] || !include(j)) continue;
                    var key = (zone[i], zone[j]);
                    if (!faces.TryGetValue(key, out var list)) faces.Add(key, list = new List<(int, int)>());
                    list.Add((i, j));
                }
            }
            return faces;
        }

        /// <summary>Zone pairs, ascending, that share a face between kept leaves.</summary>
        internal static List<(int Low, int High)> Pairs(RoomTree tree, bool[] kept, int[] zone) =>
            Collect(tree, zone, i => kept[i]).Keys.OrderBy(k => k).ToList();
    }
}
