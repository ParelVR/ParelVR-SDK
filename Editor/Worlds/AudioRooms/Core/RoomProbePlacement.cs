using System;
using System.Collections.Generic;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Places probes on the lattice in kept space where a listener can be (and anywhere in Room boxes): at most one per
    /// leaf, and at least one in every Room box that keeps air.
    /// </summary>
    internal static class RoomProbePlacement
    {
        internal static void Place(RoomTree tree, bool[] kept, RoomSpaceInput input, out Vector3[] probes, out int[] probeLeaf)
        {
            var points = new List<Vector3>();
            var leaves = new List<int>();
            double units = input.ProbeSpacing / tree.MinLeaf;
            for (int i = 0; i < tree.LeafCount; i++)
            {
                if (!kept[i] || tree.Size[i] < 2 || !LatticePoint(tree, i, units, out var point)) continue;
                points.Add(point);
                leaves.Add(i);
            }

            bool[] heard = BatchQuery.Run(input.Listener, points.Count, k => points[k]);
            var chosen = new List<Vector3>();
            var chosenLeaf = new List<int>();
            for (int k = 0; k < points.Count; k++)
            {
                if (!heard[k] && !RoomKeptAir.InRooms(points[k], input.Rooms)) continue;
                chosen.Add(points[k]);
                chosenLeaf.Add(leaves[k]);
            }

            foreach (RoomBox room in input.Rooms ?? new List<RoomBox>()) EnsureOne(tree, kept, room, chosen, chosenLeaf);
            probes = chosen.ToArray();
            probeLeaf = chosenLeaf.ToArray();
        }

        /// <summary>A Room box with kept air but no probe gets one at the middle of its largest kept leaf.</summary>
        static void EnsureOne(RoomTree tree, bool[] kept, RoomBox room, List<Vector3> probes, List<int> leaves)
        {
            foreach (Vector3 p in probes)
                if (room.Contains(p)) return;
            for (int i = 0; i < tree.LeafCount; i++)
            {
                if (!kept[i] || !room.Contains(tree.Centre(i))) continue;
                probes.Add(tree.Centre(i));
                leaves.Add(i);
                return;
            }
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
