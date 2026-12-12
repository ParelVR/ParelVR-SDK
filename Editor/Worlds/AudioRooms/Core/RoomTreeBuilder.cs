using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Builds the octree level by level, asking Overlaps about every node of a level in large batches.</summary>
    internal static class RoomTreeBuilder
    {
        internal static RoomTree Build(RoomSpaceInput input)
        {
            var nodes = new List<int> { 0 };
            var leaves = new LeafBuffer();
            var level = new NodeLevel();
            level.Add(0, 0, 0, 0);
            int size = 1 << input.Depth;
            while (level.Count > 0)
            {
                bool[] touched = Query(input.Overlaps, input, level, size);
                bool[] full = Full(input, level, size, touched);
                bool[] split = Splits(input, level, size, touched, full);
                bool[] solid = Coarse(input, level, size, touched, full, split);
                long splits = split.LongCount(s => s);
                if (leaves.Count + level.Count - splits + 8 * splits > input.LeafBudget) throw new RoomBudgetException(input.LeafBudget);
                var next = new NodeLevel();
                for (int k = 0; k < level.Count; k++)
                {
                    if (split[k]) Split(nodes, level, k, size, next);
                    else
                    {
                        nodes[level.Node[k]] = ~leaves.Count;
                        leaves.Add(level.X[k], level.Y[k], level.Z[k], size, solid[k]);
                    }
                }
                level = next;
                size >>= 1;
            }
            return leaves.ToTree(input, nodes.ToArray());
        }

        static void Split(List<int> nodes, NodeLevel level, int k, int size, NodeLevel next)
        {
            int first = nodes.Count;
            nodes[level.Node[k]] = first;
            int half = size >> 1;
            for (int c = 0; c < 8; c++)
            {
                nodes.Add(0);
                next.Add(first + c, level.X[k] + (c & 1) * half, level.Y[k] + ((c >> 1) & 1) * half, level.Z[k] + ((c >> 2) & 1) * half);
            }
        }

        static bool[] Query(System.Func<RoomBox[], bool[]> ask, RoomSpaceInput input, NodeLevel level, int size)
        {
            var all = new int[level.Count];
            for (int k = 0; k < all.Length; k++) all[k] = k;
            return Query(ask, input, level, size, all);
        }

        static bool[] Query(System.Func<RoomBox[], bool[]> ask, RoomSpaceInput input, NodeLevel level, int size, int[] which)
        {
            var edge = new Vector3(size * input.MinLeaf);
            return BatchQuery.Run(ask, which.Length, k =>
            {
                var min = input.Origin + new Vector3(level.X[which[k]], level.Y[which[k]], level.Z[which[k]]) * input.MinLeaf;
                return new RoomBox(min, min + edge);
            });
        }

        /// <summary>Per node of the level: split it? Only touched nodes that are not wholly solid, and below CoarseLeaf only near geometry that needs detail.</summary>
        static bool[] Splits(RoomSpaceInput input, NodeLevel level, int size, bool[] touched, bool[] full)
        {
            var split = new bool[level.Count];
            if (size <= 1) return split;
            for (int k = 0; k < split.Length; k++) split[k] = touched[k] && !full[k];
            if (input.NeedsDetail == null || size * input.MinLeaf > input.CoarseLeaf) return split;
            int[] which = Enumerable.Range(0, level.Count).Where(k => split[k]).ToArray();
            bool[] answer = Query(input.NeedsDetail, input, level, size, which);
            for (int i = 0; i < which.Length; i++) split[which[i]] = answer[i];
            return split;
        }

        /// <summary>
        /// Per node of the level: is it solid if it stays a leaf? A node left coarse because only ground touches it is
        /// solid when the ground reaches its middle half, so ground that merely touches its face does not raise the floor.
        /// </summary>
        static bool[] Coarse(RoomSpaceInput input, NodeLevel level, int size, bool[] touched, bool[] full, bool[] split)
        {
            var solid = (bool[])touched.Clone();
            int[] which = Enumerable.Range(0, level.Count).Where(k => size > 1 && touched[k] && !full[k] && !split[k]).ToArray();
            if (which.Length == 0) return solid;
            float inset = size * input.MinLeaf * 0.25f;
            bool[] answer = BatchQuery.Run(input.Overlaps, which.Length, i =>
            {
                int k = which[i];
                var min = input.Origin + new Vector3(level.X[k], level.Y[k], level.Z[k]) * input.MinLeaf;
                return new RoomBox(min + new Vector3(inset), min + new Vector3(size * input.MinLeaf - inset));
            });
            for (int i = 0; i < which.Length; i++) solid[which[i]] = answer[i];
            return solid;
        }

        /// <summary>Per node of the level: touched and wholly solid, so it stays one solid leaf.</summary>
        static bool[] Full(RoomSpaceInput input, NodeLevel level, int size, bool[] touched)
        {
            var full = new bool[level.Count];
            if (size <= 1 || input.Contained == null) return full;
            int[] which = Enumerable.Range(0, level.Count).Where(k => touched[k]).ToArray();
            bool[] answer = Query(input.Contained, input, level, size, which);
            for (int i = 0; i < which.Length; i++) full[which[i]] = answer[i];
            return full;
        }
    }
}
