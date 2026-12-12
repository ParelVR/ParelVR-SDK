using System.Collections.Generic;
using System.Linq;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Region merging of probes into zones: Room boxes and touching open-sky probes first, then closest adjacent clusters below SplitDb, then tiny zones join their closest neighbour.</summary>
    internal static partial class ZoneMerging
    {
        /// <summary>Returns the zone of every probe; zones are numbered by their lowest probe index.</summary>
        internal static int[] Run(RoomSpace space, float[,] profileDb, IReadOnlyList<ForcedRoom> rooms, RoomZoningSettings settings, bool[] open, out List<int> forcedOfZone)
        {
            var clusters = new ZoneClusters(space, profileDb, settings.HeardDb);
            PreMerge(space, rooms, clusters);
            if (open != null) MergeOpen(space, open, clusters);
            MergeSimilar(clusters, settings.SplitDb);
            AbsorbTiny(clusters, settings.MinZoneVolume);
            return Number(clusters, out forcedOfZone);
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
            }
        }

        static void MergeOpen(RoomSpace space, bool[] open, ZoneClusters clusters)
        {
            for (int p = 0; p < open.Length; p++)
            {
                if (!open[p]) continue;
                foreach (int n in space.ProbeNeighbours[p])
                {
                    if (!open[n]) continue;
                    int a = clusters.Find(p), b = clusters.Find(n);
                    if (a != b && clusters.CanMerge(a, b)) clusters.Merge(a, b);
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
                    clusters.Merge(c, Closest(clusters, c));
                    changed = true;
                }
            }
        }

        static int Closest(ZoneClusters clusters, int c)
        {
            int best = -1;
            float bestDistance = float.PositiveInfinity;
            foreach (int n in clusters.Neighbours[c].OrderBy(n => n))
            {
                float d = clusters.Distance(c, n);
                if (d < bestDistance) (best, bestDistance) = (n, d);
            }
            return best;
        }

        static int[] Number(ZoneClusters clusters, out List<int> forcedOfZone)
        {
            var zoneOfRoot = new Dictionary<int, int>();
            var zoneOfProbe = new int[clusters.Size];
            forcedOfZone = new List<int>();
            for (int p = 0; p < zoneOfProbe.Length; p++)
            {
                int root = clusters.Find(p);
                if (!zoneOfRoot.TryGetValue(root, out int zone))
                {
                    zone = zoneOfRoot.Count;
                    zoneOfRoot.Add(root, zone);
                    forcedOfZone.Add(clusters.Forced[root]);
                }
                zoneOfProbe[p] = zone;
            }
            return zoneOfProbe;
        }
    }
}
