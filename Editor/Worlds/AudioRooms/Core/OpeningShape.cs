using System;
using System.Collections.Generic;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Measures one opening: projected face area plus a half-MinLeaf rim (the true edge lies inside the solid rim leaves), a PCA rectangle, and the plane settled into the narrowest slice.</summary>
    internal static class OpeningShape
    {
        internal static RoomOpening Measure(RoomTree tree, bool[] kept, int[] zone, List<(int Low, int High)> faces, int a, int b)
        {
            var centre = new WeightedSum();
            var vectorArea = Vector3.Zero;
            float largestLeaf = 0;
            foreach (var (low, high) in faces)
            {
                var face = LeafFace.Between(tree, low, high);
                centre.Add(face.Centre, face.Area);
                vectorArea += face.Normal * face.Area;
                largestLeaf = Math.Max(largestLeaf, Math.Max(tree.Edge(low), tree.Edge(high)));
            }
            var opening = new RoomOpening { A = a, B = b, Centre = centre.Mean };
            opening.Normal = vectorArea.LengthSquared() > 0 ? Vector3.Normalize(vectorArea) : Vector3.UnitY;
            PlaneAxes(tree, faces, ref opening);
            float projected = Extents(tree, faces, ref opening);
            OpeningSettle.Apply(tree, kept, zone, Math.Max(largestLeaf, Math.Min(opening.HalfWidth, opening.HalfHeight)), ref opening);
            float rim = tree.MinLeaf * 0.5f;
            opening.Area = projected + 4 * rim * (opening.HalfWidth + opening.HalfHeight);
            opening.HalfWidth += rim;
            opening.HalfHeight += rim;
            return opening;
        }

        /// <summary>Right and Up from the area-weighted principal axes in the plane; Up is the one nearest world +Y.</summary>
        static void PlaneAxes(RoomTree tree, List<(int Low, int High)> faces, ref RoomOpening opening)
        {
            var n = opening.Normal;
            bool horizontal = MathF.Abs(n.Y) > 0.999f;
            var t1 = Vector3.Normalize(Vector3.Cross(horizontal ? Vector3.UnitZ : Vector3.UnitY, n));
            var t2 = Vector3.Cross(n, t1);
            double cxx = 0, cyy = 0, cxy = 0;
            foreach (var (low, high) in faces)
            {
                var face = LeafFace.Between(tree, low, high);
                var d = face.Centre - opening.Centre;
                double u = Vector3.Dot(d, t1), v = Vector3.Dot(d, t2);
                cxx += face.Area * u * u;
                cyy += face.Area * v * v;
                cxy += face.Area * u * v;
            }
            bool elongated = Math.Sqrt((cxx - cyy) * (cxx - cyy) + 4 * cxy * cxy) > 0.1 * (cxx + cyy);
            float angle = elongated ? (float)(0.5 * Math.Atan2(2 * cxy, cxx - cyy)) : 0;
            var major = t1 * MathF.Cos(angle) + t2 * MathF.Sin(angle);
            var minor = Vector3.Cross(n, major);
            var up = horizontal || MathF.Abs(major.Y) >= MathF.Abs(minor.Y) ? major : minor;
            float facing = !horizontal ? up.Y : MathF.Abs(up.Z) > 1e-3f ? up.Z : up.X;
            opening.Up = facing < 0 ? -up : up;
            opening.Right = Vector3.Normalize(Vector3.Cross(opening.Up, n));
        }

        /// <summary>Sets half extents covering every face; returns the face area projected on the opening plane.</summary>
        static float Extents(RoomTree tree, List<(int Low, int High)> faces, ref RoomOpening opening)
        {
            float halfWidth = 0, halfHeight = 0;
            double area = 0;
            foreach (var (low, high) in faces)
            {
                var face = LeafFace.Between(tree, low, high);
                area += face.Area * MathF.Abs(Vector3.Dot(face.Normal, opening.Normal));
                var s = LeafFace.AxisVector((face.Axis + 1) % 3) * (face.Edge * 0.5f);
                var t = LeafFace.AxisVector((face.Axis + 2) % 3) * (face.Edge * 0.5f);
                var d = face.Centre - opening.Centre;
                halfWidth = Math.Max(halfWidth, Reach(d, s, t, opening.Right));
                halfHeight = Math.Max(halfHeight, Reach(d, s, t, opening.Up));
            }
            opening.HalfWidth = halfWidth;
            opening.HalfHeight = halfHeight;
            return (float)area;
        }

        static float Reach(Vector3 offset, Vector3 s, Vector3 t, Vector3 axis) =>
            MathF.Abs(Vector3.Dot(offset, axis)) + MathF.Abs(Vector3.Dot(s, axis)) + MathF.Abs(Vector3.Dot(t, axis));
    }
}
