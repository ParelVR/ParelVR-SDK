using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ParelVR.WorldSDK;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Splits one connected piece of an interface into nearly flat parts, so each part's rectangle lies where the sound
    /// passes. A piece can wrap round a room open on several sides, or round the gap under its eaves, and one rectangle
    /// for it would sit in the middle of the room. Leaf faces only point along the axes, so the bend is judged on
    /// normals averaged over the smoothing radius: a slanted slot's staircase of faces stays one part. Where the bake
    /// coarsened the finest leaf, the smoothing radius grows to SmoothLeaves of them and the flatness to FlatLeaves, so
    /// that a doorway turned off the axes is still one opening.
    /// </summary>
    internal sealed class OpeningParts
    {
        private const float SmoothLeaves = 4f;
        private const float FlatLeaves = 2f;

        private readonly ParelAudioRoomsSettings.Openings _rules;
        private readonly float _leastBendCos, _smoothing, _flatness;
        private readonly RoomTree _tree;
        private readonly int[] _zone;
        private readonly List<(int Low, int High)> _faces;
        private readonly LeafFace[] _shape;
        private readonly Dictionary<int, List<int>> _ofLeaf = new Dictionary<int, List<int>>();
        private readonly int[] _mark;

        private OpeningParts(RoomTree tree, int[] zone, List<(int Low, int High)> faces, ParelAudioRoomsSettings.Openings rules)
        {
            (_tree, _zone, _faces, _rules) = (tree, zone, faces, rules);
            _leastBendCos = MathF.Cos(rules.mostBend * MathF.PI / 180f);
            _smoothing = Math.Max(rules.smoothing, SmoothLeaves * tree.MinLeaf);
            _flatness = Math.Max(rules.flatness, FlatLeaves * tree.MinLeaf);
            _shape = new LeafFace[faces.Count];
            _mark = new int[faces.Count];
            for (int f = 0; f < faces.Count; f++)
            {
                _shape[f] = LeafFace.Between(tree, faces[f].Low, faces[f].High);
                Index(faces[f].Low, f);
                Index(faces[f].High, f);
            }
        }

        internal static List<List<(int Low, int High)>> Split(RoomTree tree, int[] zone, List<(int Low, int High)> faces,
            ParelAudioRoomsSettings.Openings rules) =>
            new OpeningParts(tree, zone, faces, rules).Parts();

        private List<List<(int Low, int High)>> Parts()
        {
            var smooth = new Vector3[_faces.Count];
            for (int f = 0; f < smooth.Length; f++) smooth[f] = Smoothed(f);
            var part = new int[_faces.Count];
            Array.Fill(part, -1);
            int count = 0;
            var seeds = Enumerable.Range(0, _faces.Count)
                .OrderByDescending(f => Vector3.Dot(smooth[f], _shape[f].Normal))
                .ThenByDescending(f => _shape[f].Area);
            foreach (int seed in seeds)
                if (part[seed] < 0) Grow(seed, count++, part, smooth);
            JoinSmall(part, count);
            JoinFlat(part);
            var parts = new List<(int Low, int High)>[count];
            for (int f = 0; f < part.Length; f++) (parts[part[f]] ??= new List<(int Low, int High)>()).Add(_faces[f]);
            return parts.Where(p => p != null).ToList();
        }

        /// <summary>
        /// Labels the faces reached from the seed through faces bent less than the most bend from it. Seeds go flattest first,
        /// so a part starts inside a wall rather than at a corner, where the averaged normal leans towards both walls.
        /// </summary>
        private void Grow(int seed, int label, int[] part, Vector3[] smooth)
        {
            var queue = new Queue<int>();
            part[seed] = label;
            queue.Enqueue(seed);
            while (queue.TryDequeue(out int f))
            {
                foreach (int g in Neighbours(f))
                {
                    if (part[g] >= 0 || Vector3.Dot(smooth[g], smooth[seed]) < _leastBendCos) continue;
                    part[g] = label;
                    queue.Enqueue(g);
                }
            }
        }

        /// <summary>Parts under the smallest part join the largest part they touch, smallest first: the strips left at corners and edges.</summary>
        private void JoinSmall(int[] part, int count)
        {
            var area = new double[count];
            for (int f = 0; f < part.Length; f++) area[part[f]] += _shape[f].Area;
            foreach (int p in Enumerable.Range(0, count).OrderBy(p => area[p]).ToList())
            {
                if (area[p] >= _rules.smallestPart || area[p] <= 0.0) continue;
                int best = -1;
                for (int f = 0; f < part.Length; f++)
                {
                    if (part[f] != p) continue;
                    foreach (int g in Neighbours(f))
                        if (part[g] != p && (best < 0 || area[part[g]] > area[best])) best = part[g];
                }

                if (best < 0) continue;
                for (int f = 0; f < part.Length; f++)
                    if (part[f] == p) part[f] = best;
                area[best] += area[p];
                area[p] = 0.0;
            }
        }

        /// <summary>
        /// Touching parts that together lie within the flatness of one plane become one: a cut across a corner is a
        /// staircase whose straight runs can outgrow the smoothing radius, yet it passes sound like one slanted rectangle.
        /// </summary>
        private void JoinFlat(int[] part)
        {
            for (bool joined = true; joined;)
            {
                joined = false;
                foreach ((int p, int q) in TouchingParts(part))
                {
                    if (!Flat(part, p, q)) continue;
                    for (int f = 0; f < part.Length; f++)
                        if (part[f] == q) part[f] = p;
                    joined = true;
                    break;
                }
            }
        }

        private HashSet<(int, int)> TouchingParts(int[] part)
        {
            var pairs = new HashSet<(int, int)>();
            for (int f = 0; f < part.Length; f++)
                foreach (int g in Neighbours(f))
                    if (part[g] != part[f]) pairs.Add((Math.Min(part[f], part[g]), Math.Max(part[f], part[g])));
            return pairs;
        }

        /// <summary>Whether the faces of two parts lie within the flatness of their joint plane, without folding back on themselves.</summary>
        private bool Flat(int[] part, int p, int q)
        {
            var vectorArea = Vector3.Zero;
            var centre = Vector3.Zero;
            float area = 0f;
            for (int f = 0; f < part.Length; f++)
            {
                if (part[f] != p && part[f] != q) continue;
                vectorArea += _shape[f].Normal * _shape[f].Area;
                centre += _shape[f].Centre * _shape[f].Area;
                area += _shape[f].Area;
            }

            if (vectorArea.Length() < 0.5f * area) return false;
            centre /= area;
            var normal = Vector3.Normalize(vectorArea);
            for (int f = 0; f < part.Length; f++)
                if ((part[f] == p || part[f] == q) && MathF.Abs(Vector3.Dot(_shape[f].Centre - centre, normal)) > _flatness) return false;
            return true;
        }

        /// <summary>The area-weighted mean normal of the faces round a face, within the smoothing radius or its own size.</summary>
        private Vector3 Smoothed(int f)
        {
            float reach = Math.Max(_smoothing, _shape[f].Edge);
            int stamp = f + 1;
            var sum = Vector3.Zero;
            var queue = new Queue<int>();
            _mark[f] = stamp;
            queue.Enqueue(f);
            while (queue.TryDequeue(out int g))
            {
                sum += _shape[g].Normal * _shape[g].Area;
                foreach (int h in Neighbours(g))
                {
                    if (_mark[h] == stamp || Vector3.Distance(_shape[h].Centre, _shape[f].Centre) > reach) continue;
                    _mark[h] = stamp;
                    queue.Enqueue(h);
                }
            }

            return sum.LengthSquared() > 0f ? Vector3.Normalize(sum) : _shape[f].Normal;
        }

        /// <summary>Faces that share a leaf with this one, or sit on a leaf beside one of its leaves in the same zone.</summary>
        private IEnumerable<int> Neighbours(int f)
        {
            foreach (int leaf in new[] { _faces[f].Low, _faces[f].High })
            {
                foreach (int g in _ofLeaf[leaf])
                    if (g != f) yield return g;
                for (int k = _tree.AdjStart[leaf]; k < _tree.AdjStart[leaf + 1]; k++)
                {
                    int next = _tree.Adj[k];
                    if (_zone[next] != _zone[leaf] || !_ofLeaf.TryGetValue(next, out List<int> beside)) continue;
                    foreach (int g in beside) yield return g;
                }
            }
        }

        private void Index(int leaf, int face)
        {
            if (!_ofLeaf.TryGetValue(leaf, out List<int> list)) _ofLeaf.Add(leaf, list = new List<int>());
            list.Add(face);
        }
    }
}
