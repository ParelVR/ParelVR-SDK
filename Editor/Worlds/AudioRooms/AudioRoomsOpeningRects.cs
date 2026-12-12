using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>The found openings as rectangles, filed by zone, for rays to pass through.</summary>
    internal sealed class AudioRoomsOpeningRects
    {
        private struct Gap
        {
            public int index;
            public Vector3 centre, normal, right, up;
            public float halfWidth, halfHeight, area;
            public int a, b;
        }

        private readonly List<Gap>[] _byZone;

        internal AudioRoomsOpeningRects(RoomZoning zoning)
        {
            _byZone = new List<Gap>[zoning.ZoneCount];
            for (int z = 0; z < _byZone.Length; z++) _byZone[z] = new List<Gap>();
            for (int i = 0; i < zoning.Openings.Length; i++)
            {
                var o = zoning.Openings[i];
                var r = new Gap
                {
                    index = i, centre = o.Centre.ToUnity(), normal = o.Normal.ToUnity(), right = o.Right.ToUnity(), up = o.Up.ToUnity(),
                    halfWidth = o.HalfWidth, halfHeight = o.HalfHeight, area = o.Area, a = o.A, b = o.B
                };
                _byZone[o.A].Add(r);
                _byZone[o.B].Add(r);
            }
        }

        /// <summary>The first opening of <paramref name="zone"/> the stretch passes through within <paramref name="length"/> (-1 for none), and how far along.</summary>
        internal int FirstCrossed(int zone, Vector3 from, Vector3 dir, float length, out float at)
        {
            at = length;
            int first = -1;
            foreach (Gap r in _byZone[zone])
            {
                float across = Vector3.Dot(dir, r.normal);
                if (Mathf.Abs(across) < 1e-6f) continue;
                float t = Vector3.Dot(r.centre - from, r.normal) / across;
                if (t <= 0f || t >= at) continue;
                Vector3 offset = from + dir * t - r.centre;
                if (Mathf.Abs(Vector3.Dot(offset, r.right)) > r.halfWidth || Mathf.Abs(Vector3.Dot(offset, r.up)) > r.halfHeight) continue;
                at = t;
                first = r.index;
            }

            return first;
        }

        /// <summary>The biggest opening between two zones; -1 if they have none.</summary>
        internal int Largest(int zone, int other)
        {
            int best = -1;
            float area = 0f;
            foreach (Gap r in _byZone[zone])
                if ((r.a == other || r.b == other) && r.area > area)
                {
                    area = r.area;
                    best = r.index;
                }

            return best;
        }
    }
}
