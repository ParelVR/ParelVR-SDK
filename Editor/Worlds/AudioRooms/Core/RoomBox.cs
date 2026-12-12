using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Axis-aligned box in world space.</summary>
    public struct RoomBox
    {
        public Vector3 Min, Max;

        public RoomBox(Vector3 min, Vector3 max)
        {
            Min = min;
            Max = max;
        }

        /// <summary>True when the point lies inside the box or on its surface.</summary>
        public bool Contains(Vector3 p) =>
            p.X >= Min.X && p.X <= Max.X && p.Y >= Min.Y && p.Y <= Max.Y && p.Z >= Min.Z && p.Z <= Max.Z;

        /// <summary>True when the two boxes share some volume.</summary>
        public bool Overlaps(Vector3 min, Vector3 max) =>
            min.X < Max.X && max.X > Min.X && min.Y < Max.Y && max.Y > Min.Y && min.Z < Max.Z && max.Z > Min.Z;
    }

    /// <summary>Author-placed Room box: every probe inside it belongs to one zone.</summary>
    public struct ForcedRoom
    {
        public RoomBox Box;
        public bool Outdoors;
    }
}
