using System;
using System.Collections.Generic;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Stage 3: probes merged into zones, leaves labelled, interfaces cut to their narrowest section, zones with no narrowing between them joined, openings, walls and the packed lookup.</summary>
    public sealed class RoomZoning
    {
        public int ZoneCount;
        public int[] ZoneOfProbe, ZoneOfLeaf;
        public RoomZone[] Zones;
        public RoomOpening[] Openings;
        public RoomWall[] Walls;
        public int[] Lookup;

        /// <summary>The lookup cube: the tree's origin and root edge in metres.</summary>
        public Vector3 Origin;
        public float RootSize;

        /// <summary>
        /// profileDb[probe, k] is the level at the probe from anchor probe anchors[k]. ZoneOfProbe follows the cut: a probe
        /// takes the zone of the leaf it sits in. open[probe] (optional) marks probes under open sky: touching open probes
        /// start as one cluster, as levels out there are too faint and patchy to compare.
        /// </summary>
        public static RoomZoning Build(RoomSpace space, float[,] profileDb, int[] anchors, IReadOnlyList<ForcedRoom> rooms, RoomZoningSettings settings, bool[] open = null)
        {
            if (profileDb.GetLength(0) != space.Probes.Length || profileDb.GetLength(1) != anchors.Length)
                throw new ArgumentException("profileDb must be [probe count, anchor count].");
            rooms ??= Array.Empty<ForcedRoom>();
            settings ??= new RoomZoningSettings();
            var tree = space.Tree;
            var zoneOfProbe = ZoneMerging.Run(space, profileDb, rooms, settings, open, out var forcedOfZone);
            var zoneOfLeaf = LeafLabels.FromProbes(space, zoneOfProbe);
            ZoneCut.Apply(tree, space.Kept, zoneOfLeaf, forcedOfZone.Count, settings.CutReach);
            var openings = ZoneOpenings.Find(tree, space.Kept, zoneOfLeaf);
            if (ZoneWideMerge.Apply(tree, space.Kept, zoneOfLeaf, forcedOfZone, openings, settings.WideShare))
                openings = ZoneOpenings.Find(tree, space.Kept, zoneOfLeaf);
            for (int p = 0; p < zoneOfProbe.Length; p++) zoneOfProbe[p] = zoneOfLeaf[space.ProbeLeaf[p]];
            LeafLabels.FloodHidden(tree, space.Kept, zoneOfLeaf);
            return new RoomZoning
            {
                ZoneCount = forcedOfZone.Count,
                ZoneOfProbe = zoneOfProbe,
                ZoneOfLeaf = zoneOfLeaf,
                Zones = ZoneStats.Measure(tree, space.Kept, zoneOfLeaf, forcedOfZone, rooms),
                Openings = openings,
                Walls = ZoneWalls.Find(tree, zoneOfLeaf),
                Lookup = RoomLookup.Pack(tree, zoneOfLeaf, space.Kept, settings.LookupLeaf),
                Origin = tree.Origin,
                RootSize = tree.RootSize,
            };
        }

        /// <summary>Zone at a point by decoding <see cref="Lookup"/>; -1 outside the cube or in no zone.</summary>
        public int ZoneAt(Vector3 p) => RoomLookup.ZoneAt(Lookup, Origin, RootSize, p);
    }
}
