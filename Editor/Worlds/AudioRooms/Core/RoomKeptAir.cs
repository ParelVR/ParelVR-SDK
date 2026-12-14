using System.Collections.Generic;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Which free leaves are kept: air grown from the seeds through every place a PlayerWidth box fits, then the air
    /// within AirToWalls of it (straight-line, from the roomy leaves' boxes) out to the walls, plus all air in Room boxes. Air behind slits narrower than the box (the hollows of shells, gaps
    /// between double floors, cracks in walls) is never reached, however big it is.
    /// </summary>
    internal static class RoomKeptAir
    {
        internal static bool[] Find(RoomTree tree, RoomSpaceInput input)
        {
            bool[] free = FreeInArea(tree, input.Area, input.UnderGround);
            bool[] roomy = Roomy(tree, input, free);
            var kept = new bool[tree.LeafCount];
            foreach (int i in Grown(tree, input.Seeds, roomy)) kept[i] = true;
            var near = new LeafNearest(tree);
            for (int i = 0; i < kept.Length; i++)
                if (kept[i]) Around(tree, near, i, j => free[j] && !kept[j]);
            near.Spread(null, j => free[j] && !kept[j], input.AirToWalls);
            for (int i = 0; i < kept.Length; i++) kept[i] |= free[i] && (near.Distance(i) <= input.AirToWalls || InRooms(tree.Centre(i), input.Rooms));
            return kept;
        }

        /// <summary>The roomy leaves the seeds reach through roomy leaves.</summary>
        static List<int> Grown(RoomTree tree, List<Vector3> seeds, bool[] roomy)
        {
            var flood = new LeafFlood(tree);
            foreach (Vector3 seed in seeds ?? new List<Vector3>())
            {
                int leaf = tree.LeafAt(seed);
                if (leaf >= 0 && roomy[leaf]) flood.Seed(leaf, 0);
            }

            flood.Spread(null, j => roomy[j], float.PositiveInfinity);
            return flood.Reached;
        }

        /// <summary>Seeds the passable neighbours of a leaf, measured to its box.</summary>
        static void Around(RoomTree tree, LeafNearest near, int leaf, System.Func<int, bool> passable)
        {
            for (int k = tree.AdjStart[leaf]; k < tree.AdjStart[leaf + 1]; k++)
                if (passable(tree.Adj[k])) near.Seed(tree.Adj[k], leaf, 0, null);
        }

        internal static bool InRooms(Vector3 p, List<RoomBox> rooms)
        {
            if (rooms == null) return false;
            foreach (RoomBox r in rooms)
                if (r.Contains(p)) return true;
            return false;
        }

        static bool[] FreeInArea(RoomTree tree, RoomBox? area, System.Func<Vector3, Vector3, bool> underGround)
        {
            var free = new bool[tree.LeafCount];
            System.Threading.Tasks.Parallel.For(0, free.Length, i =>
            {
                if (tree.Solid[i]) return;
                Vector3 min = tree.Corner(i), max = min + new Vector3(tree.Edge(i));
                free[i] = (area == null || area.Value.Overlaps(min, max)) && (underGround == null || !underGround(min, max));
            });
            return free;
        }

        /// <summary>Per leaf: free, and a PlayerWidth box round its centre touches nothing (always so for leaves that big).</summary>
        static bool[] Roomy(RoomTree tree, RoomSpaceInput input, bool[] free)
        {
            var roomy = new bool[tree.LeafCount];
            var small = new List<int>();
            for (int i = 0; i < roomy.Length; i++)
            {
                if (!free[i]) continue;
                if (tree.Edge(i) >= input.PlayerWidth) roomy[i] = true;
                else small.Add(i);
            }

            var half = new Vector3(input.PlayerWidth * 0.5f);
            bool[] touched = BatchQuery.Run(input.Overlaps, small.Count, k => new RoomBox(tree.Centre(small[k]) - half, tree.Centre(small[k]) + half));
            for (int k = 0; k < small.Count; k++) roomy[small[k]] = !touched[k];
            return roomy;
        }
    }
}
