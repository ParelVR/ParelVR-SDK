using System;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Slides an opening along its normal to the middle of the narrowest slice of its rectangle; leaves larger than a wall is thick can hold the cut just outside the doorway.</summary>
    internal static class OpeningSettle
    {
        const int MaxSamples = 4096;

        internal static void Apply(RoomTree tree, bool[] kept, int[] zone, float range, ref RoomOpening opening)
        {
            float step = tree.MinLeaf * 0.5f;
            int steps = (int)(range / step);
            float margin = Math.Max(2 * tree.MinLeaf, 0.5f * Math.Min(opening.HalfWidth, opening.HalfHeight));
            var window = new Vector2(opening.HalfWidth + margin, opening.HalfHeight + margin);
            float spacing = Math.Max(tree.MinLeaf, MathF.Sqrt(4 * window.X * window.Y / MaxSamples));
            int bestOpen = int.MaxValue, bestFrom = 0, bestTo = 0, runFrom = 0, previous = -1;
            for (int s = -steps; s <= steps; s++)
            {
                int open = OpenSamples(tree, kept, zone, opening, window, s * step, spacing);
                if (open != previous) runFrom = s;
                previous = open;
                bool sameRun = open == bestOpen && runFrom == bestFrom;
                bool nearerRun = open == bestOpen && Math.Abs(runFrom + s) < Math.Abs(bestFrom + bestTo);
                if (open < bestOpen || sameRun || nearerRun) (bestOpen, bestFrom, bestTo) = (open, runFrom, s);
            }
            opening.Centre += opening.Normal * ((bestFrom + bestTo) * 0.5f * step);
        }

        /// <summary>How many sample points of a window (half extents) around the opening, moved by offset along the normal, fall in kept space of either zone.</summary>
        static int OpenSamples(RoomTree tree, bool[] kept, int[] zone, RoomOpening o, Vector2 window, float offset, float spacing)
        {
            int nu = Math.Max(1, (int)MathF.Ceiling(2 * window.X / spacing));
            int nv = Math.Max(1, (int)MathF.Ceiling(2 * window.Y / spacing));
            var corner = o.Centre + o.Normal * offset - o.Right * window.X - o.Up * window.Y;
            var du = o.Right * (2 * window.X / nu);
            var dv = o.Up * (2 * window.Y / nv);
            int open = 0;
            for (int u = 0; u < nu; u++)
                for (int v = 0; v < nv; v++)
                {
                    int leaf = tree.LeafAt(corner + du * (u + 0.5f) + dv * (v + 0.5f));
                    if (leaf >= 0 && kept[leaf] && (zone[leaf] == o.A || zone[leaf] == o.B)) open++;
                }
            return open;
        }
    }
}
