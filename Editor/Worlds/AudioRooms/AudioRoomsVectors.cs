using N = System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Unity and System.Numerics vectors both ways (the room core works in System.Numerics), and box sums.</summary>
    internal static class AudioRoomsVectors
    {
        internal static UnityEngine.Vector3 ToUnity(this N.Vector3 v) => new UnityEngine.Vector3(v.X, v.Y, v.Z);

        internal static N.Vector3 ToNumerics(this UnityEngine.Vector3 v) => new N.Vector3(v.x, v.y, v.z);

        /// <summary>How far a ray from <paramref name="p"/> (inside the box) runs before it leaves the box.</summary>
        internal static float BoxExit(UnityEngine.Vector3 min, UnityEngine.Vector3 max, UnityEngine.Vector3 p, UnityEngine.Vector3 dir)
        {
            float exit = float.MaxValue;
            for (int axis = 0; axis < 3; axis++)
            {
                if (System.Math.Abs(dir[axis]) < 1e-6f) continue;
                float face = dir[axis] > 0f ? max[axis] : min[axis];
                exit = System.Math.Min(exit, (face - p[axis]) / dir[axis]);
            }

            return System.Math.Max(0f, exit);
        }
    }
}
