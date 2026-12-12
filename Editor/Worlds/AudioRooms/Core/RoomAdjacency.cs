using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Builds the face adjacency of all leaves in CSR form, in parallel chunks.</summary>
    internal static class RoomAdjacency
    {
        const int Chunk = 1 << 15;

        internal static void Build(RoomTree tree, out int[] start, out int[] adj)
        {
            int n = tree.LeafCount;
            int chunks = (n + Chunk - 1) / Chunk;
            var parts = new int[chunks][];
            var counts = new int[n];
            Parallel.For(0, chunks, c => parts[c] = Collect(tree, c * Chunk, Math.Min(n, (c + 1) * Chunk), counts));
            start = new int[n + 1];
            for (int i = 0; i < n; i++) start[i + 1] = start[i] + counts[i];
            adj = new int[start[n]];
            int at = 0;
            foreach (var part in parts)
            {
                Array.Copy(part, 0, adj, at, part.Length);
                at += part.Length;
            }
        }

        static int[] Collect(RoomTree tree, int from, int to, int[] counts)
        {
            var list = new List<int>((to - from) * 7);
            for (int i = from; i < to; i++)
            {
                int before = list.Count;
                for (int face = 0; face < 6; face++) tree.FaceNeighbours(i, face, list);
                counts[i] = list.Count - before;
            }
            return list.ToArray();
        }
    }
}
