using System.Collections.Generic;
using System.Linq;
using ParelVR.WorldSDK;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Openings: connected pieces of the free-free faces between two zones, split into nearly flat parts, and those into
    /// rectangles that fit them.
    /// </summary>
    internal static class ZoneOpenings
    {
        internal static RoomOpening[] Find(RoomTree tree, bool[] kept, int[] zone, ParelAudioRoomsSettings.Openings rules)
        {
            var openings = new List<RoomOpening>();
            var faces = ZoneFaces.Collect(tree, zone, i => kept[i]);
            foreach (var pair in faces.OrderBy(p => p.Key))
            {
                foreach (var piece in Pieces(tree, zone, pair.Value))
                    foreach (var part in OpeningParts.Split(tree, zone, piece, rules))
                        foreach (var rect in OpeningRects.Split(tree, part, rules))
                            openings.Add(OpeningShape.Measure(tree, kept, zone, rect, pair.Key.Low, pair.Key.High, rules));
            }
            return openings.ToArray();
        }

        /// <summary>Splits one pair's faces into pieces: faces connect through shared leaves and through adjacent same-zone boundary leaves.</summary>
        static IEnumerable<List<(int Low, int High)>> Pieces(RoomTree tree, int[] zone, List<(int Low, int High)> faces)
        {
            var index = new Dictionary<int, int>();
            foreach (var (low, high) in faces)
            {
                if (!index.ContainsKey(low)) index.Add(low, index.Count);
                if (!index.ContainsKey(high)) index.Add(high, index.Count);
            }
            var sets = new DisjointSets(index.Count);
            foreach (var (low, high) in faces) sets.Union(index[low], index[high]);
            foreach (var entry in index)
            {
                int i = entry.Key;
                for (int k = tree.AdjStart[i]; k < tree.AdjStart[i + 1]; k++)
                    if (zone[tree.Adj[k]] == zone[i] && index.TryGetValue(tree.Adj[k], out int other)) sets.Union(entry.Value, other);
            }
            return faces.GroupBy(f => sets.Find(index[f.Low])).Select(g => g.ToList());
        }
    }
}
