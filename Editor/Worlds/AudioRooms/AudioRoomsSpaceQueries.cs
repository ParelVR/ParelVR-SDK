using System;
using Unity.Collections;
using ParelVR.WorldSDK;
using UnityEngine;
using N = System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>The room core's questions about the geometry, answered in batches by parallel physics jobs.</summary>
    internal sealed class AudioRoomsSpaceQueries
    {
        private const int Chunk = 65536;
        private const float Near = 0.0005f;

        private readonly AudioRoomsGeometry _g;
        private readonly ParelAudioRoomsSettings _s;

        internal AudioRoomsSpaceQueries(AudioRoomsGeometry g, ParelAudioRoomsSettings settings) => (_g, _s) = (g, settings);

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
        /// Per point: does a ray straight down meet any surface within reach? Under ground there is none: a terrain has no
        /// underside.
        /// </summary>
        internal bool[] Grounded(N.Vector3[] points, float reach) =>
            Cast(points, new[] { Vector3.down }, reach, (hit, dir) => !AudioRoomsColliderId.Of(hit).IsNone);

        /// <summary>Per point: the share of rays in all directions whose first hit is the back of a face, as inside a closed mesh.</summary>
        internal float[] BackShare(N.Vector3[] points)
        {
            Vector3[] dirs = SpreadDirections(_s.players.shutRays);
            bool[] back = Cast(points, dirs, _s.rays.longestPath, (hit, dir) => !AudioRoomsColliderId.Of(hit).IsNone && Vector3.Dot(hit.normal, dir) > 0f);
            return Shares(back, points.Length, dirs.Length);
        }

        /// <summary>
        /// Per point: its sky view, the share of the sky it sees weighted by how high each part stands (cosine-weighted
        /// over the upper half); a ray sees sky when nothing stops it before the open edge.
        /// </summary>
        internal float[] SkyView(N.Vector3[] points)
        {
            Vector3[] dirs = UpperDirections(_s.covered.skyRays, 1f);
            bool[] escaped = Cast(points, dirs, _s.rays.longestPath, (hit, dir) => AudioRoomsColliderId.Of(hit).IsNone || !_g.Open.Contains(hit.point));
            return Shares(escaped, points.Length, dirs.Length);
        }

        /// <summary>
        /// Per point: of the rays within the roof cone round straight up that no wall stops, the share a roof stops (anything
        /// inside the open edge lying flatter than the roof slope); none when walls stop them all. A wall says nothing
        /// either way: air beside the wall of a hut is under its roof, and the tall walls of a street or a yard do not
        /// make it a room.
        /// </summary>
        internal float[] Overhead(N.Vector3[] points)
        {
            ParelAudioRoomsSettings.Covered c = _s.covered;
            Vector3[] dirs = UpperDirections(c.roofRays, Mathf.Sin(c.roofCone * Mathf.Deg2Rad));
            float flat = Mathf.Cos(c.roofSlope * Mathf.Deg2Rad);
            sbyte[] stop = Cast(points, dirs, _s.rays.longestPath, (hit, dir) => RoofOrWall(hit, flat));
            var share = new float[points.Length];
            for (int p = 0; p < points.Length; p++)
            {
                int roofs = 0, seen = 0;
                for (int d = p * dirs.Length; d < (p + 1) * dirs.Length; d++)
                {
                    if (stop[d] < 0) continue;
                    seen++;
                    roofs += stop[d];
                }

                share[p] = seen == 0 ? 0f : (float)roofs / seen;
            }

            return share;
        }

        /// <summary>1 for a roof, -1 for a wall, 0 for neither: no hit, or one outside the open edge.</summary>
        private sbyte RoofOrWall(RaycastHit hit, float flat)
        {
            if (AudioRoomsColliderId.Of(hit).IsNone || !_g.Open.Contains(hit.point)) return 0;
            return Mathf.Abs(hit.normal.y) >= flat ? (sbyte)1 : (sbyte)-1;
        }

        private static float[] Shares(bool[] flags, int points, int per)
        {
            var share = new float[points];
            for (int p = 0; p < points; p++)
            {
                int count = 0;
                for (int d = 0; d < per; d++)
                    if (flags[p * per + d]) count++;
                share[p] = (float)count / per;
            }

            return share;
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

        /// <summary>
        /// Directions round straight up, out to the given sine of their angle from it (1: the whole upper half), spread so
        /// each stands for an equal cosine-weighted share: a sunflower on the disc, lifted.
        /// </summary>
        private static Vector3[] UpperDirections(int count, float reach)
        {
            var dirs = new Vector3[count];
            float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < count; i++)
            {
                float r = reach * Mathf.Sqrt((i + 0.5f) / count);
                dirs[i] = new Vector3(Mathf.Cos(golden * i) * r, Mathf.Sqrt(1f - r * r), Mathf.Sin(golden * i) * r);
            }

            return dirs;
        }

        private T[] Cast<T>(N.Vector3[] points, Vector3[] dirs, float reach, Func<RaycastHit, Vector3, T> test)
        {
            int total = points.Length * dirs.Length;
            var result = new T[total];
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
