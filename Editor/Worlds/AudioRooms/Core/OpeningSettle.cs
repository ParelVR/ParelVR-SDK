using System;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Slides an opening along its normal to the middle of the narrowest slice of its rectangle; leaves larger than a
    /// wall is thick can hold the cut just outside the doorway. A slice is judged by its open share inside the
    /// rectangle, then inside a margin round it: the margin finds the wall round a doorway, but must not decide alone,
    /// as round an opening the size of a whole wall it lies in the open air beside the building. A slice with no open
    /// sample inside the rectangle (in the ground under a level opening) passes nothing and is never chosen. It slides at
    /// most the given range, even beside coarse open-air leaves: a wide opening whose rectangle reaches past its side's end onto
    /// a wall or a floor would otherwise slide into the zone, off the border it stands for.
    /// </summary>
    internal static class OpeningSettle
    {
        const long Weight = 1L << 32;

        internal static void Apply(RoomTree tree, bool[] kept, int[] zone, float range, ref RoomOpening opening)
        {
            float step = tree.MinLeaf * 0.5f;
            int steps = (int)(range / step);
            float margin = Math.Max(2 * tree.MinLeaf, 0.5f * Math.Min(opening.HalfWidth, opening.HalfHeight));
            var rect = new Vector2(opening.HalfWidth, opening.HalfHeight);
            var grid = new SampleGrid(rect + new Vector2(margin), tree.MinLeaf);
            long bestOpen = long.MaxValue, previous = -1;
            int bestFrom = 0, bestTo = 0, runFrom = 0;
            for (int s = -steps; s <= steps; s++)
            {
                long open = OpenSamples(tree, kept, zone, opening, rect, grid, s * step);
                if (open < Weight)
                {
                    previous = -1;
                    continue;
                }

                if (open != previous) runFrom = s;
                previous = open;
                bool sameRun = open == bestOpen && runFrom == bestFrom;
                bool nearerRun = open == bestOpen && Math.Abs(runFrom + s) < Math.Abs(bestFrom + bestTo);
                if (open < bestOpen || sameRun || nearerRun) (bestOpen, bestFrom, bestTo) = (open, runFrom, s);
            }

            opening.Centre += opening.Normal * ((bestFrom + bestTo) * 0.5f * step);
        }

        /// <summary>
        /// Sample points of a grid over a window round the opening, moved by offset along the normal, that fall in kept
        /// space of either zone: those inside the rectangle weigh Weight each, those in the margin one each.
        /// </summary>
        static long OpenSamples(RoomTree tree, bool[] kept, int[] zone, RoomOpening o, Vector2 rect, SampleGrid grid, float offset)
        {
            var middle = o.Centre + o.Normal * offset;
            long open = 0;
            for (int u = 0; u < grid.Nu; u++)
                for (int v = 0; v < grid.Nv; v++)
                {
                    float a = grid.U(u), b = grid.V(v);
                    int leaf = tree.LeafAt(middle + o.Right * a + o.Up * b);
                    if (leaf < 0 || !kept[leaf] || (zone[leaf] != o.A && zone[leaf] != o.B)) continue;
                    open += Math.Abs(a) <= rect.X && Math.Abs(b) <= rect.Y ? Weight : 1;
                }

            return open;
        }
    }
}
