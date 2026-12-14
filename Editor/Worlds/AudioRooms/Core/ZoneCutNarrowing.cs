using System.Collections.Generic;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Between covered and open air, each connected region the cut moved keeps its new side only when that narrows its
    /// border: its border with the zone it left must be under the narrowing share of its border with the zone it joined (air
    /// outside a doorway or a louvred wall). A region that only trades one cross-section for another as wide goes back:
    /// a room's open front, which one cut over the whole piece would otherwise slide inward to save the louvres beside it.
    /// </summary>
    internal sealed partial class ZoneCut
    {
        void KeepNarrowings(List<int> piece, int[] before)
        {
            var regionOf = new int[piece.Count];
            var region = new List<int>();
            for (int k = 0; k < piece.Count; k++)
            {
                if (regionOf[k] != 0 || zone[piece[k]] == before[k]) continue;
                Region(piece, before, k, k + 1, regionOf, region);
                if (Narrows(piece, before, k + 1, regionOf, region)) continue;
                foreach (int r in region) zone[piece[r]] = before[r];
            }
        }

        /// <summary>Collects into region the piece's leaves connected to start that moved between the same two zones.</summary>
        void Region(List<int> piece, int[] before, int start, int id, int[] regionOf, List<int> region)
        {
            region.Clear();
            region.Add(start);
            regionOf[start] = id;
            int from = before[start], to = zone[piece[start]];
            for (int read = 0; read < region.Count; read++)
            {
                int i = piece[region[read]];
                for (int e = tree.AdjStart[i]; e < tree.AdjStart[i + 1]; e++)
                {
                    int lj = Local(piece, tree.Adj[e]);
                    if (lj < 0 || regionOf[lj] != 0 || before[lj] != from || zone[piece[lj]] != to) continue;
                    regionOf[lj] = id;
                    region.Add(lj);
                }
            }
        }

        bool Narrows(List<int> piece, int[] before, int id, int[] regionOf, List<int> region)
        {
            int from = before[region[0]], to = zone[piece[region[0]]];
            long left = 0, joined = 0;
            foreach (int r in region)
            {
                int i = piece[r];
                for (int e = tree.AdjStart[i]; e < tree.AdjStart[i + 1]; e++)
                {
                    int j = tree.Adj[e];
                    int lj = Local(piece, j);
                    if (!kept[j] || (lj >= 0 && regionOf[lj] == id)) continue;
                    if (zone[j] == from) left += tree.SharedUnits(i, j);
                    if ((lj >= 0 ? before[lj] : zone[j]) == to) joined += tree.SharedUnits(i, j);
                }
            }

            return left < rules.narrowing * joined;
        }
    }
}
