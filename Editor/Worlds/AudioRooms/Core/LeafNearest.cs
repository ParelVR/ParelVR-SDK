using System;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Labels leaves after the nearest seed leaf box by straight-line distance, grown over face-adjacent leaves:
    /// each leaf carries the box it measures to, so the front between two seeds lies on their mid-plane whatever the
    /// sizes of the leaves in between.
    /// </summary>
    internal sealed class LeafNearest
    {
        readonly RoomTree tree;
        readonly float[] distance;
        readonly int[] from;
        readonly MinHeap<int> heap = new MinHeap<int>();

        internal LeafNearest(RoomTree tree)
        {
            this.tree = tree;
            distance = new float[tree.LeafCount];
            from = new int[tree.LeafCount];
            Array.Fill(distance, float.PositiveInfinity);
        }

        /// <summary>Offers the leaf seedLabel, measured to the nearest point of the seed leaf's box.</summary>
        internal void Seed(int leaf, int seed, int seedLabel, int[] label)
        {
            float d = ToBox(leaf, seed);
            if (d < distance[leaf]) Take(leaf, d, seed, seedLabel, label);
        }

        /// <summary>How far the leaf's centre lies from the seed box it was reached from; infinity if none.</summary>
        internal float Distance(int leaf) => distance[leaf];

        /// <summary>Grows the seeded labels (when given) through passable leaves, as far as maxDistance from the seeds.</summary>
        internal void Spread(int[] label, Func<int, bool> passable, float maxDistance = float.PositiveInfinity)
        {
            while (heap.TryPop(out float d, out int i))
            {
                if (d > distance[i]) continue;
                for (int k = tree.AdjStart[i]; k < tree.AdjStart[i + 1]; k++)
                {
                    int j = tree.Adj[k];
                    if (!passable(j)) continue;
                    float nd = ToBox(j, from[i]);
                    if (nd < distance[j] && nd <= maxDistance) Take(j, nd, from[i], label == null ? 0 : label[i], label);
                }
            }
        }

        float ToBox(int leaf, int box)
        {
            Vector3 min = tree.Corner(box), centre = tree.Centre(leaf);
            return Vector3.Distance(centre, Vector3.Clamp(centre, min, min + new Vector3(tree.Edge(box))));
        }

        void Take(int leaf, float d, int seed, int seedLabel, int[] label)
        {
            distance[leaf] = d;
            from[leaf] = seed;
            if (label != null) label[leaf] = seedLabel;
            heap.Push(d, leaf);
        }
    }
}
