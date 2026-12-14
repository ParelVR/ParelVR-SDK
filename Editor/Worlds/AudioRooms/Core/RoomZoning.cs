using System;
using System.Collections.Generic;
using System.Numerics;
using ParelVR.WorldSDK;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Stage 3: probes merged into zones, leaves labelled, interfaces cut to their narrowest section, zones of one kind with no narrowing between them joined, openings, walls and the packed lookup.</summary>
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
        /// open[probe] marks probes under open sky; the others are covered. profileDb[row, k] is the level from the k-th
        /// anchor at the covered probe with rowOfProbe[probe] == row (-1 for open probes). Open and covered probes never
        /// share a zone but for tiny ones. sky tells open air at leaves by the same rule, roof a roof overhead. ZoneOfProbe
        /// follows the cut: a probe takes the zone of the leaf it sits in.
        /// </summary>
        public static RoomZoning Build(RoomSpace space, float[,] profileDb, int[] rowOfProbe, IReadOnlyList<ForcedRoom> rooms,
            ParelAudioRoomsSettings.Splitting splitting, ParelAudioRoomsSettings.Openings openingSettings, float lookupCell, bool[] open,
            bool[] deep, LeafCheck sky, LeafCheck roof)
        {
            if (rowOfProbe.Length != space.Probes.Length || open.Length != space.Probes.Length)
                throw new ArgumentException("rowOfProbe and open need one entry per probe.");
            rooms ??= Array.Empty<ForcedRoom>();
            var tree = space.Tree;
            var zoneOfProbe = ZoneMerging.Run(space, profileDb, rowOfProbe, rooms, splitting, open, deep, sky, roof, out var forcedOfZone, out var openOfZone);
            var zoneOfLeaf = LeafLabels.FromProbes(space, zoneOfProbe);
            LeafLabels.OpenAir(space, zoneOfLeaf, forcedOfZone, openOfZone, splitting.openAirReach, sky);
            ZoneCut.Apply(tree, space.Kept, zoneOfLeaf, openOfZone, LeafLabels.NearProbes(space, deep, splitting.pinRadius), splitting);
            var openings = ZoneOpenings.Find(tree, space.Kept, zoneOfLeaf, openingSettings);
            if (ZoneWideMerge.Apply(tree, space.Kept, zoneOfLeaf, forcedOfZone, openOfZone, openings, splitting.wideShare, splitting.smallestRoom))
                openings = ZoneOpenings.Find(tree, space.Kept, zoneOfLeaf, openingSettings);
            for (int p = 0; p < zoneOfProbe.Length; p++) zoneOfProbe[p] = zoneOfLeaf[space.ProbeLeaf[p]];
            LeafLabels.FloodHidden(tree, space.Kept, zoneOfLeaf);
            return new RoomZoning
            {
                ZoneCount = forcedOfZone.Count,
                ZoneOfProbe = zoneOfProbe,
                ZoneOfLeaf = zoneOfLeaf,
                Zones = ZoneStats.Measure(tree, space.Kept, zoneOfLeaf, forcedOfZone, openOfZone, rooms),
                Openings = openings,
                Walls = ZoneWalls.Find(tree, zoneOfLeaf),
                Lookup = RoomLookup.Pack(tree, zoneOfLeaf, space.Kept, lookupCell),
                Origin = tree.Origin,
                RootSize = tree.RootSize,
            };
        }

        /// <summary>Zone at a point by decoding <see cref="Lookup"/>; -1 outside the cube or in no zone.</summary>
        public int ZoneAt(Vector3 p) => RoomLookup.ZoneAt(Lookup, Origin, RootSize, p);
    }
}
