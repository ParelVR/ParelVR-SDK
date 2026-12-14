using System;
using System.Collections.Generic;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Zone labels per leaf: kept leaves from their probe, the rest from the nearest kept leaf.</summary>
    internal static class LeafLabels
    {
        /// <summary>Kept leaves take their probe's zone; all others get -1.</summary>
        internal static int[] FromProbes(RoomSpace space, int[] zoneOfProbe)
        {
            var zone = new int[space.Tree.LeafCount];
            for (int i = 0; i < zone.Length; i++) zone[i] = space.Kept[i] ? zoneOfProbe[space.ProbeOfLeaf[i]] : -1;
            return zone;
        }

        /// <summary>
        /// Air a covered zone holds only because no probe stood nearer: its leaves farther than reach from their probe
        /// that are open air (asked of sky, the probes' own rule) go to the nearest open zone by path through such
        /// leaves. Probes stand only over playable floors, so the air past a lounge's open side, or beside a raised deck,
        /// has none of its own. Room boxes keep all their air.
        /// </summary>
        internal static void OpenAir(RoomSpace space, int[] zone, List<int> forcedOfZone, List<bool> openOfZone, float reach, LeafCheck sky)
        {
            var tree = space.Tree;
            var far = new List<int>();
            for (int i = 0; i < zone.Length; i++)
            {
                int z = zone[i];
                if (z >= 0 && !openOfZone[z] && forcedOfZone[z] < 0 && FarFromProbe(space, i, reach)) far.Add(i);
            }

            sky.Ask(far);
            var open = new bool[tree.LeafCount];
            foreach (int i in far) open[i] = sky.Yes(i);
            var flood = new LeafNearest(tree);
            for (int i = 0; i < zone.Length; i++)
            {
                if (zone[i] < 0 || !openOfZone[zone[i]]) continue;
                for (int k = tree.AdjStart[i]; k < tree.AdjStart[i + 1]; k++)
                    if (open[tree.Adj[k]]) flood.Seed(tree.Adj[k], i, zone[i], zone);
            }

            flood.Spread(zone, j => open[j]);
        }

        /// <summary>Whether a kept leaf's centre lies farther than reach from its probe.</summary>
        internal static bool FarFromProbe(RoomSpace space, int leaf, float reach) =>
            Vector3.Distance(space.Tree.Centre(leaf), space.Probes[space.ProbeOfLeaf[leaf]]) > reach;

        /// <summary>Per leaf: kept, with its centre within radius of its probe.</summary>
        internal static bool[] NearProbes(RoomSpace space, bool[] ofProbes, float radius)
        {
            var tree = space.Tree;
            var near = new bool[tree.LeafCount];
            for (int i = 0; i < near.Length; i++)
                near[i] = space.Kept[i] && ofProbes[space.ProbeOfLeaf[i]] && Vector3.Distance(tree.Centre(i), space.Probes[space.ProbeOfLeaf[i]]) <= radius;
            return near;
        }

        /// <summary>Solid and dropped leaves take the zone of the nearest kept leaf through solid and dropped leaves, so walls split at their mid-plane.</summary>
        internal static void FloodHidden(RoomTree tree, bool[] kept, int[] zone)
        {
            var flood = new LeafNearest(tree);
            for (int i = 0; i < tree.LeafCount; i++)
            {
                if (!kept[i]) continue;
                for (int k = tree.AdjStart[i]; k < tree.AdjStart[i + 1]; k++)
                    if (!kept[tree.Adj[k]]) flood.Seed(tree.Adj[k], i, zone[i], zone);
            }
            flood.Spread(zone, j => !kept[j]);
        }
    }
}
