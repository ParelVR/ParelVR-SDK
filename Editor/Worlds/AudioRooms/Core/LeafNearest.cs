using System;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Labels leaves after the nearest point of seed boxes by straight-line distance, grown over face-adjacent leaves:
    /// each leaf carries the point it measures from, so the front between two seeds lies on their mid-plane whatever
    /// the sizes of the leaves in between.
    /// </summary>
    internal sealed class LeafNearest
    {
        readonly RoomTree tree;
        readonly float[] distance;
        readonly Vector3[] from;
        readonly MinHeap<int> heap = new MinHeap<int>();

        internal LeafNearest(RoomTree tree)
        {
            this.tree = tree;
            distance = new float[tree.LeafCount];
            from = new Vector3[tree.LeafCount];
            Array.Fill(distance, float.PositiveInfinity);
        }

        /// <summary>Offers the leaf seedLabel, measured to the nearest point of the box [min, max].</summary>
        internal void Seed(int leaf, Vector3 min, Vector3 max, int seedLabel, int[] label)
        {
            var point = Vector3.Clamp(tree.Centre(leaf), min, max);
            float d = Vector3.Distance(tree.Centre(leaf), point);
            if (d < distance[leaf]) Take(leaf, d, point, seedLabel, label);
        }

        /// <summary>Grows the seeded labels through passable leaves.</summary>
        internal void Spread(int[] label, Func<int, bool> passable)
        {
            while (heap.TryPop(out float d, out int i))
            {
                if (d > distance[i]) continue;
                for (int k = tree.AdjStart[i]; k < tree.AdjStart[i + 1]; k++)
                {
                    int j = tree.Adj[k];
                    if (!passable(j)) continue;
                    float nd = Vector3.Distance(tree.Centre(j), from[i]);
                    if (nd < distance[j]) Take(j, nd, from[i], label[i], label);
                }
            }
        }

        void Take(int leaf, float d, Vector3 point, int seedLabel, int[] label)
        {
            distance[leaf] = d;
            from[leaf] = point;
            label[leaf] = seedLabel;
            heap.Push(d, leaf);
        }
    }
}
