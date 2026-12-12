using System.Collections.Generic;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Connected regions of free leaves and which of them are kept (seeded or walkable, and not inside a closed mesh).</summary>
    internal sealed class RoomRegions
    {
        const int SamplesPerKind = 32;

        /// <summary>Region per leaf, -1 for solid leaves.</summary>
        internal readonly int[] OfLeaf;

        internal readonly int Count;

        /// <summary>Largest leaf per region (the lowest index, since leaves are ordered largest first).</summary>
        internal readonly int[] Biggest;

        internal readonly bool[] Keep;

        internal RoomRegions(RoomTree tree, RoomSpaceInput input)
        {
            OfLeaf = Label(tree, input.Area, out Biggest);
            Count = Biggest.Length;
            Keep = Decide(tree, input);
        }

        static int[] Label(RoomTree tree, RoomBox? area, out int[] biggest)
        {
            var region = new int[tree.LeafCount];
            var open = new bool[tree.LeafCount];
            for (int i = 0; i < region.Length; i++)
            {
                region[i] = -1;
                open[i] = !tree.Solid[i] && (area == null || area.Value.Overlaps(tree.Corner(i), tree.Corner(i) + new Vector3(tree.Edge(i))));
            }
            var first = new List<int>();
            var stack = new Stack<int>();
            for (int i = 0; i < region.Length; i++)
            {
                if (!open[i] || region[i] >= 0) continue;
                region[i] = first.Count;
                first.Add(i);
                stack.Push(i);
                while (stack.Count > 0) Visit(tree, open, region, stack, stack.Pop());
            }
            biggest = first.ToArray();
            return region;
        }

        static void Visit(RoomTree tree, bool[] open, int[] region, Stack<int> stack, int i)
        {
            for (int k = tree.AdjStart[i]; k < tree.AdjStart[i + 1]; k++)
            {
                int j = tree.Adj[k];
                if (!open[j] || region[j] >= 0) continue;
                region[j] = region[i];
                stack.Push(j);
            }
        }

        bool[] Decide(RoomTree tree, RoomSpaceInput input)
        {
            var seeded = new bool[Count];
            foreach (var seed in input.Seeds ?? new List<Vector3>())
            {
                int leaf = tree.LeafAt(seed);
                if (leaf >= 0 && OfLeaf[leaf] >= 0) seeded[OfLeaf[leaf]] = true;
            }
            bool[] inside = BatchQuery.Run(input.Inside, Count, r => tree.Centre(Biggest[r]));
            var needsFloor = new bool[Count];
            for (int r = 0; r < Count; r++) needsFloor[r] = !inside[r] && !seeded[r];
            List<int> samples = SampleLeaves(tree, needsFloor);
            bool[] walkable = BatchQuery.Run(input.Walkable, samples.Count, k => tree.Centre(samples[k]));
            var keep = new bool[Count];
            for (int r = 0; r < Count; r++) keep[r] = seeded[r] && !inside[r];
            for (int k = 0; k < samples.Count; k++)
                if (walkable[k]) keep[OfLeaf[samples[k]]] = true;
            return keep;
        }

        /// <summary>Per region: its largest leaves, plus its largest leaves that rest on a solid leaf (floor candidates).</summary>
        List<int> SampleLeaves(RoomTree tree, bool[] wanted)
        {
            var samples = new List<int>();
            var big = new int[Count];
            var floor = new int[Count];
            for (int i = 0; i < tree.LeafCount; i++)
            {
                int r = OfLeaf[i];
                if (r < 0 || !wanted[r]) continue;
                if (big[r] < SamplesPerKind) big[r]++;
                else if (floor[r] < SamplesPerKind && RestsOnSolid(tree, i)) floor[r]++;
                else continue;
                samples.Add(i);
            }
            return samples;
        }

        static bool RestsOnSolid(RoomTree tree, int i)
        {
            for (int k = tree.AdjStart[i]; k < tree.AdjStart[i + 1]; k++)
            {
                int j = tree.Adj[k];
                if (tree.Solid[j] && tree.Y[j] + tree.Size[j] == tree.Y[i]) return true;
            }
            return false;
        }
    }
}
