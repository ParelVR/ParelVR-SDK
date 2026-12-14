using System.Collections.Generic;
using System.Linq;
using ParelVR.WorldSDK;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Moves each zone-to-zone interface to the narrowest cross-section near it with a min-cut over face areas. Between a
    /// covered and an open zone the interface already sits near the roof's edge: it is flattened where it lies, then
    /// each region a wider cut would move keeps its new side only where that narrows its border (a doorway, a louvred
    /// wall), never past the pinned surroundings of probes deep under the roof, and never giving away more than the most shed
    /// of the air the covered zone had before the pair was cut, over all its pieces: in open air any shrunken surface is
    /// smaller. So a room's open front stays the room's, eaves
    /// (opened before the cut) meet the room at its doorways, and a roof on pillars stays whole.
    /// </summary>
    internal sealed partial class ZoneCut
    {
        readonly RoomTree tree;
        readonly bool[] kept;
        readonly int[] zone;
        readonly bool[] open, pinned;
        readonly ParelAudioRoomsSettings.Splitting rules;
        readonly List<int>[] leavesOfZone;
        readonly double[] volume;
        readonly LeafFlood flood, nearInterface;
        readonly int[] local;
        readonly MaxFlow flow = new MaxFlow();
        int a, b;
        double coveredBefore;

        ZoneCut(RoomTree tree, bool[] kept, int[] zoneOfLeaf, List<bool> openOfZone, bool[] pinned, ParelAudioRoomsSettings.Splitting rules)
        {
            this.pinned = pinned;
            int zoneCount = openOfZone.Count;
            this.tree = tree;
            this.kept = kept;
            zone = zoneOfLeaf;
            open = openOfZone.ToArray();
            this.rules = rules;
            flood = new LeafFlood(tree);
            nearInterface = new LeafFlood(tree);
            local = new int[tree.LeafCount];
            leavesOfZone = new List<int>[zoneCount];
            volume = new double[zoneCount];
            for (int z = 0; z < zoneCount; z++) leavesOfZone[z] = new List<int>();
            for (int i = 0; i < local.Length; i++)
            {
                local[i] = -1;
                if (!kept[i]) continue;
                leavesOfZone[zone[i]].Add(i);
                volume[zone[i]] += tree.Volume(i);
            }
        }

        /// <summary>Relabels kept leaves of zoneOfLeaf in place, pair by pair, until no adjacent pair is left uncut.</summary>
        internal static void Apply(RoomTree tree, bool[] kept, int[] zoneOfLeaf, List<bool> openOfZone, bool[] pinned, ParelAudioRoomsSettings.Splitting rules)
        {
            var cut = new ZoneCut(tree, kept, zoneOfLeaf, openOfZone, pinned, rules);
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
            coveredBefore = volume[open[a] ? b : a];
            SeedInterface(a, b);
            SeedInterface(b, a);
            nearInterface.Spread(null, InPair, rules.cutReach);
            var reached = nearInterface.Reached.ToArray();
            foreach (int i in reached) local[i] = -2;
            var piece = new List<int>();
            foreach (int i in reached)
            {
                if (local[i] != -2) continue;
                CollectPiece(i, piece);
                CutPiece(piece);
            }
            foreach (int i in reached) local[i] = -1;
            nearInterface.Reset();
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
                    nearInterface.Seed(i, 0);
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
