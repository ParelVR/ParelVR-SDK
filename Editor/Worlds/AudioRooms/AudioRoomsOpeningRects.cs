using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>The found openings as rectangles, filed by zone, to tell which one a flight left by.</summary>
    internal sealed class AudioRoomsOpeningRects
    {
        private struct Gap
        {
            public int index, other;
            public Vector3 centre, normal, right, up;
            public float halfWidth, halfHeight;
        }

        private readonly List<Gap>[] _byZone;
        private readonly Gap[] _all;

        internal AudioRoomsOpeningRects(RoomZoning zoning)
        {
            _byZone = new List<Gap>[zoning.ZoneCount];
            _all = new Gap[zoning.Openings.Length];
            for (int z = 0; z < _byZone.Length; z++) _byZone[z] = new List<Gap>();
            for (int i = 0; i < zoning.Openings.Length; i++)
            {
                var o = zoning.Openings[i];
                var gap = new Gap { index = i, centre = o.Centre.ToUnity(), normal = o.Normal.ToUnity(), right = o.Right.ToUnity(), up = o.Up.ToUnity(), halfWidth = o.HalfWidth, halfHeight = o.HalfHeight };
                _all[i] = gap;
                gap.other = o.B;
                _byZone[o.A].Add(gap);
                gap.other = o.A;
                _byZone[o.B].Add(gap);
            }
        }

        /// <summary>Does a flight of the given length pass through the opening's rectangle?</summary>
        internal bool Passes(int opening, Vector3 from, Vector3 dir, float length)
        {
            Gap g = _all[opening];
            float across = Vector3.Dot(dir, g.normal);
            if (Mathf.Abs(across) < 1e-6f) return false;
            float t = Vector3.Dot(g.centre - from, g.normal) / across;
            if (t < 0f || t > length) return false;
            Vector3 offset = from + dir * t - g.centre;
            return Mathf.Abs(Vector3.Dot(offset, g.right)) <= g.halfWidth && Mathf.Abs(Vector3.Dot(offset, g.up)) <= g.halfHeight;
        }

        /// <summary>
        /// The opening between two zones nearest to where a flight passed from one to the other; -1 if they have none.
        /// </summary>
        internal int Nearest(int zone, int other, Vector3 at)
        {
            int best = -1;
            float nearest = float.MaxValue;
            foreach (Gap g in _byZone[zone])
            {
                if (g.other != other) continue;
                Vector3 offset = at - g.centre;
                float across = Vector3.Dot(offset, g.right), along = Vector3.Dot(offset, g.up);
                Vector3 inRect = g.centre + g.right * Mathf.Clamp(across, -g.halfWidth, g.halfWidth) + g.up * Mathf.Clamp(along, -g.halfHeight, g.halfHeight);
                float distance = (at - inRect).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                best = g.index;
            }

            return best;
        }
    }
}
