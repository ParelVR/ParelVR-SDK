using System;
using System.Collections.Generic;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Probe clusters for zoning. A cluster is named by its root probe; its mean profile lives in that probe's row.</summary>
    internal sealed class ZoneClusters
    {
        readonly int anchors;
        readonly float[] mean;
        readonly float[] heard;
        readonly DisjointSets sets;
        internal readonly int[] Count;
        internal readonly double[] Volume;

        /// <summary>Per root: index of the Room box it holds, or -1.</summary>
        internal readonly int[] Forced;

        /// <summary>Per root: bumped whenever the cluster changes, to invalidate queued distances.</summary>
        internal readonly int[] Stamp;

        internal readonly HashSet<int>[] Neighbours;

        internal ZoneClusters(RoomSpace space, float[,] profileDb, float heardDb)
        {
            int n = space.Probes.Length;
            anchors = profileDb.GetLength(1);
            mean = new float[n * anchors];
            heard = new float[anchors];
            var quietest = new float[anchors];
            for (int a = 0; a < anchors; a++) (heard[a], quietest[a]) = (float.NegativeInfinity, float.PositiveInfinity);
            for (int p = 0; p < n; p++)
                for (int a = 0; a < anchors; a++)
                {
                    mean[p * anchors + a] = profileDb[p, a];
                    heard[a] = Math.Max(heard[a], profileDb[p, a]);
                    quietest[a] = Math.Min(quietest[a], profileDb[p, a]);
                }
            for (int a = 0; a < anchors; a++) heard[a] = heard[a] - quietest[a] < heardDb ? float.PositiveInfinity : heard[a] - heardDb;
            sets = new DisjointSets(n);
            Count = new int[n];
            Forced = new int[n];
            Stamp = new int[n];
            Neighbours = new HashSet<int>[n];
            for (int p = 0; p < n; p++)
            {
                Count[p] = 1;
                Forced[p] = -1;
                Neighbours[p] = new HashSet<int>(space.ProbeNeighbours[p]);
            }
            Volume = CellVolumes(space);
        }

        internal int Size => Count.Length;

        internal bool Alive(int c) => sets.IsRoot(c);

        internal int Find(int p) => sets.Find(p);

        /// <summary>Mean absolute dB difference of two clusters' mean profiles over the anchors either of them hears; over all anchors if neither hears any.</summary>
        internal float Distance(int a, int b)
        {
            int oa = a * anchors, ob = b * anchors, used = 0;
            float sum = 0, all = 0;
            for (int k = 0; k < anchors; k++)
            {
                float d = Math.Abs(mean[oa + k] - mean[ob + k]);
                all += d;
                if (Math.Max(mean[oa + k], mean[ob + k]) < heard[k]) continue;
                sum += d;
                used++;
            }
            return used > 0 ? sum / used : anchors == 0 ? 0 : all / anchors;
        }

        /// <summary>Two different Room boxes never share a zone.</summary>
        internal bool CanMerge(int a, int b) => Forced[a] < 0 || Forced[b] < 0 || Forced[a] == Forced[b];

        /// <summary>Merges two roots into one with the probe-count-weighted mean profile; returns the surviving root.</summary>
        internal int Merge(int a, int b)
        {
            if (a == b) return a;
            int keep = Neighbours[a].Count >= Neighbours[b].Count ? a : b;
            int gone = keep == a ? b : a;
            float wKeep = (float)Count[keep] / (Count[keep] + Count[gone]);
            int ok = keep * anchors, og = gone * anchors;
            for (int k = 0; k < anchors; k++) mean[ok + k] = mean[og + k] + (mean[ok + k] - mean[og + k]) * wKeep;
            Count[keep] += Count[gone];
            Volume[keep] += Volume[gone];
            if (Forced[keep] < 0) Forced[keep] = Forced[gone];
            sets.Attach(gone, keep);
            foreach (int n in Neighbours[gone])
            {
                if (n == keep) continue;
                Neighbours[n].Remove(gone);
                Neighbours[n].Add(keep);
                Neighbours[keep].Add(n);
            }
            Neighbours[keep].Remove(gone);
            Neighbours[gone] = null;
            Stamp[keep]++;
            return keep;
        }

        static double[] CellVolumes(RoomSpace space)
        {
            var volume = new double[space.Probes.Length];
            var tree = space.Tree;
            for (int i = 0; i < tree.LeafCount; i++)
                if (space.ProbeOfLeaf[i] >= 0) volume[space.ProbeOfLeaf[i]] += tree.Volume(i);
            return volume;
        }
    }
}
