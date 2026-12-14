using System.Collections.Generic;
using System.Linq;
using ParelVR.WorldSDK;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Region merging of probes into zones: Room boxes and touching open-sky probes first, then the closest adjacent
    /// covered clusters below the split level, then covered clusters with no probe deep under their roof and a wide border
    /// with the open air open up and join it (eaves, a strip under the roof along a wall, a small porch: no room there),
    /// before any cut sets a room's border against them, then tiny zones join their closest neighbour of their kind, else
    /// their biggest.
    /// </summary>
    internal static partial class ZoneMerging
    {
        /// <summary>Returns the zone of every probe; zones are numbered by their lowest probe index.</summary>
        internal static int[] Run(RoomSpace space, float[,] profileDb, int[] rowOfProbe, IReadOnlyList<ForcedRoom> rooms, ParelAudioRoomsSettings.Splitting splitting, bool[] open,
            bool[] deep, LeafCheck sky, LeafCheck roof, out List<int> forcedOfZone, out List<bool> openOfZone)
        {
            var clusters = new ZoneClusters(space, profileDb, rowOfProbe, open, splitting.heardDb);
            PreMerge(space, rooms, clusters);
            MergeOpen(space, clusters);
            MergeSimilar(clusters, splitting.splitDb);
            OpenShallow(space, clusters, deep, sky, roof, splitting.wideShare);
            MergeOpen(space, clusters);
            AbsorbTiny(clusters, splitting.smallestRoom);
            return Number(clusters, out forcedOfZone, out openOfZone);
        }

        static void PreMerge(RoomSpace space, IReadOnlyList<ForcedRoom> rooms, ZoneClusters clusters)
        {
            for (int r = 0; r < rooms.Count; r++)
            {
                int root = -1;
                for (int p = 0; p < space.Probes.Length; p++)
                {
                    if (!rooms[r].Box.Contains(space.Probes[p])) continue;
                    int c = clusters.Find(p);
                    if (root >= 0) root = clusters.Merge(root, c);
                    else root = c;
                    if (clusters.Forced[root] < 0) clusters.Forced[root] = r;
                }

                if (root >= 0 && clusters.Forced[root] == r) clusters.SetOpen(root, rooms[r].Outdoors);
            }
        }

        static void MergeOpen(RoomSpace space, ZoneClusters clusters)
        {
            for (int p = 0; p < space.Probes.Length; p++)
            {
                foreach (int n in space.ProbeNeighbours[p])
                {
                    int a = clusters.Find(p), b = clusters.Find(n);
                    if (a != b && clusters.Open[a] && clusters.Open[b] && clusters.CanMerge(a, b)) clusters.Merge(a, b);
                }
            }
        }

        static void AbsorbTiny(ZoneClusters clusters, float minVolume)
        {
            bool changed = true;
            while (changed)
            {
                changed = false;
                var tiny = Enumerable.Range(0, clusters.Size)
                    .Where(c => clusters.Alive(c) && clusters.Forced[c] < 0 && clusters.Volume[c] < minVolume && clusters.Neighbours[c].Count > 0)
                    .OrderBy(c => clusters.Volume[c]).ThenBy(c => c).ToList();
                foreach (int c in tiny)
                {
                    if (!clusters.Alive(c) || clusters.Volume[c] >= minVolume) continue;
                    clusters.Merge(c, Target(clusters, c));
                    changed = true;
                }
            }
        }

        /// <summary>The neighbour of the same kind with the closest profile, else the biggest neighbour.</summary>
        static int Target(ZoneClusters clusters, int c)
        {
            int best = -1;
            float bestDistance = float.PositiveInfinity;
            var neighbours = clusters.Neighbours[c].OrderBy(n => n).ToList();
            foreach (int n in neighbours)
            {
                float d = clusters.CanMerge(c, n) ? clusters.Distance(c, n) : float.PositiveInfinity;
                if (d < bestDistance) (best, bestDistance) = (n, d);
            }

            if (best >= 0) return best;
            foreach (int n in neighbours)
                if (best < 0 || clusters.Volume[n] > clusters.Volume[best]) best = n;
            return best;
        }

        static int[] Number(ZoneClusters clusters, out List<int> forcedOfZone, out List<bool> openOfZone)
        {
            var zoneOfRoot = new Dictionary<int, int>();
            var zoneOfProbe = new int[clusters.Size];
            forcedOfZone = new List<int>();
            openOfZone = new List<bool>();
            for (int p = 0; p < zoneOfProbe.Length; p++)
            {
                int root = clusters.Find(p);
                if (!zoneOfRoot.TryGetValue(root, out int zone))
                {
                    zone = zoneOfRoot.Count;
                    zoneOfRoot.Add(root, zone);
                    forcedOfZone.Add(clusters.Forced[root]);
                    openOfZone.Add(clusters.Open[root]);
                }

                zoneOfProbe[p] = zone;
            }

            return zoneOfProbe;
        }
    }
}
