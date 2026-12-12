using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.WorldSDK
{
    /// <summary>
    /// Reads the packed zone tree: a cube split in eight again and again. Value v >= 0 is a leaf of zone v - 1 (0 = none);
    /// v &lt; 0 is split, its children at -v .. -v + 7, child x + 2y + 4z by upper half.
    /// </summary>
    internal static class ParelAudioRoomsLookup
    {
        internal struct Leaf
        {
            public Vector3 min;
            public float size;
            public int zone;
        }

        internal static int ZoneAt(int[] lookup, Vector3 origin, float size, Vector3 p) => ZoneAt(lookup, origin, size, p, out _);

        /// <summary>The zone at <paramref name="p"/>, and the edge of the leaf it is in.</summary>
        internal static int ZoneAt(int[] lookup, Vector3 origin, float size, Vector3 p, out float leafSize)
        {
            leafSize = size;
            if (lookup == null || lookup.Length == 0) return -1;
            Vector3 local = p - origin;
            if (local.x < 0f || local.y < 0f || local.z < 0f || local.x >= size || local.y >= size || local.z >= size) return -1;
            int node = 0;
            float half = size * 0.5f;
            Vector3 min = Vector3.zero;
            while (lookup[node] < 0)
            {
                node = -lookup[node] + Child(local, ref min, half);
                leafSize = half;
                half *= 0.5f;
            }

            return lookup[node] - 1;
        }

        private static int Child(Vector3 local, ref Vector3 min, float half)
        {
            int c = 0;
            if (local.x >= min.x + half) { c |= 1; min.x += half; }
            if (local.y >= min.y + half) { c |= 2; min.y += half; }
            if (local.z >= min.z + half) { c |= 4; min.z += half; }
            return c;
        }

        /// <summary>Every leaf of the tree, for drawing.</summary>
        internal static void Leaves(int[] lookup, Vector3 origin, float size, List<Leaf> into)
        {
            into.Clear();
            if (lookup == null || lookup.Length == 0) return;
            var stack = new Stack<(Vector3 min, float size, int node)>();
            stack.Push((origin, size, 0));
            while (stack.Count > 0)
            {
                (Vector3 min, float edge, int node) = stack.Pop();
                int v = lookup[node];
                if (v >= 0) into.Add(new Leaf { min = min, size = edge, zone = v - 1 });
                else PushChildren(stack, min, edge * 0.5f, -v);
            }
        }

        private static void PushChildren(Stack<(Vector3, float, int)> stack, Vector3 min, float half, int first)
        {
            for (int c = 0; c < 8; c++)
                stack.Push((min + new Vector3((c & 1) != 0 ? half : 0f, (c & 2) != 0 ? half : 0f, (c & 4) != 0 ? half : 0f), half, first + c));
        }
    }
}
