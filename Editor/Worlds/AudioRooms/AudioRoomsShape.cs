using System.Collections.Generic;
using ParelVR.WorldSDK;
using UnityEngine;
using UnityEngine.Rendering;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// The real shape of the rooms for the debugger: one quad per face where a room meets another, coloured per room.
    /// Faces past the limit are left out (pick one room in the window to see it alone).
    /// </summary>
    internal static class AudioRoomsShape
    {
        internal const int MaxFaces = 400000;

        internal static Mesh Build(ParelAudioRoomsData data, int onlyZone, System.Func<int, Color> colourOf)
        {
            var mesh = new MeshParts();
            ParelAudioRoomsFaces.Each(data, onlyZone, MaxFaces, (centre, normal, size, zone) => mesh.Quad(centre, normal, size, colourOf(zone)));
            return mesh.Finish();
        }

        private sealed class MeshParts
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<Color32> _colours = new List<Color32>();
            private readonly List<int> _indices = new List<int>();

            internal void Quad(Vector3 centre, Vector3 normal, float size, Color colour)
            {
                ParelAudioRoomsFaces.Corners(centre, normal, size, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 d);
                int at = _vertices.Count;
                _vertices.Add(a);
                _vertices.Add(b);
                _vertices.Add(c);
                _vertices.Add(d);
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
