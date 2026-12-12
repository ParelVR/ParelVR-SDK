using System;
using System.Collections.Generic;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Multi-source shortest paths over face-adjacent leaves, cost = centre-to-centre distance. Reusable after <see cref="Reset"/>.</summary>
    internal sealed class LeafFlood
    {
        readonly RoomTree tree;
        readonly float[] distance;
        readonly MinHeap<int> heap = new MinHeap<int>();

        /// <summary>Every leaf given a finite distance since the last reset.</summary>
        internal readonly List<int> Reached = new List<int>();

        internal LeafFlood(RoomTree tree)
        {
            this.tree = tree;
            distance = new float[tree.LeafCount];
            for (int i = 0; i < distance.Length; i++) distance[i] = float.PositiveInfinity;
        }

        internal float Distance(int leaf) => distance[leaf];

        internal void Seed(int leaf, float d)
        {
            if (d >= distance[leaf]) return;
            if (float.IsPositiveInfinity(distance[leaf])) Reached.Add(leaf);
            distance[leaf] = d;
            heap.Push(d, leaf);
        }

        /// <summary>Grows from the seeds through passable leaves up to maxDistance, copying label (when given) along each path.</summary>
        internal void Spread(int[] label, Func<int, bool> passable, float maxDistance)
        {
            while (heap.TryPop(out float d, out int i))
            {
                if (d > distance[i]) continue;
                var ci = tree.Centre(i);
                for (int k = tree.AdjStart[i]; k < tree.AdjStart[i + 1]; k++)
                {
                    int j = tree.Adj[k];
                    if (!passable(j)) continue;
                    float nd = d + Vector3.Distance(ci, tree.Centre(j));
                    if (nd > maxDistance || nd >= distance[j]) continue;
                    if (float.IsPositiveInfinity(distance[j])) Reached.Add(j);
                    distance[j] = nd;
                    if (label != null) label[j] = label[i];
                    heap.Push(nd, j);
                }
            }
        }

        internal void Reset()
        {
            foreach (int i in Reached) distance[i] = float.PositiveInfinity;
            Reached.Clear();
            heap.Clear();
        }
    }
}
