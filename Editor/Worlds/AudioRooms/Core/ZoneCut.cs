using System.Collections.Generic;
using System.Linq;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Moves each zone-to-zone interface to the narrowest cross-section near it with a min-cut over face areas.</summary>
    internal sealed partial class ZoneCut
    {
        readonly RoomTree tree;
        readonly bool[] kept;
        readonly int[] zone;
        readonly float reach;
        readonly List<int>[] leavesOfZone;
        readonly LeafFlood flood;
        readonly int[] local;
        readonly MaxFlow flow = new MaxFlow();
        int a, b;

        ZoneCut(RoomTree tree, bool[] kept, int[] zoneOfLeaf, int zoneCount, float reach)
        {
            this.tree = tree;
            this.kept = kept;
            zone = zoneOfLeaf;
            this.reach = reach;
            flood = new LeafFlood(tree);
            local = new int[tree.LeafCount];
            leavesOfZone = new List<int>[zoneCount];
            for (int z = 0; z < zoneCount; z++) leavesOfZone[z] = new List<int>();
            for (int i = 0; i < local.Length; i++)
            {
                local[i] = -1;
                if (kept[i]) leavesOfZone[zone[i]].Add(i);
            }
        }

        /// <summary>Relabels kept leaves of zoneOfLeaf in place, pair by pair, until no adjacent pair is left uncut.</summary>
        internal static void Apply(RoomTree tree, bool[] kept, int[] zoneOfLeaf, int zoneCount, float reach)
        {
            var cut = new ZoneCut(tree, kept, zoneOfLeaf, zoneCount, reach);
            var done = new HashSet<(int, int)>();
            while (true)
            {
                var pairs = ZoneFaces.Pairs(tree, kept, zoneOfLeaf).Where(p => !done.Contains(p)).ToList();
                if (pairs.Count == 0) return;
                foreach (var pair in pairs)
                {
                    done.Add(pair);
                    cut.CutPair(pair.Low, pair.High);
                }
            }
        }

        void CutPair(int za, int zb)
        {
            a = za;
            b = zb;
            SeedInterface(a, b);
            SeedInterface(b, a);
            flood.Spread(null, InPair, reach);
            var reached = flood.Reached.ToArray();
            flood.Reset();
            foreach (int i in reached) local[i] = -2;
            var piece = new List<int>();
            foreach (int i in reached)
            {
                if (local[i] != -2) continue;
                CollectPiece(i, piece);
                CutPiece(piece);
            }
            foreach (int i in reached) local[i] = -1;
        }

        bool InPair(int j) => kept[j] && (zone[j] == a || zone[j] == b);

        void SeedInterface(int from, int other)
        {
            foreach (int i in leavesOfZone[from])
            {
                if (zone[i] != from) continue;
                for (int k = tree.AdjStart[i]; k < tree.AdjStart[i + 1]; k++)
                {
                    int j = tree.Adj[k];
                    if (!kept[j] || zone[j] != other) continue;
                    flood.Seed(i, 0);
                    break;
                }
            }
        }

        void CollectPiece(int start, List<int> piece)
        {
            piece.Clear();
            local[start] = 0;
            piece.Add(start);
            for (int read = 0; read < piece.Count; read++)
            {
                int i = piece[read];
                for (int k = tree.AdjStart[i]; k < tree.AdjStart[i + 1]; k++)
                {
                    int j = tree.Adj[k];
                    if (local[j] != -2) continue;
                    local[j] = piece.Count;
                    piece.Add(j);
                }
            }
        }
    }
}
