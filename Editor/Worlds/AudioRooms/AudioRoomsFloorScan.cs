using System.Collections.Generic;
using Unity.Collections;
using ParelVR.WorldSDK;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Builds <see cref="AudioRoomsFloors"/>: rays straight down a grid of lines, each restarted just under what it met,
    /// then a test of each upward face for room to stand: nothing within Headroom over it on its line, and nothing in a
    /// body-wide box from step height to Headroom. Floors on either side of a wall are then more than a line apart, so a
    /// walk from line to line never passes through one.
    /// </summary>
    internal static class AudioRoomsFloorScan
    {
        private const float Spacing = 0.25f, MinBody = 0.2f, Lift = 0.005f;
        private const long MaxLines = 4_000_000;
        private const int MaxLayers = 64, Chunk = 65536;

        internal static AudioRoomsFloors Scan(AudioRoomsGeometry g, Bounds region, ParelAudioRoomsSettings.Players players)
        {
            float cell = Mathf.Max(Spacing, Mathf.Sqrt(region.size.x * region.size.z / MaxLines));
            int nx = Mathf.Max(1, Mathf.CeilToInt(region.size.x / cell)), nz = Mathf.Max(1, Mathf.CeilToInt(region.size.z / cell));
            float x0 = region.min.x + cell * 0.5f, z0 = region.min.z + cell * 0.5f;
            float bottom = Mathf.Max(region.min.y, players.lowestFloor) - 1f;
            var line = new List<int>();
            var height = new List<float>();
            var up = new List<float>();
            Cast(g, nx * nz, c => new Vector3(x0 + c % nx * cell, 0f, z0 + c / nx * cell), region.max.y + 1f, bottom, line, height, up);
            int[] start = Pack(nx * nz, line, out int[] order);
            var y = new float[order.Length];
            var upOf = new float[order.Length];
            for (int k = 0; k < order.Length; k++) (y[k], upOf[k]) = (height[order[k]], up[order[k]]);
            var floors = new AudioRoomsFloors(x0, z0, cell, nx, nz, start, y, upOf, players);
            MarkFloors(g, floors, Mathf.Max(MinBody, 0.55f * cell));
            return floors;
        }

        private static void Cast(AudioRoomsGeometry g, int lines, System.Func<int, Vector3> at, float top, float bottom, List<int> line, List<float> height, List<float> up)
        {
            var from = new float[lines];
            var active = new List<int>(lines);
            for (int c = 0; c < lines; c++)
            {
                from[c] = top;
                active.Add(c);
            }

            for (int layer = 0; layer < MaxLayers && active.Count > 0; layer++)
            {
                var next = new List<int>();
                for (int first = 0; first < active.Count; first += Chunk)
                {
                    int n = Mathf.Min(Chunk, active.Count - first);
                    using var commands = new NativeArray<RaycastCommand>(n, Allocator.TempJob);
                    using var hits = new NativeArray<RaycastHit>(n, Allocator.TempJob);
                    Aim(commands, g, active, first, at, from, bottom);
                    RaycastCommand.ScheduleBatch(commands, hits, 256, 1).Complete();
                    for (int k = 0; k < n; k++)
                    {
                        if (AudioRoomsColliderId.Of(hits[k]).IsNone) continue;
                        int c = active[first + k];
                        float y = hits[k].point.y;
                        line.Add(c);
                        height.Add(y);
                        up.Add(hits[k].normal.y);
                        from[c] = Mathf.Min(y, from[c]) - Lift;
                        if (from[c] > bottom) next.Add(c);
                    }
                }

                active = next;
            }
        }

        private static void Aim(NativeArray<RaycastCommand> commands, AudioRoomsGeometry g, List<int> active, int first, System.Func<int, Vector3> at, float[] from, float bottom)
        {
            for (int k = 0; k < commands.Length; k++)
            {
                int c = active[first + k];
                Vector3 p = at(c);
                commands[k] = new RaycastCommand(g.Physics, new Vector3(p.x, from[c], p.z), Vector3.down, AudioRoomsGeometry.Query, from[c] - bottom);
            }
        }

        /// <summary>Surface order grouped by line, top to bottom within a line (the order they were met); returns the line starts.</summary>
        private static int[] Pack(int lines, List<int> line, out int[] order)
        {
            var start = new int[lines + 1];
            foreach (int c in line) start[c + 1]++;
            for (int c = 0; c < lines; c++) start[c + 1] += start[c];
            var fill = (int[])start.Clone();
            order = new int[line.Count];
            for (int k = 0; k < line.Count; k++) order[fill[line[k]]++] = k;
            return start;
        }

        private static void MarkFloors(AudioRoomsGeometry g, AudioRoomsFloors f, float body)
        {
            ParelAudioRoomsSettings.Players p = f.Players;
            float minUp = Mathf.Cos(p.steepestSlope * Mathf.Deg2Rad), top = Mathf.Max(p.headroom, p.stepHeight + 0.05f);
            var candidates = new List<int>();
            for (int s = 0; s < f.Count; s++)
                if (f.Up[s] >= minUp && f.Gap(s) >= p.headroom) candidates.Add(s);
            var half = new Vector3(body, (top - p.stepHeight) * 0.5f, body);
            float lift = (top + p.stepHeight) * 0.5f;
            for (int first = 0; first < candidates.Count; first += Chunk)
            {
                int n = Mathf.Min(Chunk, candidates.Count - first);
                using var commands = new NativeArray<OverlapBoxCommand>(n, Allocator.TempJob);
                using var hits = new NativeArray<ColliderHit>(n, Allocator.TempJob);
                Boxes(commands, g, f, candidates, first, Vector3.up * lift, half);
                OverlapBoxCommand.ScheduleBatch(commands, hits, 256, 1).Complete();
                for (int k = 0; k < n; k++)
                    if (AudioRoomsColliderId.Of(hits[k]).IsNone) f.Kind[candidates[first + k]] = FloorKind.Floor;
            }
        }

        private static void Boxes(NativeArray<OverlapBoxCommand> commands, AudioRoomsGeometry g, AudioRoomsFloors f, List<int> candidates, int first, Vector3 lift, Vector3 half)
        {
            for (int k = 0; k < commands.Length; k++)
                commands[k] = new OverlapBoxCommand(g.Physics, f.Point(candidates[first + k]) + lift, half, Quaternion.identity, AudioRoomsGeometry.Query);
        }
    }
}
