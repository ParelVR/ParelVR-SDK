using System.Collections.Generic;
using ParelVR.WorldSDK;
using UnityEngine;
using N = System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    internal enum FloorKind : byte
    {
        Other,
        Floor,
        Playable
    }

    /// <summary>
    /// Every surface met going down a grid of vertical lines over the world, top to bottom per line, and what each is: a
    /// floor a player fits on, a playable floor (one a player can get to, or one in the open), or anything else.
    /// </summary>
    internal sealed class AudioRoomsFloors
    {
        private const float Spread = 0.5f, Level = 0.3f, OpenTop = 4f, CoveredTop = 20f, Rim = 1f;

        internal readonly ParelAudioRoomsSettings.Players Players;
        internal readonly float X0, Z0, Cell;
        internal readonly int Nx, Nz;
        internal readonly int[] Start, Column;
        internal readonly float[] Y, Up;
        internal readonly FloorKind[] Kind;
        private readonly float[] _ground;

        internal AudioRoomsFloors(float x0, float z0, float cell, int nx, int nz, int[] start, float[] y, float[] up, ParelAudioRoomsSettings.Players players)
        {
            (X0, Z0, Cell, Nx, Nz, Start, Y, Up, Players) = (x0, z0, cell, nx, nz, start, y, up, players);
            Kind = new FloorKind[y.Length];
            Column = new int[y.Length];
            for (int c = 0; c < nx * nz; c++)
                for (int s = start[c]; s < start[c + 1]; s++) Column[s] = c;
            _ground = LowestGround();
        }

        internal int Count => Y.Length;

        internal Vector3 Point(int s) => new Vector3(X0 + Column[s] % Nx * Cell, Y[s], Z0 + Column[s] / Nx * Cell);

        /// <summary>Free height over a surface up to the next surface above it on its line.</summary>
        internal float Gap(int s) => s == Start[Column[s]] ? float.PositiveInfinity : Y[s - 1] - Y[s];

        internal int ColumnAt(float x, float z)
        {
            int ix = Mathf.RoundToInt((x - X0) / Cell), iz = Mathf.RoundToInt((z - Z0) / Cell);
            return ix < 0 || iz < 0 || ix >= Nx || iz >= Nz ? -1 : iz * Nx + ix;
        }

        /// <summary>The first surface on a line at or below a height, -1 if none.</summary>
        internal int AtOrBelow(int c, float y)
        {
            for (int s = Start[c]; s < Start[c + 1]; s++)
                if (Y[s] <= y) return s;
            return -1;
        }

        /// <summary>
        /// Whether a box lies under the ground of every line through it (of the lines either side, along an axis the box
        /// is too small to hold one): the lowest surface facing up, of any kind, so the air under a table or in a shut room
        /// stays, while the ground's inside and the void under a floating floor go. A line with no surface facing up, as
        /// beside a floor's edge, rules it out, and so does a lower line beside a small box on a slope.
        /// </summary>
        internal bool UnderGround(N.Vector3 min, N.Vector3 max)
        {
            int x0 = Mathf.CeilToInt((min.X - X0) / Cell), x1 = Mathf.FloorToInt((max.X - X0) / Cell);
            int z0 = Mathf.CeilToInt((min.Z - Z0) / Cell), z1 = Mathf.FloorToInt((max.Z - Z0) / Cell);
            if (x0 > x1) (x0, x1) = (x1, x0);
            if (z0 > z1) (z0, z1) = (z1, z0);
            if (x0 < 0 || z0 < 0 || x1 >= Nx || z1 >= Nz) return false;
            for (int iz = z0; iz <= z1; iz++)
                for (int ix = x0; ix <= x1; ix++)
                    if (!(_ground[iz * Nx + ix] >= max.Y)) return false;
            return true;
        }

        /// <summary>Per line, the height of its lowest surface facing up; NaN for none.</summary>
        private float[] LowestGround()
        {
            var ground = new float[Nx * Nz];
            for (int c = 0; c < ground.Length; c++)
            {
                ground[c] = float.NaN;
                for (int s = Start[c]; s < Start[c + 1]; s++)
                    if (Up[s] > 0f) ground[c] = Y[s];
            }

            return ground;
        }

        /// <summary>The lines next to a line, sharing a side.</summary>
        internal IEnumerable<int> Beside(int c)
        {
            int ix = c % Nx, iz = c / Nx;
            if (ix > 0) yield return c - 1;
            if (ix < Nx - 1) yield return c + 1;
            if (iz > 0) yield return c - Nx;
            if (iz < Nz - 1) yield return c + Nx;
        }

        /// <summary>
        /// Per point: is the first surface below it within the listening height, and is there a playable floor at that level within Spread
        /// of it? Floors stop short of walls by a body's width, so the walls' feet count too.
        /// </summary>
        internal bool[] Listener(N.Vector3[] points)
        {
            var result = new bool[points.Length];
            int reach = Mathf.CeilToInt(Spread / Cell);
            System.Threading.Tasks.Parallel.For(0, points.Length, k =>
            {
                N.Vector3 p = points[k];
                int c = ColumnAt(p.X, p.Z);
                int s = c < 0 ? -1 : AtOrBelow(c, p.Y - 1e-4f);
                result[k] = s >= 0 && p.Y - Y[s] <= Players.listeningHeight && PlayableNear(c, Y[s], reach);
            });
            return result;
        }

        private bool PlayableNear(int c, float level, int reach)
        {
            int cx = c % Nx, cz = c / Nx;
            for (int iz = Mathf.Max(0, cz - reach); iz <= Mathf.Min(Nz - 1, cz + reach); iz++)
                for (int ix = Mathf.Max(0, cx - reach); ix <= Mathf.Min(Nx - 1, cx + reach); ix++)
                {
                    int other = iz * Nx + ix;
                    for (int s = Start[other]; s < Start[other + 1]; s++)
                        if (Kind[s] == FloorKind.Playable && Mathf.Abs(Y[s] - level) <= Level) return true;
                }

            return false;
        }

        /// <summary>Chest height over every playable floor: where the kept air grows from.</summary>
        internal List<N.Vector3> Seeds()
        {
            var seeds = new List<N.Vector3>();
            for (int s = 0; s < Count; s++)
                if (Kind[s] == FloorKind.Playable) seeds.Add((Point(s) + Vector3.up * Players.chestHeight).ToNumerics());
            return seeds;
        }

        /// <summary>
        /// The box round all playable floors and the air over them: up to the ceiling (at most CoveredTop) where there is
        /// one, OpenTop where there is none; false when no floor is playable.
        /// </summary>
        internal bool PlayableBounds(out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            for (int s = 0; s < Count; s++)
            {
                if (Kind[s] != FloorKind.Playable) continue;
                Vector3 p = Point(s);
                float gap = Gap(s);
                float top = p.y + (float.IsPositiveInfinity(gap) ? OpenTop : Mathf.Min(gap, CoveredTop) + Rim * 0.5f);
                var b = new Bounds();
                b.SetMinMax(new Vector3(p.x - Rim, p.y - Rim, p.z - Rim), new Vector3(p.x + Rim, top, p.z + Rim));
                if (any) bounds.Encapsulate(b);
                else bounds = b;
                any = true;
            }

            return any;
        }
    }
}
