using System.Collections.Generic;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>One piece of a zone pair's interface: max-flow from A's border to B's border, then relabel by the cut.</summary>
    internal sealed partial class ZoneCut
    {
        void CutPiece(List<int> piece)
        {
            int source = piece.Count, sink = piece.Count + 1;
            flow.Reset(piece.Count + 2);
            bool hasSource = false, hasSink = false;
            for (int k = 0; k < piece.Count; k++)
            {
                int i = piece[k];
                if (!LinkLeaf(i, k)) continue;
                if (zone[i] == a) flow.AddEdge(source, k, MaxFlow.Infinite, 0);
                else flow.AddEdge(k, sink, MaxFlow.Infinite, 0);
                hasSource |= zone[i] == a;
                hasSink |= zone[i] == b;
            }
            if (!hasSource || !hasSink) return;
            flow.Run(source, sink);
            Relabel(piece, flow.Residual(source, true), flow.Residual(sink, false));
        }

        /// <summary>Leaves on the source side of every min-cut go to A, on the sink side of every min-cut to B; the band between splits at its middle by path.</summary>
        void Relabel(List<int> piece, bool[] fromSource, bool[] toSink)
        {
            var before = new int[piece.Count];
            var middle = new bool[piece.Count];
            for (int k = 0; k < piece.Count; k++)
            {
                int i = piece[k];
                before[k] = zone[i];
                if (fromSource[k]) zone[i] = a;
                else if (toSink[k]) zone[i] = b;
                else middle[k] = true;
            }
            bool InBand(int j) => local[j] >= 0 && local[j] < piece.Count && piece[local[j]] == j && middle[local[j]];
            foreach (int i in piece)
            {
                if (InBand(i)) continue;
                for (int e = tree.AdjStart[i]; e < tree.AdjStart[i + 1]; e++)
                    if (InBand(tree.Adj[e])) flood.Seed(i, 0);
            }
            flood.Spread(zone, InBand, float.PositiveInfinity);
            flood.Reset();
            for (int k = 0; k < piece.Count; k++)
                if (zone[piece[k]] != before[k]) leavesOfZone[zone[piece[k]]].Add(piece[k]);
        }

        /// <summary>Adds the leaf's edges inside the piece; returns true when it borders same-zone space outside the reach.</summary>
        bool LinkLeaf(int i, int k)
        {
            bool border = false;
            for (int e = tree.AdjStart[i]; e < tree.AdjStart[i + 1]; e++)
            {
                int j = tree.Adj[e];
                if (!kept[j]) continue;
                int lj = local[j];
                if (lj > k)
                {
                    long area = tree.SharedUnits(i, j);
                    flow.AddEdge(k, lj, area, area);
                }
                else if (lj < 0 && zone[j] == zone[i]) border = true;
            }
            return border;
        }
    }
}
