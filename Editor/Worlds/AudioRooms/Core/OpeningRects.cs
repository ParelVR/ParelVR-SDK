using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ParelVR.WorldSDK;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Splits a flat part whose faces fill under the least fill of their rectangle into rectangles that fit: a door under a
    /// window band in one wall, or the slits above and below a pane, become separate openings. Each split is a straight cut
    /// across the part between faces, the one that most shrinks the two rectangles; it is made only when they shrink to
    /// under the split gain of the whole and each side passes at least the smallest split. A regular grille or louvre does not split: no cut
    /// across it shrinks the rectangles.
    /// </summary>
    internal static class OpeningRects
    {
        const int MaxDepth = 3;

        readonly struct FaceBox
        {
            internal readonly (int Low, int High) Face;
            internal readonly float U, V, HalfU, HalfV, Area;

            internal FaceBox((int Low, int High) face, float u, float v, float halfU, float halfV, float area) =>
                (Face, U, V, HalfU, HalfV, Area) = (face, u, v, halfU, halfV, area);
        }

        struct Bounds
        {
            float u0, u1, v0, v1;

            internal static Bounds Empty => new Bounds { u0 = float.MaxValue, u1 = float.MinValue, v0 = float.MaxValue, v1 = float.MinValue };

            internal float Area => u1 < u0 ? 0 : (u1 - u0) * (v1 - v0);

            internal void Add(FaceBox b)
            {
                u0 = MathF.Min(u0, b.U - b.HalfU);
                u1 = MathF.Max(u1, b.U + b.HalfU);
                v0 = MathF.Min(v0, b.V - b.HalfV);
                v1 = MathF.Max(v1, b.V + b.HalfV);
            }
        }

        internal static List<List<(int Low, int High)>> Split(RoomTree tree, List<(int Low, int High)> part, ParelAudioRoomsSettings.Openings rules)
        {
            var axes = new RoomOpening { Normal = OpeningShape.Normal(tree, part) };
            OpeningShape.PlaneAxes(tree, part, ref axes);
            var boxes = part.ConvertAll(f => Box(tree, f, axes));
            var rects = new List<List<(int Low, int High)>>();
            Cut(boxes, 0, rects, rules);
            return rects;
        }

        static FaceBox Box(RoomTree tree, (int Low, int High) f, RoomOpening axes)
        {
            var face = LeafFace.Between(tree, f.Low, f.High);
            return new FaceBox(f, Vector3.Dot(face.Centre, axes.Right), Vector3.Dot(face.Centre, axes.Up), face.HalfAlong(axes.Right), face.HalfAlong(axes.Up),
                face.Area * MathF.Abs(Vector3.Dot(face.Normal, axes.Normal)));
        }

        static void Cut(List<FaceBox> boxes, int depth, List<List<(int Low, int High)>> rects, ParelAudioRoomsSettings.Openings rules)
        {
            var whole = Bounds.Empty;
            float area = 0;
            foreach (var b in boxes)
            {
                whole.Add(b);
                area += b.Area;
            }

            if (depth < MaxDepth && area < rules.leastFill * whole.Area && Best(boxes, rules.splitGain * whole.Area, rules.smallestSplit, out var first, out var second))
            {
                Cut(first, depth + 1, rects, rules);
                Cut(second, depth + 1, rects, rules);
                return;
            }

            rects.Add(boxes.ConvertAll(b => b.Face));
        }

        /// <summary>The cut along either axis whose two rectangles add up to least, if under limit with minArea each side.</summary>
        static bool Best(List<FaceBox> boxes, float limit, float minArea, out List<FaceBox> first, out List<FaceBox> second)
        {
            (first, second) = (null, null);
            foreach (bool alongU in new[] { true, false })
            {
                var sorted = boxes.OrderBy(b => alongU ? b.U : b.V).ToList();
                float Key(int i) => alongU ? sorted[i].U : sorted[i].V;
                var before = new float[sorted.Count];
                var bounds = Bounds.Empty;
                float area = 0;
                for (int i = 0; i < sorted.Count; i++)
                {
                    bounds.Add(sorted[i]);
                    area += sorted[i].Area;
                    before[i] = bounds.Area;
                }

                float total = area, after = 0;
                bounds = Bounds.Empty;
                for (int i = sorted.Count - 1; i > 0; i--)
                {
                    bounds.Add(sorted[i]);
                    after += sorted[i].Area;
                    if (Key(i) <= Key(i - 1) || after < minArea || total - after < minArea) continue;
                    float sum = before[i - 1] + bounds.Area;
                    if (sum >= limit) continue;
                    limit = sum;
                    first = sorted.GetRange(0, i);
                    second = sorted.GetRange(i, sorted.Count - i);
                }
            }

            return first != null;
        }
    }
}
