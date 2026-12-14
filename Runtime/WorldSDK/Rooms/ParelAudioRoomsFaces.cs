using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.WorldSDK
{
    /// <summary>
    /// The real shape of the rooms, for debug views: each face of the zone tree where a room meets another (the
    /// smaller leaf of the two has it).
    /// </summary>
    public static class ParelAudioRoomsFaces
    {
        public delegate void Face(Vector3 centre, Vector3 normal, float size, int zone);

        private static readonly Vector3[] Sides = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        public static int Each(ParelAudioRoomsData data, int onlyZone, int most, Face face) =>
            Each(data, onlyZone, new Bounds(data.origin, Vector3.one * (data.rootSize * 4f)), most, face);

        /// <summary>The faces of <paramref name="onlyZone"/> (-1: every room) in leaves touching <paramref name="within"/>, <paramref name="most"/> at most. Returns how many.</summary>
        public static int Each(ParelAudioRoomsData data, int onlyZone, Bounds within, int most, Face face)
        {
            var leaves = new List<ParelAudioRoomsLookup.Leaf>();
            ParelAudioRoomsLookup.Leaves(data.lookup, data.origin, data.rootSize, leaves);
            int n = 0;
            foreach (ParelAudioRoomsLookup.Leaf leaf in leaves)
            {
                if (leaf.zone < 0 || (onlyZone >= 0 && leaf.zone != onlyZone)) continue;
                Vector3 centre = leaf.min + Vector3.one * (leaf.size * 0.5f);
                if (!within.Intersects(new Bounds(centre, Vector3.one * leaf.size))) continue;
                foreach (Vector3 side in Sides)
                {
                    Vector3 at = centre + side * (leaf.size * 0.5f);
                    int other = ParelAudioRoomsLookup.ZoneAt(data.lookup, data.origin, data.rootSize, at + side * 1e-3f, out float otherSize);
                    if (other < 0 || other == leaf.zone || otherSize < leaf.size) continue;
                    if (n >= most) return n;
                    face(at, side, leaf.size, leaf.zone);
                    n++;
                }
            }

            return n;
        }

        public static void Corners(Vector3 centre, Vector3 normal, float size, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 d)
        {
            Vector3 u = Vector3.Cross(normal, Mathf.Abs(normal.y) > 0.5f ? Vector3.right : Vector3.up) * (size * 0.5f);
            Vector3 v = Vector3.Cross(normal, u);
            a = centre - u - v;
            b = centre + u - v;
            c = centre + u + v;
            d = centre - u + v;
        }
    }
}
