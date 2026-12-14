using System;
using System.Collections.Generic;
using System.Numerics;
using ParelVR.WorldSDK;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Measures one opening: the smallest rectangle round its faces, trimmed to where air passes through, the projected
    /// area of the faces inside it plus a half-MinLeaf rim (the true edge lies inside the solid rim leaves), and the plane
    /// settled into the narrowest slice.
    /// </summary>
    internal static class OpeningShape
    {
        internal static RoomOpening Measure(RoomTree tree, bool[] kept, int[] zone, List<(int Low, int High)> faces, int a, int b,
            ParelAudioRoomsSettings.Openings rules)
        {
            var centre = new WeightedSum();
            float largestLeaf = 0;
            var perAxis = Vector3.Zero;
            foreach (var (low, high) in faces)
            {
                var face = LeafFace.Between(tree, low, high);
                centre.Add(face.Centre, face.Area);
                perAxis += Vector3.Abs(face.Normal) * face.Area;
                largestLeaf = Math.Max(largestLeaf, Math.Max(tree.Edge(low), tree.Edge(high)));
            }
            var opening = new RoomOpening { A = a, B = b, Centre = centre.Mean, Interface = perAxis.Length(), Normal = Normal(tree, faces) };
            PlaneAxes(tree, faces, ref opening);
            Extents(tree, faces, ref opening);
            OpeningTrim.Apply(tree, kept, zone, rules.throughDepth, ref opening);
            float projected = Projected(tree, faces, opening);
            OpeningSettle.Apply(tree, kept, zone, Math.Min(rules.mostSlide, Math.Max(largestLeaf, Math.Min(opening.HalfWidth, opening.HalfHeight))), ref opening);
            float rim = tree.MinLeaf * 0.5f;
            opening.Area = projected + 4 * rim * (opening.HalfWidth + opening.HalfHeight);
            opening.HalfWidth += rim;
            opening.HalfHeight += rim;
            return opening;
        }

        /// <summary>The faces' area-weighted mean direction, from A to B; up when they cancel.</summary>
        internal static Vector3 Normal(RoomTree tree, List<(int Low, int High)> faces)
        {
            var vectorArea = Vector3.Zero;
            foreach (var (low, high) in faces)
            {
                var face = LeafFace.Between(tree, low, high);
                vectorArea += face.Normal * face.Area;
            }

            return vectorArea.LengthSquared() > 0 ? Vector3.Normalize(vectorArea) : Vector3.UnitY;
        }

        /// <summary>
        /// Right and Up: the sides of the smallest rectangle round the faces in the opening's plane, so an opening in a
        /// straight wall gets a rectangle square to the wall. Up is the side nearer world +Y; for a level opening, the
        /// longer side.
        /// </summary>
        internal static void PlaneAxes(RoomTree tree, List<(int Low, int High)> faces, ref RoomOpening opening)
        {
            var n = opening.Normal;
            bool horizontal = MathF.Abs(n.Y) > 0.999f;
            var t1 = Vector3.Normalize(Vector3.Cross(horizontal ? Vector3.UnitZ : Vector3.UnitY, n));
            var t2 = Vector3.Cross(n, t1);
            var corners = new List<Vector2>(faces.Count * 4);
            foreach (var (low, high) in faces)
            {
                var face = LeafFace.Between(tree, low, high);
                var (s, t) = face.Halves;
                foreach (var corner in new[] { s + t, s - t, -s + t, -s - t })
                    corners.Add(new Vector2(Vector3.Dot(face.Centre + corner, t1), Vector3.Dot(face.Centre + corner, t2)));
            }
            var side = MinRectangle.Side(corners);
            var major = t1 * side.X + t2 * side.Y;
            var minor = Vector3.Cross(n, major);
            bool majorUp = horizontal
                ? MinRectangle.Span(corners, side) >= MinRectangle.Span(corners, new Vector2(-side.Y, side.X))
                : MathF.Abs(major.Y) >= MathF.Abs(minor.Y);
            var up = majorUp ? major : minor;
            float facing = !horizontal ? up.Y : MathF.Abs(up.Z) > 1e-3f ? up.Z : up.X;
            opening.Up = facing < 0 ? -up : up;
            opening.Right = Vector3.Normalize(Vector3.Cross(opening.Up, n));
        }

        /// <summary>Sets half extents covering every face.</summary>
        static void Extents(RoomTree tree, List<(int Low, int High)> faces, ref RoomOpening opening)
        {
            float halfWidth = 0, halfHeight = 0;
            foreach (var (low, high) in faces)
            {
                var face = LeafFace.Between(tree, low, high);
                var d = face.Centre - opening.Centre;
                halfWidth = Math.Max(halfWidth, MathF.Abs(Vector3.Dot(d, opening.Right)) + face.HalfAlong(opening.Right));
                halfHeight = Math.Max(halfHeight, MathF.Abs(Vector3.Dot(d, opening.Up)) + face.HalfAlong(opening.Up));
            }
            opening.HalfWidth = halfWidth;
            opening.HalfHeight = halfHeight;
        }

        /// <summary>The area, projected on the opening plane, of the faces whose centres lie inside its rectangle.</summary>
        static float Projected(RoomTree tree, List<(int Low, int High)> faces, RoomOpening opening)
        {
            double area = 0;
            foreach (var (low, high) in faces)
            {
                var face = LeafFace.Between(tree, low, high);
                var d = face.Centre - opening.Centre;
                if (MathF.Abs(Vector3.Dot(d, opening.Right)) > opening.HalfWidth || MathF.Abs(Vector3.Dot(d, opening.Up)) > opening.HalfHeight) continue;
                area += face.Area * MathF.Abs(Vector3.Dot(face.Normal, opening.Normal));
            }

            return (float)area;
        }
    }
}
