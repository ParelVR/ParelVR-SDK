using System;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Shrinks an opening's rectangle to the part air passes through: from air at the plane, a straight run through the
    /// pair's air into A's air the through depth behind it and B's air as far ahead. Interface along a ledge outside a
    /// wall, where the air ends at the wall just behind, is no part of the gap, however thin the wall and whatever air
    /// lies past it. An opening with no such part keeps its rectangle.
    /// </summary>
    internal static class OpeningTrim
    {
        internal static void Apply(RoomTree tree, bool[] kept, int[] zone, float through, ref RoomOpening o)
        {
            var grid = new SampleGrid(new Vector2(o.HalfWidth, o.HalfHeight), tree.MinLeaf);
            float u0 = float.MaxValue, u1 = float.MinValue, v0 = float.MaxValue, v1 = float.MinValue;
            for (int u = 0; u < grid.Nu; u++)
                for (int v = 0; v < grid.Nv; v++)
                {
                    float a = grid.U(u), b = grid.V(v);
                    if (!Passes(tree, kept, zone, o, o.Centre + o.Right * a + o.Up * b, through)) continue;
                    (u0, u1) = (Math.Min(u0, a - grid.Du / 2), Math.Max(u1, a + grid.Du / 2));
                    (v0, v1) = (Math.Min(v0, b - grid.Dv / 2), Math.Max(v1, b + grid.Dv / 2));
                }

            if (u0 > u1) return;
            o.Centre += o.Right * ((u0 + u1) * 0.5f) + o.Up * ((v0 + v1) * 0.5f);
            o.HalfWidth = (u1 - u0) * 0.5f;
            o.HalfHeight = (v1 - v0) * 0.5f;
        }

        static bool Passes(RoomTree tree, bool[] kept, int[] zone, RoomOpening o, Vector3 p, float through) =>
            Clear(tree, kept, zone, o, p, -o.Normal * through) && Clear(tree, kept, zone, o, p, o.Normal * through)
            && AirOf(tree, kept, zone, p - o.Normal * through, o.A) && AirOf(tree, kept, zone, p + o.Normal * through, o.B);

        /// <summary>Whether the pair's air runs unbroken from p to p + run, in steps of half the finest leaf.</summary>
        static bool Clear(RoomTree tree, bool[] kept, int[] zone, RoomOpening o, Vector3 p, Vector3 run)
        {
            int steps = Math.Max(1, (int)MathF.Ceiling(run.Length() / (tree.MinLeaf * 0.5f)));
            for (int s = 0; s <= steps; s++)
            {
                Vector3 q = p + run * ((float)s / steps);
                if (!AirOf(tree, kept, zone, q, o.A) && !AirOf(tree, kept, zone, q, o.B)) return false;
            }

            return true;
        }

        static bool AirOf(RoomTree tree, bool[] kept, int[] zone, Vector3 p, int z)
        {
            int leaf = tree.LeafAt(p);
            return leaf >= 0 && kept[leaf] && zone[leaf] == z;
        }
    }
}
