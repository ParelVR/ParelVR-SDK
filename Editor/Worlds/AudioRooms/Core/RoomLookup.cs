using System.Collections.Generic;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Packed zone lookup over the root cube. v &gt;= 0: leaf in zone v - 1 (0 = none); v &lt; 0: inner node with children at
    /// -v..-v+7, child index x + 2y + 4z by upper half. No leaf is smaller than the lookup cell; uniform nodes collapse.
    /// A cell holding any kept air takes the zone with most air in it, so air beside a wall never reads as the far side.
    /// </summary>
    internal static class RoomLookup
    {
        internal static int[] Pack(RoomTree tree, int[] zone, bool[] kept, float lookupLeaf)
        {
            int cell = 1;
            while (cell < tree.RootUnits && cell * tree.MinLeaf < lookupLeaf * 0.999f) cell <<= 1;
            var label = new int[tree.Nodes.Length];
            Summarise(tree, zone, kept, 0, tree.RootUnits, cell, label);
            var packed = new List<int> { 0 };
            Emit(tree, label, 0, packed, 0);
            return packed.ToArray();
        }

        /// <summary>Decodes the lookup like a runtime would: descends from the root cube; -1 outside it or in no zone.</summary>
        internal static int ZoneAt(int[] lookup, Vector3 origin, float rootSize, Vector3 p)
        {
            var u = (p - origin) / rootSize;
            if (!(u.X >= 0 && u.Y >= 0 && u.Z >= 0 && u.X < 1 && u.Y < 1 && u.Z < 1)) return -1;
            int index = 0;
            float half = 0.5f;
            while (lookup[index] < 0)
            {
                int child = 0;
                if (u.X >= half) { child |= 1; u.X -= half; }
                if (u.Y >= half) { child |= 2; u.Y -= half; }
                if (u.Z >= half) { child |= 4; u.Z -= half; }
                index = -lookup[index] + child;
                half *= 0.5f;
            }
            return lookup[index] - 1;
        }

        /// <summary>Stores each node's uniform label (zone + 1, 0 = none) or -1 when mixed; nodes of cell size take their largest label by volume.</summary>
        static int Summarise(RoomTree tree, int[] zone, bool[] kept, int node, int size, int cell, int[] label)
        {
            int first = tree.Nodes[node];
            if (first < 0) return label[node] = zone[~first] + 1;
            if (size == cell) return label[node] = Majority(tree, zone, kept, node);
            int common = Summarise(tree, zone, kept, first, size >> 1, cell, label);
            for (int c = 1; c < 8; c++)
                if (Summarise(tree, zone, kept, first + c, size >> 1, cell, label) != common) common = -1;
            return label[node] = common;
        }

        static int Majority(RoomTree tree, int[] zone, bool[] kept, int node)
        {
            var air = new Dictionary<int, double>();
            var hidden = new Dictionary<int, double>();
            AddVolumes(tree, zone, kept, node, air, hidden);
            int best = 0;
            double bestVolume = -1;
            foreach (var entry in air.Count > 0 ? air : hidden)
                if (entry.Value > bestVolume || (entry.Value == bestVolume && entry.Key < best)) (best, bestVolume) = (entry.Key, entry.Value);
            return best;
        }

        static void AddVolumes(RoomTree tree, int[] zone, bool[] kept, int node, Dictionary<int, double> air, Dictionary<int, double> hidden)
        {
            int first = tree.Nodes[node];
            if (first >= 0)
            {
                for (int c = 0; c < 8; c++) AddVolumes(tree, zone, kept, first + c, air, hidden);
                return;
            }
            int leaf = ~first, key = zone[leaf] + 1;
            var volume = kept[leaf] ? air : hidden;
            volume.TryGetValue(key, out double v);
            volume[key] = v + tree.Volume(leaf);
        }

        static void Emit(RoomTree tree, int[] label, int node, List<int> packed, int slot)
        {
            if (label[node] >= 0)
            {
                packed[slot] = label[node];
                return;
            }
            int first = packed.Count;
            packed[slot] = -first;
            for (int c = 0; c < 8; c++) packed.Add(0);
            for (int c = 0; c < 8; c++) Emit(tree, label, tree.Nodes[node] + c, packed, first + c);
        }
    }
}
