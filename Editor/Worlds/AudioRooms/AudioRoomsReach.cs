using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Which floors are playable: those a player can walk, climb a step, jump up to or drop down to from a spawn point
    /// or portal, and every other stretch of floor that is not shut inside a mesh (most rays from over it meeting the
    /// back of faces), as players may get there in ways a walk cannot see. Nothing below the respawn height is playable.
    /// </summary>
    internal static class AudioRoomsReach
    {
        private const int JudgedPerStretch = 16;
        private const float StartReach = 1f;

        internal static void Mark(AudioRoomsFloors f, AudioRoomsSpaceQueries queries, List<Vector3> starts)
        {
            bool[] reached = Walk(f, starts);
            var stretches = new DisjointSets(f.Count);
            Join(f, reached, stretches);
            HashSet<int> shut = Shut(f, reached, stretches, queries);
            for (int s = 0; s < f.Count; s++)
            {
                if (f.Kind[s] != FloorKind.Floor || f.Y[s] < f.Players.lowestFloor) continue;
                if (reached[s] || !shut.Contains(stretches.Find(s))) f.Kind[s] = FloorKind.Playable;
            }
        }

        private static bool[] Walk(AudioRoomsFloors f, List<Vector3> starts)
        {
            var reached = new bool[f.Count];
            var queue = new Queue<int>();
            foreach (Vector3 p in starts)
            {
                int s = Nearest(f, p);
                if (s < 0 || reached[s]) continue;
                reached[s] = true;
                queue.Enqueue(s);
            }

            while (queue.Count > 0)
            {
                int s = queue.Dequeue();
                foreach (int c in f.Beside(f.Column[s]))
                {
                    int t = f.AtOrBelow(c, f.Y[s] + f.Players.jumpHeight);
                    if (t < 0 || f.Kind[t] == FloorKind.Other || reached[t]) continue;
                    reached[t] = true;
                    queue.Enqueue(t);
                }
            }

            return reached;
        }

        /// <summary>The floor nearest a point within StartReach, -1 if none.</summary>
        private static int Nearest(AudioRoomsFloors f, Vector3 p)
        {
            int best = -1;
            float bestDistance = float.PositiveInfinity;
            int reach = Mathf.CeilToInt(StartReach / f.Cell);
            for (int dz = -reach; dz <= reach; dz++)
                for (int dx = -reach; dx <= reach; dx++)
                {
                    int c = f.ColumnAt(p.x + dx * f.Cell, p.z + dz * f.Cell);
                    if (c < 0) continue;
                    for (int s = f.Start[c]; s < f.Start[c + 1]; s++)
                    {
                        float d = (f.Point(s) - p).magnitude;
                        if (f.Kind[s] == FloorKind.Floor && d <= StartReach && d < bestDistance) (best, bestDistance) = (s, d);
                    }
                }

            return best;
        }

        /// <summary>
        /// Joins floors no walk reached into stretches: floors on lines side by side within a jump of each other.
        /// </summary>
        private static void Join(AudioRoomsFloors f, bool[] reached, DisjointSets stretches)
        {
            for (int s = 0; s < f.Count; s++)
            {
                if (f.Kind[s] != FloorKind.Floor || reached[s]) continue;
                foreach (int c in f.Beside(f.Column[s]))
                    for (int t = f.Start[c]; t < f.Start[c + 1]; t++)
                        if (f.Kind[t] == FloorKind.Floor && !reached[t] && Mathf.Abs(f.Y[t] - f.Y[s]) <= f.Players.jumpHeight) stretches.Union(s, t);
            }
        }

        /// <summary>
        /// The stretches (by root) where most rays from head height over a sample of their floors meet the back of a face.
        /// </summary>
        private static HashSet<int> Shut(AudioRoomsFloors f, bool[] reached, DisjointSets stretches, AudioRoomsSpaceQueries queries)
        {
            var size = new Dictionary<int, int>();
            for (int s = 0; s < f.Count; s++)
                if (f.Kind[s] == FloorKind.Floor && !reached[s])
                {
                    int root = stretches.Find(s);
                    size[root] = size.TryGetValue(root, out int n) ? n + 1 : 1;
                }

            var seen = new Dictionary<int, int>();
            var points = new List<System.Numerics.Vector3>();
            var rootOf = new List<int>();
            for (int s = 0; s < f.Count; s++)
            {
                if (f.Kind[s] != FloorKind.Floor || reached[s]) continue;
                int root = stretches.Find(s);
                seen[root] = seen.TryGetValue(root, out int k) ? k + 1 : 1;
                if (k % Mathf.Max(1, size[root] / JudgedPerStretch) != 0 || k / Mathf.Max(1, size[root] / JudgedPerStretch) >= JudgedPerStretch) continue;
                points.Add((f.Point(s) + Vector3.up * f.Players.chestHeight).ToNumerics());
                rootOf.Add(root);
            }

            float[] backs = queries.BackShare(points.ToArray());
            var sum = new Dictionary<int, (float Share, int Count)>();
            for (int k = 0; k < backs.Length; k++)
            {
                sum.TryGetValue(rootOf[k], out var t);
                sum[rootOf[k]] = (t.Share + backs[k], t.Count + 1);
            }

            var shut = new HashSet<int>();
            foreach (var (root, t) in sum)
                if (t.Share / t.Count > f.Players.shutInside) shut.Add(root);
            return shut;
        }
    }
}
