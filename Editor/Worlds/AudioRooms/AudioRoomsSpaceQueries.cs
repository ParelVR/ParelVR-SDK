using System;
using Unity.Collections;
using UnityEngine;
using N = System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>The room core's questions about the geometry, answered in batches by parallel physics jobs.</summary>
    internal sealed class AudioRoomsSpaceQueries
    {
        private const int Chunk = 65536;
        private const float Near = 0.0005f;
        private const float FloorReach = 3f;
        private static readonly Vector3[] Axes = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        private const int Down = 3;
        private const int SkyRays = 96;

        private readonly AudioRoomsGeometry _g;

        internal AudioRoomsSpaceQueries(AudioRoomsGeometry g) => _g = g;

        /// <summary>Does any wall or ground touch each box?</summary>
        internal bool[] Overlaps(RoomBox[] boxes) => Touch(boxes, AudioRoomsGeometry.Query);

        /// <summary>Does anything but wide flat ground touch each box?</summary>
        internal bool[] NeedsDetail(RoomBox[] boxes) => Touch(boxes, AudioRoomsGeometry.DetailQuery);

        /// <summary>Is each box wholly inside one convex collider (all eight corners in the same one)?</summary>
        internal bool[] Contained(RoomBox[] boxes)
        {
            var result = new bool[boxes.Length];
            for (int start = 0; start < boxes.Length; start += Chunk / 8)
            {
                int n = Math.Min(Chunk / 8, boxes.Length - start);
                using var commands = new NativeArray<OverlapSphereCommand>(n * 8, Allocator.TempJob);
                using var hits = new NativeArray<ColliderHit>(n * 8, Allocator.TempJob);
                Corners(commands, boxes, start);
                OverlapSphereCommand.ScheduleBatch(commands, hits, 256, 1).Complete();
                for (int i = 0; i < n; i++) result[start + i] = SameConvex(hits, i * 8);
            }

            return result;
        }

        private void Corners(NativeArray<OverlapSphereCommand> commands, RoomBox[] boxes, int start)
        {
            for (int i = 0; i < commands.Length; i++)
                commands[i] = new OverlapSphereCommand(_g.Physics, Corner(boxes[start + i / 8], i % 8), Near, AudioRoomsGeometry.Query);
        }

        private bool SameConvex(NativeArray<ColliderHit> hits, int first)
        {
            AudioRoomsColliderId id = AudioRoomsColliderId.Of(hits[first]);
            if (id.IsNone || !_g.IsConvex(id)) return false;
            for (int c = 1; c < 8; c++)
                if (AudioRoomsColliderId.Of(hits[first + c]) != id) return false;
            return true;
        }

        private static Vector3 Corner(RoomBox b, int c) =>
            new Vector3((c & 1) != 0 ? b.Max.X : b.Min.X, (c & 2) != 0 ? b.Max.Y : b.Min.Y, (c & 4) != 0 ? b.Max.Z : b.Min.Z);

        private bool[] Touch(RoomBox[] boxes, QueryParameters query)
        {
            var result = new bool[boxes.Length];
            for (int start = 0; start < boxes.Length; start += Chunk)
            {
                int n = Math.Min(Chunk, boxes.Length - start);
                using var commands = new NativeArray<OverlapBoxCommand>(n, Allocator.TempJob);
                using var hits = new NativeArray<ColliderHit>(n, Allocator.TempJob);
                Boxes(commands, boxes, start, query);
                OverlapBoxCommand.ScheduleBatch(commands, hits, 256, 1).Complete();
                for (int i = 0; i < n; i++) result[start + i] = !AudioRoomsColliderId.Of(hits[i]).IsNone;
            }

            return result;
        }

        private void Boxes(NativeArray<OverlapBoxCommand> commands, RoomBox[] boxes, int start, QueryParameters query)
        {
            for (int i = 0; i < commands.Length; i++)
            {
                RoomBox b = boxes[start + i];
                Vector3 half = (b.Max - b.Min).ToUnity() * 0.5f + Vector3.one * Near;
                commands[i] = new OverlapBoxCommand(_g.Physics, ((b.Min + b.Max) * 0.5f).ToUnity(), half, Quaternion.identity, query);
            }
        }

        /// <summary>
        /// Is each point shut inside a closed mesh: five of six rays, the one going down among them, meet the inside of
        /// its faces? A floor seen from above means a place to stand, so a shell with a floor inside still counts as air.
        /// </summary>
        internal bool[] Inside(N.Vector3[] points)
        {
            bool[] backs = Cast(points, Axes, 1000f, (hit, dir) => !AudioRoomsColliderId.Of(hit).IsNone && Vector3.Dot(hit.normal, dir) > 0f);
            var result = new bool[points.Length];
            for (int p = 0; p < points.Length; p++)
            {
                int count = 0;
                for (int a = 0; a < Axes.Length; a++)
                    if (backs[p * Axes.Length + a]) count++;
                result[p] = count >= 5 && backs[p * Axes.Length + Down];
            }

            return result;
        }

        /// <summary>Does each point see open sky in at least <paramref name="share"/> of all directions?</summary>
        internal bool[] OpenSky(N.Vector3[] points, float share)
        {
            Vector3[] dirs = SpreadDirections(SkyRays);
            bool[] escaped = Cast(points, dirs, AudioRoomsTracer.MaxPath, (hit, dir) => AudioRoomsColliderId.Of(hit).IsNone);
            var open = new bool[points.Length];
            for (int p = 0; p < points.Length; p++)
            {
                int count = 0;
                for (int d = 0; d < dirs.Length; d++)
                    if (escaped[p * dirs.Length + d]) count++;
                open[p] = count >= share * dirs.Length;
            }

            return open;
        }

        private static Vector3[] SpreadDirections(int count)
        {
            var dirs = new Vector3[count];
            float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < count; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / count, r = Mathf.Sqrt(1f - y * y);
                dirs[i] = new Vector3(Mathf.Cos(golden * i) * r, y, Mathf.Sin(golden * i) * r);
            }

            return dirs;
        }

        /// <summary>Is there a floor (an upward face) within reach below each point?</summary>
        internal bool[] Walkable(N.Vector3[] points) =>
            Cast(points, new[] { Vector3.down }, FloorReach, (hit, dir) => !AudioRoomsColliderId.Of(hit).IsNone && hit.normal.y > 0.5f);

        private bool[] Cast(N.Vector3[] points, Vector3[] dirs, float reach, Func<RaycastHit, Vector3, bool> test)
        {
            int total = points.Length * dirs.Length;
            var result = new bool[total];
            for (int start = 0; start < total; start += Chunk)
            {
                int n = Math.Min(Chunk, total - start);
                using var commands = new NativeArray<RaycastCommand>(n, Allocator.TempJob);
                using var hits = new NativeArray<RaycastHit>(n, Allocator.TempJob);
                Rays(commands, points, dirs, start, reach);
                RaycastCommand.ScheduleBatch(commands, hits, 256, 1).Complete();
                for (int i = 0; i < n; i++) result[start + i] = test(hits[i], dirs[(start + i) % dirs.Length]);
            }

            return result;
        }

        private void Rays(NativeArray<RaycastCommand> commands, N.Vector3[] points, Vector3[] dirs, int start, float reach)
        {
            for (int i = 0; i < commands.Length; i++)
            {
                int k = start + i;
                commands[i] = new RaycastCommand(_g.Physics, points[k / dirs.Length].ToUnity(), dirs[k % dirs.Length], AudioRoomsGeometry.Query, reach);
            }
        }
    }
}
