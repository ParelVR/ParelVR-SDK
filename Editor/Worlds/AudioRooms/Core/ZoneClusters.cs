using System;
using System.Collections.Generic;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Probe clusters for zoning. A cluster is named by its root probe and is either open (under open sky) or covered.
    /// Covered clusters carry a mean profile in a row of their own; open ones carry none, as levels out there are too
    /// faint and patchy to compare. Clusters of different kinds never merge but for tiny ones.
    /// </summary>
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

        /// <summary>Per root: under open sky.</summary>
        internal readonly bool[] Open;

        /// <summary>Per root: bumped whenever the cluster changes, to invalidate queued distances.</summary>
        internal readonly int[] Stamp;

        internal readonly HashSet<int>[] Neighbours;

        readonly int[] row, profiled;

        /// <summary>profileDb[row, anchor] holds the profiles of the probes with rowOfProbe[p] &gt;= 0.</summary>
        internal ZoneClusters(RoomSpace space, float[,] profileDb, int[] rowOfProbe, bool[] open, float heardDb)
        {
            int n = space.Probes.Length, rows = profileDb.GetLength(0);
            anchors = profileDb.GetLength(1);
            mean = new float[rows * anchors];
            heard = new float[anchors];
            var quietest = new float[anchors];
            for (int a = 0; a < anchors; a++) (heard[a], quietest[a]) = (float.NegativeInfinity, float.PositiveInfinity);
            for (int r = 0; r < rows; r++)
                for (int a = 0; a < anchors; a++)
                {
                    mean[r * anchors + a] = profileDb[r, a];
                    heard[a] = Math.Max(heard[a], profileDb[r, a]);
                    quietest[a] = Math.Min(quietest[a], profileDb[r, a]);
                }

            for (int a = 0; a < anchors; a++) heard[a] = heard[a] - quietest[a] < heardDb ? float.PositiveInfinity : heard[a] - heardDb;
            sets = new DisjointSets(n);
            Count = new int[n];
            Forced = new int[n];
            Stamp = new int[n];
            Open = (bool[])open.Clone();
            row = (int[])rowOfProbe.Clone();
            profiled = new int[n];
            Neighbours = new HashSet<int>[n];
            for (int p = 0; p < n; p++)
            {
                Count[p] = 1;
                Forced[p] = -1;
                profiled[p] = row[p] >= 0 ? 1 : 0;
                Neighbours[p] = new HashSet<int>(space.ProbeNeighbours[p]);
            }

            Volume = CellVolumes(space);
        }

        internal int Size => Count.Length;
        internal bool Alive(int c) => sets.IsRoot(c);
        internal int Find(int p) => sets.Find(p);

        /// <summary>
        /// Mean absolute dB difference of two covered clusters' mean profiles over the anchors either of them hears; over
        /// all anchors if neither hears any. Infinite when either has no profile.
        /// </summary>
        internal float Distance(int a, int b)
        {
            if (row[a] < 0 || row[b] < 0) return float.PositiveInfinity;
            int oa = row[a] * anchors, ob = row[b] * anchors, used = 0;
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

        /// <summary>Clusters of one kind, and never two different Room boxes.</summary>
        internal bool CanMerge(int a, int b) => Open[a] == Open[b] && (Forced[a] < 0 || Forced[b] < 0 || Forced[a] == Forced[b]);

        /// <summary>
        /// Merges two roots into one, of the bigger one's kind when they differ, with the probe-count-weighted mean
        /// profile when covered; returns the surviving root.
        /// </summary>
        internal int Merge(int a, int b)
        {
            if (a == b) return a;
            bool open = Open[a] == Open[b] ? Open[a] : Volume[a] >= Volume[b] ? Open[a] : Open[b];
            int keep = Neighbours[a].Count >= Neighbours[b].Count ? a : b;
            int gone = keep == a ? b : a;
            Blend(keep, gone, open);
            Count[keep] += Count[gone];
            Volume[keep] += Volume[gone];
            Open[keep] = open;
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

        /// <summary>Makes the root covered or open whatever it holds, as a Room box says.</summary>
        internal void SetOpen(int root, bool open)
        {
            Open[root] = open;
            Stamp[root]++;
        }

        void Blend(int keep, int gone, bool open)
        {
            int rk = row[keep], rg = row[gone];
            if (open || rk < 0 || rg < 0)
            {
                row[keep] = open ? -1 : Math.Max(rk, rg);
                profiled[keep] = open ? 0 : rk >= 0 ? profiled[keep] : profiled[gone];
                return;
            }

            float wKeep = (float)profiled[keep] / (profiled[keep] + profiled[gone]);
            int ok = rk * anchors, og = rg * anchors;
            for (int k = 0; k < anchors; k++) mean[ok + k] = mean[og + k] + (mean[ok + k] - mean[og + k]) * wKeep;
            profiled[keep] += profiled[gone];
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
