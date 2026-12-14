using System;
using System.Collections.Generic;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>One piece of a zone pair's interface: max-flow from A's border to B's border, then relabel by the cut.</summary>
    internal sealed partial class ZoneCut
    {
        /// <summary>
        /// Between covered and open air the interface is first flattened within the straightening reach of where it lies (leaf steps,
        /// the slanting channels of louvres), so that the regions a wider cut moves are judged against the interface's
        /// real cross-section.
        /// </summary>
        void CutPiece(List<int> piece)
        {
            bool mixed = open[a] != open[b];
            if (mixed) Cut(piece, k => nearInterface.Distance(piece[k]) <= rules.straighten, false);
            Cut(piece, k => true, mixed);
        }

        /// <summary>
        /// Max-flow from A's border to B's border over the piece's leaves in the cut, then relabels them; judge: each region
        /// moved between covered and open air keeps its side only where it narrows.
        /// </summary>
        void Cut(List<int> piece, Func<int, bool> inCut, bool judge)
        {
            int source = piece.Count, sink = piece.Count + 1;
            if (!Build(piece, inCut, source, sink)) return;
            flow.Run(source, sink);
            int[] before = Relabel(piece, inCut, flow.Residual(source, true), flow.Residual(sink, false));
            if (judge) KeepNarrowings(piece, before);
            if (open[a] != open[b] && Sheds(piece, before))
                for (int k = 0; k < piece.Count; k++) zone[piece[k]] = before[k];
            for (int k = 0; k < piece.Count; k++)
                if (zone[piece[k]] != before[k]) Move(piece[k], before[k], zone[piece[k]]);
        }

        /// <summary>Builds the flow graph; false when A or B has no border in the cut.</summary>
        bool Build(List<int> piece, Func<int, bool> inCut, int source, int sink)
        {
            flow.Reset(piece.Count + 2);
            bool mixed = open[a] != open[b], hasSource = false, hasSink = false;
            for (int k = 0; k < piece.Count; k++)
            {
                if (!inCut(k)) continue;
                int i = piece[k];
                bool border = LinkLeaf(piece, i, k, inCut);
                if (!border && !(mixed && pinned[i] && !open[zone[i]])) continue;
                if (zone[i] == a) flow.AddEdge(source, k, MaxFlow.Infinite, 0);
                else flow.AddEdge(k, sink, MaxFlow.Infinite, 0);
                hasSource |= zone[i] == a;
                hasSink |= zone[i] == b;
            }

            return hasSource && hasSink;
        }

        void Move(int leaf, int from, int to)
        {
            leavesOfZone[to].Add(leaf);
            volume[from] -= tree.Volume(leaf);
            volume[to] += tree.Volume(leaf);
        }

        /// <summary>Whether the moves leave the covered zone short of more than the most shed of the air it had before the pair was cut.</summary>
        bool Sheds(List<int> piece, int[] before)
        {
            int covered = open[a] ? b : a;
            double after = volume[covered];
            for (int k = 0; k < piece.Count; k++)
            {
                bool was = before[k] == covered, now = zone[piece[k]] == covered;
                if (was != now) after += now ? tree.Volume(piece[k]) : -tree.Volume(piece[k]);
            }

            return coveredBefore - after > rules.mostShed * coveredBefore;
        }

        /// <summary>
        /// Leaves on the source side of every min-cut go to A, on the sink side of every min-cut to B; the band between
        /// splits at its middle by path. Returns the labels before.
        /// </summary>
        int[] Relabel(List<int> piece, Func<int, bool> inCut, bool[] fromSource, bool[] toSink)
        {
            var before = new int[piece.Count];
            var middle = new bool[piece.Count];
            for (int k = 0; k < piece.Count; k++)
            {
                int i = piece[k];
                before[k] = zone[i];
                if (!inCut(k)) continue;
                if (fromSource[k]) zone[i] = a;
                else if (toSink[k]) zone[i] = b;
                else middle[k] = true;
            }
            bool InBand(int j) => Local(piece, j) >= 0 && middle[Local(piece, j)];
            foreach (int i in piece)
            {
                if (InBand(i)) continue;
                for (int e = tree.AdjStart[i]; e < tree.AdjStart[i + 1]; e++)
                    if (InBand(tree.Adj[e])) flood.Seed(i, 0);
            }
            flood.Spread(zone, InBand, float.PositiveInfinity);
            flood.Reset();
            return before;
        }

        /// <summary>The leaf's index in the piece, or -1.</summary>
        int Local(List<int> piece, int leaf) => local[leaf] >= 0 && local[leaf] < piece.Count && piece[local[leaf]] == leaf ? local[leaf] : -1;

        /// <summary>Adds the leaf's edges to leaves in the cut; returns true when it borders same-zone space outside the cut.</summary>
        bool LinkLeaf(List<int> piece, int i, int k, Func<int, bool> inCut)
        {
            bool border = false;
            for (int e = tree.AdjStart[i]; e < tree.AdjStart[i + 1]; e++)
            {
                int j = tree.Adj[e];
                if (!kept[j]) continue;
                int lj = Local(piece, j);
                bool linked = lj >= 0 && inCut(lj);
                if (linked && lj > k)
                {
                    long area = tree.SharedUnits(i, j);
                    flow.AddEdge(k, lj, area, area);
                }
                else if (!linked && zone[j] == zone[i]) border = true;
            }

            return border;
        }
    }
}
