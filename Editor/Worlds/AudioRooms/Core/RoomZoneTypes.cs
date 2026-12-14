using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>One zone: its kept free space (m3), bounds, volume-weighted centre and flags; Open when under open sky.</summary>
    public struct RoomZone
    {
        public float Volume;
        public Vector3 Min, Max, Centre;
        public bool Forced, ForcedOutdoors, TouchesBounds, Open;
    }

    /// <summary>One connected piece of open interface between zones A and B, as a rectangle; Normal points from A to B.</summary>
    public struct RoomOpening
    {
        public int A, B;
        public Vector3 Centre, Normal, Right, Up;
        public float Area, HalfWidth, HalfHeight;

        /// <summary>
        /// Its size however it bends: the length of the vector of its face areas summed along each axis without sign.
        /// The true area for a flat opening at any slant (its stair-stepped faces add up per axis to the area times each
        /// normal component), and more than Area when it wraps round a corner or a void.
        /// </summary>
        public float Interface;
    }

    /// <summary>All solid interface between zones A and B (A &lt; B): area and area-weighted centre.</summary>
    public struct RoomWall
    {
        public int A, B;
        public Vector3 Centre;
        public float Area;
    }
}
