using System;
using System.Collections.Generic;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Area, geometry callbacks and settings for <see cref="RoomSpace.Build"/>. The root cube edge is MinLeaf * 2^Depth.</summary>
    public sealed class RoomSpaceInput
    {
        public Vector3 Origin;
        public float MinLeaf = 1f / 16f;
        public int Depth;

        /// <summary>Per box: does any counted geometry touch it (touching counts).</summary>
        public Func<RoomBox[], bool[]> Overlaps;

        /// <summary>Per box: is it wholly inside solid geometry, so it needs no finer detail. Optional; false may always be answered.</summary>
        public Func<RoomBox[], bool[]> Contained;

        /// <summary>
        /// Per box: does it touch geometry that needs detail finer than CoarseLeaf (walls, doorways; not wide flat ground).
        /// Optional; without it everything gets full detail.
        /// </summary>
        public Func<RoomBox[], bool[]> NeedsDetail;

        public float CoarseLeaf = 0.25f;

        /// <summary>Per point: is it inside a closed mesh.</summary>
        public Func<Vector3[], bool[]> Inside;

        /// <summary>Per point: is there a walkable floor below it.</summary>
        public Func<Vector3[], bool[]> Walkable;

        /// <summary>Optional: only air leaves touching this box are kept or joined, so air under the ground cannot reach the sky round the ground's edge.</summary>
        public RoomBox? Area;

        public List<Vector3> Seeds = new List<Vector3>();
        public float ProbeSpacing = 1f;
        public int LeafBudget = 24_000_000;
    }
}
