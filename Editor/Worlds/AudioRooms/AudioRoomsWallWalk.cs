using ParelVR.WorldSDK;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Goes straight through a wall from where a ray met it, in the room tree, to the air on the other side: which zone
    /// is there, and how much sound a wall of that build lets through (thicker and layered walls let less).
    /// </summary>
    internal sealed class AudioRoomsWallWalk
    {
        private readonly RoomSpace _space;
        private readonly int[] _zoneOfLeaf;
        private readonly float _nudge;
        private readonly ParelAudioRoomsSettings.Walls _walls;

        internal AudioRoomsWallWalk(RoomSpace space, int[] zoneOfLeaf, ParelAudioRoomsSettings.Walls walls)
        {
            _space = space;
            _zoneOfLeaf = zoneOfLeaf;
            _walls = walls;
            _nudge = space.Tree.MinLeaf * 0.01f;
        }

        /// <summary>The zone behind the surface at <paramref name="at"/> facing <paramref name="normal"/> (-1 for none) and the share of each band that gets there.</summary>
        internal int Through(Vector3 at, Vector3 normal, ParelAcoustic material, out float t0, out float t1, out float t2)
        {
            t0 = t1 = t2 = 0f;
            Vector3 dir = -normal, p = at + dir * _nudge;
            float walked = 0f, layer = 0f;
            int layers = 0;
            bool inSolid = false;
            float k0 = 1f, k1 = 1f, k2 = 1f;
            while (walked < _walls.wallReach)
            {
                int leaf = _space.Tree.LeafAt(p.ToNumerics());
                if (leaf < 0) return -1;
                bool solid = _space.Tree.Solid[leaf];
                if (!solid && _space.Kept[leaf])
                {
                    if (inSolid) Layer(material, layer, ref k0, ref k1, ref k2);
                    t0 = k0;
                    t1 = k1;
                    t2 = k2;
                    return _zoneOfLeaf[leaf];
                }

                if (solid != inSolid)
                {
                    if (inSolid) Layer(material, layer, ref k0, ref k1, ref k2);
                    else if (++layers > _walls.mostLayers) return -1;
                    layer = 0f;
                }

                float step = Exit(leaf, p, dir) + _nudge;
                if (solid) layer += step;
                inSolid = solid;
                p += dir * step;
                walked += step;
            }

            return -1;
        }

        private void Layer(ParelAcoustic m, float thickness, ref float k0, ref float k1, ref float k2)
        {
            float ratio = _walls.thinWall / Mathf.Max(thickness, 1e-3f);
            float thick = Mathf.Min(1f, ratio * ratio);
            k0 *= m.RoomTau(0) * thick;
            k1 *= m.RoomTau(1) * thick;
            k2 *= m.RoomTau(2) * thick;
        }

        private float Exit(int leaf, Vector3 p, Vector3 dir)
        {
            Vector3 c = _space.Tree.Centre(leaf).ToUnity(), half = Vector3.one * (_space.Tree.Edge(leaf) * 0.5f);
            return AudioRoomsVectors.BoxExit(c - half, c + half, p, dir);
        }
    }
}
