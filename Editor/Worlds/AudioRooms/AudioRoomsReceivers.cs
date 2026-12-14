using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// The probes as listening spheres: finds which spheres a stretch of ray passes and how far it runs inside each.
    /// Spheres are filed in every cell of a grid they reach, the cells as big as a sphere. Only the part of a stretch inside
    /// the box round all spheres is walked: rays fly hundreds of metres where no probe is.
    /// </summary>
    internal sealed class AudioRoomsReceivers
    {
        internal const int MaxPerStretch = 64;

        private readonly Vector3[] _centres;
        private readonly float _radius, _cell;
        private readonly Vector3 _min, _max;
        private readonly Dictionary<Vector3Int, List<int>> _cells = new Dictionary<Vector3Int, List<int>>();

        internal AudioRoomsReceivers(Vector3[] centres, float radius)
        {
            _centres = centres;
            _radius = radius;
            _cell = radius * 2f;
            _min = _max = centres.Length > 0 ? centres[0] : Vector3.zero;
            for (int p = 0; p < centres.Length; p++)
            {
                File(p);
                _min = Vector3.Min(_min, centres[p]);
                _max = Vector3.Max(_max, centres[p]);
            }

            _min -= Vector3.one * radius;
            _max += Vector3.one * radius;
        }

        internal float Volume => 4f / 3f * Mathf.PI * _radius * _radius * _radius;

        /// <summary>Fills (probe, length inside) for each sphere the stretch passes, at most the buffers' length; returns how many.</summary>
        internal int Pass(Vector3 from, Vector3 to, Span<int> probes, Span<float> lengths)
        {
            int count = 0;
            Vector3 d = to - from;
            float length = d.magnitude;
            if (length < 1e-5f) return 0;
            Vector3 dir = d / length;
            if (!Clip(from, dir, length, out float enter, out float leave)) return 0;
            float span = leave - enter;
            int steps = Mathf.Min(10000, Mathf.CeilToInt(span / (_cell * 0.5f)) + 1);
            for (int s = 0; s <= steps && count < probes.Length; s++)
            {
                if (!_cells.TryGetValue(CellOf(from + dir * (enter + span * s / steps)), out List<int> inCell)) continue;
                foreach (int p in inCell)
                {
                    float chord = probes.Slice(0, count).IndexOf(p) >= 0 ? 0f : Chord(from, dir, length, _centres[p]);
                    if (chord <= 0f || count >= probes.Length) continue;
                    probes[count] = p;
                    lengths[count++] = chord;
                }
            }

            return count;
        }

        /// <summary>The part of a stretch inside the box round all spheres, as distances along it; false if it misses the box.</summary>
        private bool Clip(Vector3 from, Vector3 dir, float length, out float enter, out float leave)
        {
            enter = 0f;
            leave = length;
            for (int axis = 0; axis < 3; axis++)
            {
                if (Mathf.Abs(dir[axis]) < 1e-6f)
                {
                    if (from[axis] < _min[axis] || from[axis] > _max[axis]) return false;
                    continue;
                }

                float a = (_min[axis] - from[axis]) / dir[axis], b = (_max[axis] - from[axis]) / dir[axis];
                enter = Mathf.Max(enter, Mathf.Min(a, b));
                leave = Mathf.Min(leave, Mathf.Max(a, b));
            }

            return enter <= leave;
        }

        private float Chord(Vector3 from, Vector3 dir, float length, Vector3 centre)
        {
            Vector3 m = from - centre;
            float b = Vector3.Dot(m, dir), c = m.sqrMagnitude - _radius * _radius;
            float disc = b * b - c;
            if (disc <= 0f) return 0f;
            float root = Mathf.Sqrt(disc);
            float enter = Mathf.Max(0f, -b - root), leave = Mathf.Min(length, -b + root);
            return Mathf.Max(0f, leave - enter);
        }

        private Vector3Int CellOf(Vector3 p) => Vector3Int.FloorToInt(p / _cell);

        private void File(int p)
        {
            Vector3Int min = CellOf(_centres[p] - Vector3.one * _radius), max = CellOf(_centres[p] + Vector3.one * _radius);
            for (int x = min.x; x <= max.x; x++)
            for (int y = min.y; y <= max.y; y++)
            for (int z = min.z; z <= max.z; z++)
            {
                var key = new Vector3Int(x, y, z);
                if (!_cells.TryGetValue(key, out List<int> list)) _cells[key] = list = new List<int>(2);
                list.Add(p);
            }
        }
    }
}
