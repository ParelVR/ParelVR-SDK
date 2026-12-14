using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Follows a flight leaf by leaf through the bake's air to find where it leaves its zone. Solid leaves say nothing
    /// (a flight passes them only through gaps finer than the leaves), air that was not kept counts as away from every
    /// zone.
    /// </summary>
    internal sealed class AudioRoomsZoneWalk
    {
        internal const int Away = -1;
        private const float Nudge = 1e-4f;

        private readonly RoomTree _tree;
        private readonly bool[] _kept;
        private readonly int[] _zoneOfLeaf;
        private readonly float _back;

        internal AudioRoomsZoneWalk(RoomSpace space, int[] zoneOfLeaf)
        {
            _tree = space.Tree;
            _kept = space.Kept;
            _zoneOfLeaf = zoneOfLeaf;
            _back = 0.5f * space.Tree.MinLeaf;
        }

        /// <summary>
        /// The zone of the last air the flight passes before it strikes at <paramref name="to"/>; the owner when only solid
        /// leaves lie between.
        /// </summary>
        internal int EndsIn(int owner, Vector3 to, Vector3 dir, float length)
        {
            Vector3 back = -dir;
            for (float t = Mathf.Min(_back, 0.5f * length); t < length;)
            {
                Vector3 p = to + back * t;
                int leaf = _tree.LeafAt(p.ToNumerics());
                if (leaf < 0) return Away;
                if (!_tree.Solid[leaf]) return ZoneOf(leaf);
                t += Exit(leaf, p, back);
            }

            return owner;
        }

        /// <summary>
        /// The first other zone (or <see cref="Away"/>) whose air the flight enters within <paramref name="length"/>, and
        /// how far along; the owner if it never leaves. Hidden: it got there through solid leaves, by a gap finer than they are.
        /// </summary>
        internal int Leaves(int owner, Vector3 from, Vector3 dir, float length, out float at, out bool hidden)
        {
            hidden = false;
            for (at = 0f; at < length;)
            {
                Vector3 p = from + dir * at;
                int leaf = _tree.LeafAt(p.ToNumerics());
                if (leaf < 0) return Away;
                bool solid = _tree.Solid[leaf];
                if (!solid && ZoneOf(leaf) != owner) return ZoneOf(leaf);
                hidden = solid;
                at += Exit(leaf, p, dir);
            }

            at = length;
            return owner;
        }

        private int ZoneOf(int leaf) => _kept[leaf] ? _zoneOfLeaf[leaf] : Away;

        private float Exit(int leaf, Vector3 p, Vector3 dir)
        {
            Vector3 min = _tree.Corner(leaf).ToUnity();
            return AudioRoomsVectors.BoxExit(min, min + Vector3.one * _tree.Edge(leaf), p, dir) + Nudge;
        }
    }
}
