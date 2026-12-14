using System;
using System.Collections.Generic;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    internal static partial class ZoneMerging
    {
        /// <summary>
        /// Covered clusters with no probe deep under their roof open up when the border of their roofed air with air that
        /// has no roof (or sees open sky) is at least wideShare of that roofed air's volume^(2/3), the measure wide
        /// neighbours join by after the cut: eaves, a porch and a walkway with open sides face the open air along their
        /// whole length. A hut keeps its roof: its border with the air outside is only its doorway, and so is an alcove
        /// whose doorway opens into a hall.
        /// </summary>
        static void OpenShallow(RoomSpace space, ZoneClusters clusters, bool[] deep, LeafCheck sky, LeafCheck roof, float wideShare)
        {
            bool[] candidate = Shallow(space, clusters, deep);
            var asked = new List<int>();
            for (int i = 0; i < space.Tree.LeafCount; i++)
                if (space.Kept[i] && candidate[clusters.Find(space.ProbeOfLeaf[i])] && !sky.Yes(i)) asked.Add(i);
            roof.Ask(asked);
            int[] place = Places(space, clusters, candidate, sky, roof);
            (double[] contact, double[] volume) = RoofedAir(space, place, candidate);
            for (int p = 0; p < candidate.Length; p++)
                if (candidate[p] && contact[p] >= wideShare * Math.Pow(volume[p], 2.0 / 3.0)) clusters.SetOpen(p, true);
        }

        /// <summary>Per probe: the root of a covered cluster that is not a Room box and has no probe deep under its roof.</summary>
        static bool[] Shallow(RoomSpace space, ZoneClusters clusters, bool[] deep)
        {
            var cored = new bool[space.Probes.Length];
            for (int p = 0; p < cored.Length; p++)
                if (deep[p]) cored[clusters.Find(p)] = true;
            var shallow = new bool[cored.Length];
            for (int p = 0; p < shallow.Length; p++)
                shallow[p] = clusters.Find(p) == p && !clusters.Open[p] && clusters.Forced[p] < 0 && !cored[p];
            return shallow;
        }

        /// <summary>
        /// Per leaf: the root of the covered cluster whose roofed air it is, else -1. The probes' cells reach in through a
        /// doorway, so an open cluster's air under a roof goes to the covered cluster it runs on from, the fewest leaves
        /// away: the roof is what tells where a place ends. A shallow cluster's air with no roof overhead is no one's.
        /// </summary>
        static int[] Places(RoomSpace space, ZoneClusters clusters, bool[] candidate, LeafCheck sky, LeafCheck roof)
        {
            int count = space.Tree.LeafCount;
            var place = new int[count];
            var open = new bool[count];
            var front = new List<int>();
            for (int i = 0; i < count; i++)
            {
                place[i] = -1;
                if (!space.Kept[i] || sky.Yes(i)) continue;
                int root = clusters.Find(space.ProbeOfLeaf[i]);
                open[i] = clusters.Open[root];
                if (open[i] || (candidate[root] && !roof.Yes(i))) continue;
                place[i] = root;
                front.Add(i);
            }

            while (front.Count > 0)
            {
                roof.Ask(OpenBeside(space.Tree, place, open, front));
                front = Claim(space.Tree, place, open, roof, front);
            }

            return place;
        }

        static List<int> OpenBeside(RoomTree tree, int[] place, bool[] open, List<int> front)
        {
            var beside = new List<int>();
            foreach (int i in front)
                for (int k = tree.AdjStart[i]; k < tree.AdjStart[i + 1]; k++)
                    if (open[tree.Adj[k]] && place[tree.Adj[k]] < 0) beside.Add(tree.Adj[k]);
            return beside;
        }

        static List<int> Claim(RoomTree tree, int[] place, bool[] open, LeafCheck roof, List<int> front)
        {
            var next = new List<int>();
            foreach (int i in front)
            {
                for (int k = tree.AdjStart[i]; k < tree.AdjStart[i + 1]; k++)
                {
                    int j = tree.Adj[k];
                    if (!open[j] || place[j] >= 0 || !roof.Yes(j)) continue;
                    place[j] = place[i];
                    next.Add(j);
                }
            }

            return next;
        }

        /// <summary>Per shallow cluster root: its roofed air's volume, and the area of that air's border with kept air that is no one's.</summary>
        static (double[] Contact, double[] Volume) RoofedAir(RoomSpace space, int[] place, bool[] candidate)
        {
            RoomTree tree = space.Tree;
            var contact = new double[candidate.Length];
            var volume = new double[candidate.Length];
            for (int i = 0; i < place.Length; i++)
            {
                int p = place[i];
                if (p < 0 || !candidate[p]) continue;
                volume[p] += tree.Volume(i);
                for (int k = tree.AdjStart[i]; k < tree.AdjStart[i + 1]; k++)
                {
                    int j = tree.Adj[k];
                    if (space.Kept[j] && place[j] < 0) contact[p] += LeafFace.Between(tree, i, j).Area;
                }
            }

            return (contact, volume);
        }
    }
}
