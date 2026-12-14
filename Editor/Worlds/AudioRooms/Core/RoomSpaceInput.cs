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

        /// <summary>Points over playable floors, at head height: the kept air grows from them.</summary>
        public List<Vector3> Seeds = new List<Vector3>();

        /// <summary>Per point: can a listener's head be there, just above a playable floor? Probes go only there and in Room boxes.</summary>
        public Func<Vector3[], bool[]> Listener;

        /// <summary>
        /// Kept air never reaches past this box: a leaf is in it when it overlaps it. Open air far from the ground is made
        /// of large leaves, so a centre test would cut it into pieces with no air between them.
        /// </summary>
        public RoomBox? Area;

        /// <summary>
        /// Per box (min, max): is it under the ground everywhere? Such air is never kept: the void below a floating floor
        /// would otherwise join the rooms above through the air round its edge. Null keeps everything.
        /// </summary>
        public Func<Vector3, Vector3, bool> UnderGround;

        /// <summary>Room boxes: all their air is kept and holds probes, playable floor or not.</summary>
        public List<RoomBox> Rooms = new List<RoomBox>();

        public float ProbeSpacing = 1f;
        public int LeafBudget = 24_000_000;

        /// <summary>Kept air grows through every place a box this wide fits (see <see cref="RoomKeptAir"/>).</summary>
        public float PlayerWidth = 0.5f;

        /// <summary>Air within this distance of where the box fits is kept too.</summary>
        public float AirToWalls = 0.4f;
    }
}
