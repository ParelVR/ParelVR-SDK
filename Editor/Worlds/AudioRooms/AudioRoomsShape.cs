using System.Collections.Generic;
using ParelVR.WorldSDK;
using UnityEngine;
using UnityEngine.Rendering;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// The real shape of the rooms for the debugger: one quad for every face of the zone tree where a room meets
    /// another, coloured per room (the smaller leaf of the two draws it). Faces past the limit are left out (pick one
    /// room in the window to see it alone).
    /// </summary>
    internal static class AudioRoomsShape
    {
        internal const int MaxFaces = 400000;

        private static readonly Vector3[] Sides = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        internal static Mesh Build(ParelAudioRoomsData data, int onlyZone, System.Func<int, Color> colourOf)
        {
            var leaves = new List<ParelAudioRoomsLookup.Leaf>();
            ParelAudioRoomsLookup.Leaves(data.lookup, data.origin, data.rootSize, leaves);
            var mesh = new MeshParts();
            foreach (ParelAudioRoomsLookup.Leaf leaf in leaves)
            {
                if (leaf.zone < 0 || (onlyZone >= 0 && leaf.zone != onlyZone)) continue;
                if (mesh.Faces >= MaxFaces) break;
                AddFaces(data, leaf, colourOf(leaf.zone), mesh);
            }

            return mesh.Finish();
        }

        private static void AddFaces(ParelAudioRoomsData data, ParelAudioRoomsLookup.Leaf leaf, Color colour, MeshParts mesh)
        {
            Vector3 centre = leaf.min + Vector3.one * (leaf.size * 0.5f);
            foreach (Vector3 side in Sides)
            {
                Vector3 face = centre + side * (leaf.size * 0.5f);
                int other = ParelAudioRoomsLookup.ZoneAt(data.lookup, data.origin, data.rootSize, face + side * 1e-3f, out float otherSize);
                if (other >= 0 && other != leaf.zone && otherSize >= leaf.size) mesh.Quad(face, side, leaf.size, colour);
            }
        }

        private sealed class MeshParts
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<Color32> _colours = new List<Color32>();
            private readonly List<int> _indices = new List<int>();

            internal int Faces => _indices.Count / 6;

            internal void Quad(Vector3 centre, Vector3 normal, float size, Color colour)
            {
                Vector3 u = Vector3.Cross(normal, Mathf.Abs(normal.y) > 0.5f ? Vector3.right : Vector3.up) * (size * 0.5f);
                Vector3 v = Vector3.Cross(normal, u);
                int at = _vertices.Count;
                _vertices.Add(centre - u - v);
                _vertices.Add(centre + u - v);
                _vertices.Add(centre + u + v);
                _vertices.Add(centre - u + v);
                for (int i = 0; i < 4; i++) _colours.Add(colour);
                _indices.AddRange(new[] { at, at + 1, at + 2, at, at + 2, at + 3 });
            }

            internal Mesh Finish()
            {
                var mesh = new Mesh { indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
                mesh.SetVertices(_vertices);
                mesh.SetColors(_colours);
                mesh.SetTriangles(_indices, 0);
                return mesh;
            }
        }
    }
}
