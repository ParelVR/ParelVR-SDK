using System;
using System.Collections.Generic;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// The smallest-area rectangle round a set of points in a plane: one of its sides lies along an edge of their convex
    /// hull, so each hull edge is tried (rotating calipers).
    /// </summary>
    internal static class MinRectangle
    {
        /// <summary>The unit direction of one side of the smallest rectangle round the points; UnitX for fewer than three.</summary>
        internal static Vector2 Side(List<Vector2> points)
        {
            List<Vector2> hull = Hull(points);
            Vector2 best = Vector2.UnitX;
            float bestArea = float.PositiveInfinity;
            for (int i = 0; i < hull.Count; i++)
            {
                Vector2 edge = hull[(i + 1) % hull.Count] - hull[i];
                if (edge.LengthSquared() < 1e-12f) continue;
                Vector2 u = Vector2.Normalize(edge), v = new Vector2(-u.Y, u.X);
                float area = Span(hull, u) * Span(hull, v);
                if (area >= bestArea - 1e-6f) continue;
                bestArea = area;
                best = u;
            }

            return best;
        }

        /// <summary>How far the points spread along an axis.</summary>
        internal static float Span(List<Vector2> points, Vector2 axis)
        {
            float min = float.PositiveInfinity, max = float.NegativeInfinity;
            foreach (Vector2 p in points)
            {
                float d = Vector2.Dot(p, axis);
                min = Math.Min(min, d);
                max = Math.Max(max, d);
            }

            return max - min;
        }

        /// <summary>Convex hull, counter-clockwise (Andrew's monotone chain).</summary>
        private static List<Vector2> Hull(List<Vector2> points)
        {
            var sorted = new List<Vector2>(points);
            sorted.Sort((p, q) => p.X != q.X ? p.X.CompareTo(q.X) : p.Y.CompareTo(q.Y));
            var hull = new List<Vector2>();
            for (int pass = 0; pass < 2; pass++)
            {
                int start = hull.Count;
                foreach (Vector2 p in sorted)
                {
                    while (hull.Count >= start + 2 && Cross(hull[hull.Count - 2], hull[hull.Count - 1], p) <= 0f) hull.RemoveAt(hull.Count - 1);
                    hull.Add(p);
                }

                hull.RemoveAt(hull.Count - 1);
                sorted.Reverse();
            }

            return hull;
        }

        private static float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.X - o.X) * (b.Y - o.Y) - (a.Y - o.Y) * (b.X - o.X);
    }
}
