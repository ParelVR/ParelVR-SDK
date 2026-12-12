using System;
using System.Collections.Generic;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Places probes on the lattice in kept space: at most one per leaf, and at least one per kept region.</summary>
    internal static class RoomProbePlacement
    {
        internal static void Place(RoomTree tree, bool[] kept, RoomRegions regions, float spacing, out Vector3[] probes, out int[] probeLeaf)
        {
            var points = new List<Vector3>();
            var leaves = new List<int>();
            var covered = new bool[regions.Count];
            double units = spacing / tree.MinLeaf;
            for (int i = 0; i < tree.LeafCount; i++)
            {
                if (!kept[i] || tree.Size[i] < 2 || !LatticePoint(tree, i, units, out var point)) continue;
                points.Add(point);
                leaves.Add(i);
                covered[regions.OfLeaf[i]] = true;
            }
            for (int r = 0; r < regions.Count; r++)
            {
                if (!regions.Keep[r] || covered[r]) continue;
                points.Add(tree.Centre(regions.Biggest[r]));
                leaves.Add(regions.Biggest[r]);
            }
            probes = points.ToArray();
            probeLeaf = leaves.ToArray();
        }

        /// <summary>The lattice point inside the leaf nearest its centre. Lattice points sit at MinLeaf-cell centres, never on leaf borders.</summary>
        static bool LatticePoint(RoomTree tree, int leaf, double units, out Vector3 point)
        {
            point = default;
            if (!Axis(tree.X[leaf], tree.Size[leaf], units, out double x)) return false;
            if (!Axis(tree.Y[leaf], tree.Size[leaf], units, out double y)) return false;
            if (!Axis(tree.Z[leaf], tree.Size[leaf], units, out double z)) return false;
            point = tree.Origin + new Vector3((float)x, (float)y, (float)z) * tree.MinLeaf;
            return true;
        }

        static bool Axis(int from, int size, double units, out double at)
        {
            double offset = 0.5 * units + 0.5;
            long first = (long)Math.Ceiling((from - offset) / units);
            long last = (long)Math.Ceiling((from + size - offset) / units) - 1;
            long nearest = (long)Math.Round((from + 0.5 * size - offset) / units);
            at = Math.Max(first, Math.Min(last, nearest)) * units + offset;
            return first <= last;
        }
    }
}
