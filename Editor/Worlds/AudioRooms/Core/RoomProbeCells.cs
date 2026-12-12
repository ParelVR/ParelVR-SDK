using System.Collections.Generic;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Assigns every kept leaf to its nearest probe by path, and finds which probe cells touch.</summary>
    internal static class RoomProbeCells
    {
        internal static int[] Assign(RoomTree tree, bool[] kept, int[] probeLeaf)
        {
            var owner = new int[tree.LeafCount];
            for (int i = 0; i < owner.Length; i++) owner[i] = -1;
            var flood = new LeafFlood(tree);
            for (int p = 0; p < probeLeaf.Length; p++)
            {
                owner[probeLeaf[p]] = p;
                flood.Seed(probeLeaf[p], 0);
            }
            flood.Spread(owner, j => kept[j], float.PositiveInfinity);
            return owner;
        }

        /// <summary>Per probe, ascending: the probes whose cells share a face with its cell.</summary>
        internal static int[][] Neighbours(RoomTree tree, int[] owner, int probeCount)
        {
            var cells = LeavesByProbe(owner, probeCount, out var cellStart);
            var mark = new int[probeCount];
            for (int p = 0; p < probeCount; p++) mark[p] = -1;
            var result = new int[probeCount][];
            var found = new List<int>();
            for (int p = 0; p < probeCount; p++)
            {
                found.Clear();
                for (int c = cellStart[p]; c < cellStart[p + 1]; c++) Touching(tree, owner, cells[c], p, mark, found);
                found.Sort();
                result[p] = found.ToArray();
            }
            return result;
        }

        /// <summary>Leaf indices grouped by owning probe: probe p owns cells[cellStart[p]..cellStart[p+1]).</summary>
        static int[] LeavesByProbe(int[] owner, int probeCount, out int[] cellStart)
        {
            cellStart = new int[probeCount + 1];
            for (int i = 0; i < owner.Length; i++)
                if (owner[i] >= 0) cellStart[owner[i] + 1]++;
            for (int p = 0; p < probeCount; p++) cellStart[p + 1] += cellStart[p];
            var cells = new int[cellStart[probeCount]];
            var fill = (int[])cellStart.Clone();
            for (int i = 0; i < owner.Length; i++)
                if (owner[i] >= 0) cells[fill[owner[i]]++] = i;
            return cells;
        }

        static void Touching(RoomTree tree, int[] owner, int leaf, int probe, int[] mark, List<int> found)
        {
            for (int k = tree.AdjStart[leaf]; k < tree.AdjStart[leaf + 1]; k++)
            {
                int other = owner[tree.Adj[k]];
                if (other < 0 || other == probe || mark[other] == probe) continue;
                mark[other] = probe;
                found.Add(other);
            }
        }
    }
}
