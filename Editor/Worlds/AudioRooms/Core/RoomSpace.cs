using System;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Stage 1: the octree, which free space is kept, the probes and their cells.</summary>
    public sealed class RoomSpace
    {
        public readonly RoomTree Tree;

        /// <summary>Per leaf: a free leaf in a kept region.</summary>
        public readonly bool[] Kept;

        public readonly Vector3[] Probes;

        /// <summary>Per probe: the leaf it sits in.</summary>
        public readonly int[] ProbeLeaf;

        /// <summary>Per leaf: nearest probe by path through kept leaves, -1 for leaves that are not kept.</summary>
        public readonly int[] ProbeOfLeaf;

        /// <summary>Per probe: the probes whose cells share a face with its cell, ascending.</summary>
        public readonly int[][] ProbeNeighbours;

        RoomSpace(RoomTree tree, bool[] kept, Vector3[] probes, int[] probeLeaf)
        {
            Tree = tree;
            Kept = kept;
            Probes = probes;
            ProbeLeaf = probeLeaf;
            ProbeOfLeaf = RoomProbeCells.Assign(tree, kept, probeLeaf);
            ProbeNeighbours = RoomProbeCells.Neighbours(tree, ProbeOfLeaf, probes.Length);
        }

        /// <summary>Builds the space. Throws <see cref="RoomBudgetException"/> when the octree exceeds the leaf budget.</summary>
        public static RoomSpace Build(RoomSpaceInput input)
        {
            Validate(input);
            var tree = RoomTreeBuilder.Build(input);
            var regions = new RoomRegions(tree, input);
            var kept = new bool[tree.LeafCount];
            for (int i = 0; i < kept.Length; i++) kept[i] = regions.OfLeaf[i] >= 0 && regions.Keep[regions.OfLeaf[i]];
            RoomProbePlacement.Place(tree, kept, regions, input.ProbeSpacing, out var probes, out var probeLeaf);
            return new RoomSpace(tree, kept, probes, probeLeaf);
        }

        /// <summary>Up to count probe indices spread by farthest-point sampling; the same space always gives the same anchors.</summary>
        public int[] ChooseAnchors(int count) => RoomAnchors.Choose(Probes, count);

        static void Validate(RoomSpaceInput input)
        {
            if (input.Overlaps == null || input.Inside == null || input.Walkable == null)
                throw new ArgumentException("Overlaps, Inside and Walkable are required.");
            if (input.Depth < 1 || input.Depth > 20) throw new ArgumentException("Depth must be 1..20.");
            if (!(input.MinLeaf > 0) || !(input.ProbeSpacing > 0)) throw new ArgumentException("MinLeaf and ProbeSpacing must be positive.");
        }
    }
}
