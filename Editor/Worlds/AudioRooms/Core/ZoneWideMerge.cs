using System;
using System.Collections.Generic;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// After the cut, when every interface sits at its narrowest: joins zones whose openings between them add up to at
    /// least wideShare times the smaller one's volume^(2/3). No narrowing parts them, so they are one room however their
    /// sides hear.
    /// </summary>
    internal sealed class ZoneWideMerge
    {
        readonly DisjointSets sets;
        readonly double[] volume;
        readonly int[] forced;
        readonly Dictionary<int, Dictionary<int, double>> border = new Dictionary<int, Dictionary<int, double>>();

        ZoneWideMerge(RoomTree tree, bool[] kept, int[] zoneOfLeaf, List<int> forcedOfZone, RoomOpening[] openings)
        {
            sets = new DisjointSets(forcedOfZone.Count);
            volume = new double[forcedOfZone.Count];
            forced = forcedOfZone.ToArray();
            for (int i = 0; i < tree.LeafCount; i++)
                if (zoneOfLeaf[i] >= 0 && kept[i]) volume[zoneOfLeaf[i]] += tree.Volume(i);
            foreach (RoomOpening o in openings) Add(o.A, o.B, o.Area);
        }

        /// <summary>
        /// Relabels zoneOfLeaf and renumbers forcedOfZone in place, keeping zones in the order of their lowest old number;
        /// false when no zones were joined.
        /// </summary>
        internal static bool Apply(RoomTree tree, bool[] kept, int[] zoneOfLeaf, List<int> forcedOfZone, RoomOpening[] openings, float wideShare)
        {
            var merge = new ZoneWideMerge(tree, kept, zoneOfLeaf, forcedOfZone, openings);
            bool joined = false;
            for (; merge.Widest(wideShare, out int a, out int b); joined = true) merge.Join(a, b);
            if (joined) merge.Relabel(zoneOfLeaf, forcedOfZone);
            return joined;
        }

        bool Widest(float wideShare, out int a, out int b)
        {
            (a, b) = (-1, -1);
            double best = wideShare;
            foreach (var (c, sides) in border)
                foreach (var (n, area) in sides)
                {
                    if (n < c || (forced[c] >= 0 && forced[n] >= 0 && forced[c] != forced[n])) continue;
                    double share = area / Math.Pow(Math.Min(volume[c], volume[n]), 2.0 / 3.0);
                    if (share >= best) (best, a, b) = (share, c, n);
                }
            return a >= 0;
        }

        void Join(int keep, int gone)
        {
            sets.Attach(gone, keep);
            volume[keep] += volume[gone];
            if (forced[keep] < 0) forced[keep] = forced[gone];
            border.Remove(gone, out var sides);
            border[keep].Remove(gone);
            foreach (var (n, area) in sides)
            {
                if (n == keep) continue;
                border[n].Remove(gone);
                Add(keep, n, area);
            }
        }

        void Relabel(int[] zoneOfLeaf, List<int> forcedOfZone)
        {
            var newOfRoot = new int[volume.Length];
            var newOf = new int[volume.Length];
            Array.Fill(newOfRoot, -1);
            forcedOfZone.Clear();
            for (int z = 0; z < newOf.Length; z++)
            {
                int root = sets.Find(z);
                if (newOfRoot[root] < 0)
                {
                    newOfRoot[root] = forcedOfZone.Count;
                    forcedOfZone.Add(forced[root]);
                }
                newOf[z] = newOfRoot[root];
            }
            for (int i = 0; i < zoneOfLeaf.Length; i++)
                if (zoneOfLeaf[i] >= 0) zoneOfLeaf[i] = newOf[zoneOfLeaf[i]];
        }

        void Add(int a, int b, double area)
        {
            AddHalf(a, b, area);
            AddHalf(b, a, area);
        }

        void AddHalf(int from, int to, double area)
        {
            if (!border.TryGetValue(from, out var sides)) border[from] = sides = new Dictionary<int, double>();
            sides.TryGetValue(to, out double had);
            sides[to] = had + area;
        }
    }
}
