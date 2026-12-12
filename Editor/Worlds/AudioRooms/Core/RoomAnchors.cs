using System;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Deterministic farthest-point sampling of probes.</summary>
    internal static class RoomAnchors
    {
        internal static int[] Choose(Vector3[] probes, int count)
        {
            count = Math.Max(0, Math.Min(count, probes.Length));
            var chosen = new int[count];
            if (count == 0) return chosen;
            var nearest = new float[probes.Length];
            var centroid = Vector3.Zero;
            foreach (var p in probes) centroid += p / probes.Length;
            for (int i = 0; i < nearest.Length; i++) nearest[i] = Vector3.DistanceSquared(probes[i], centroid);
            int next = Farthest(nearest);
            for (int i = 0; i < nearest.Length; i++) nearest[i] = float.PositiveInfinity;
            for (int k = 0; k < count; k++)
            {
                chosen[k] = next;
                var at = probes[next];
                for (int i = 0; i < nearest.Length; i++) nearest[i] = Math.Min(nearest[i], Vector3.DistanceSquared(probes[i], at));
                next = Farthest(nearest);
            }
            return chosen;
        }

        static int Farthest(float[] distance)
        {
            int best = 0;
            for (int i = 1; i < distance.Length; i++)
                if (distance[i] > distance[best]) best = i;
            return best;
        }
    }
}
