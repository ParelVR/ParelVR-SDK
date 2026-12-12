using System.Collections.Generic;
using System.Threading.Tasks;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>The SplitDb merge loop: a queue of adjacent cluster pairs by profile distance.</summary>
    internal static partial class ZoneMerging
    {
        struct Candidate
        {
            internal int A, B, StampA, StampB;
        }

        /// <summary>Closest adjacent pair first. A queued distance is re-scored only when popped (lazy), and a final exact sweep catches pairs that drifted below SplitDb.</summary>
        static void MergeSimilar(ZoneClusters clusters, float splitDb)
        {
            var heap = new MinHeap<Candidate>();
            while (PushClosePairs(clusters, heap, splitDb)) Drain(clusters, heap, splitDb);
        }

        static void Drain(ZoneClusters clusters, MinHeap<Candidate> heap, float splitDb)
        {
            while (heap.TryPop(out float d, out var c))
            {
                int a = clusters.Find(c.A), b = clusters.Find(c.B);
                if (a == b || !clusters.CanMerge(a, b)) continue;
                if (a != c.A || b != c.B || clusters.Stamp[a] != c.StampA || clusters.Stamp[b] != c.StampB)
                {
                    float now = clusters.Distance(a, b);
                    if (now >= splitDb) continue;
                    if (now > d)
                    {
                        Push(clusters, heap, a, b, now);
                        continue;
                    }
                }
                clusters.Merge(a, b);
            }
        }

        /// <summary>Queues every adjacent pair of clusters closer than splitDb, scored exactly; false when there is none.</summary>
        static bool PushClosePairs(ZoneClusters clusters, MinHeap<Candidate> heap, float splitDb)
        {
            var pairs = new List<(int A, int B)>();
            for (int a = 0; a < clusters.Size; a++)
            {
                if (!clusters.Alive(a)) continue;
                foreach (int b in clusters.Neighbours[a])
                    if (a < b && clusters.CanMerge(a, b)) pairs.Add((a, b));
            }
            var distance = new float[pairs.Count];
            Parallel.For(0, pairs.Count, k => distance[k] = clusters.Distance(pairs[k].A, pairs[k].B));
            for (int k = 0; k < pairs.Count; k++)
                if (distance[k] < splitDb) Push(clusters, heap, pairs[k].A, pairs[k].B, distance[k]);
            return heap.Count > 0;
        }

        static void Push(ZoneClusters clusters, MinHeap<Candidate> heap, int a, int b, float distance) =>
            heap.Push(distance, new Candidate { A = a, B = b, StampA = clusters.Stamp[a], StampB = clusters.Stamp[b] });
    }
}
