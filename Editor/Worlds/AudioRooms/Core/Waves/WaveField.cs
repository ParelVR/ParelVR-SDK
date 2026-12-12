using System;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Pressure on a wave grid at two time levels, advanced by the rectilinear leapfrog: the older level is overwritten
    /// with the next one in place, one run of z slabs per thread of a <see cref="WaveTeam"/>. A step allocates nothing.
    /// </summary>
    internal sealed class WaveField : IDisposable
    {
        /// <summary>Below this many cells per thread, keeping the threads in step costs more than they save.</summary>
        const int CellsPerThread = 16384;

        readonly WaveGrid grid;
        readonly WaveTeam team;
        float[] current, older;

        internal WaveField(WaveGrid grid)
        {
            this.grid = grid;
            current = new float[grid.Classes.OfCell.Length];
            older = new float[current.Length];
            team = new WaveTeam(TeamSize(grid.Box), UpdateSlabs);
        }

        internal float[] Pressure => current;

        internal void Clear()
        {
            Array.Clear(current, 0, current.Length);
            Array.Clear(older, 0, older.Length);
        }

        internal void Step()
        {
            team.Run();
            (current, older) = (older, current);
        }

        internal void Add(int cell, float value) => current[cell] += value;

        public void Dispose() => team.Dispose();

        /// <summary>
        /// The scheme's discrete energy: |p - p_old|^2 + lambda^2 * sum over air-air faces of (p_old difference)(p difference).
        /// Rigid walls keep it constant and absorbing ones lower it while no source plays.
        /// </summary>
        internal double Energy()
        {
            var classes = grid.Classes.OfCell;
            int[] forward = { 1, grid.Box.SizeX, grid.Box.SizeX * grid.Box.SizeY };
            double motion = 0, strain = 0;
            for (int i = 0; i < classes.Length; i++)
            {
                if (classes[i] == WaveClasses.Solid) continue;
                double change = current[i] - older[i];
                motion += change * change;
                foreach (int step in forward)
                    if (classes[i + step] != WaveClasses.Solid) strain += (older[i] - older[i + step]) * (double)(current[i] - current[i + step]);
            }
            return motion + WaveGrid.Courant * WaveGrid.Courant * strain;
        }

        /// <summary>At most half the logical cores (stencils gain little from a core's second thread), each with a share of z slabs.</summary>
        static int TeamSize(WaveBox box)
        {
            long wanted = Math.Min(box.Cells / CellsPerThread, Math.Min(box.CountZ, Environment.ProcessorCount / 2));
            return (int)Math.Max(1, wanted);
        }

        void UpdateSlabs(int piece)
        {
            var box = grid.Box;
            int from = 1 + box.CountZ * piece / team.Size, to = 1 + box.CountZ * (piece + 1) / team.Size;
            for (int z = from; z < to; z++)
                for (int y = 1; y <= box.CountY; y++)
                    UpdateRow(box.Index(1, y, z), box.CountX);
        }

        void UpdateRow(int start, int count)
        {
            float[] p = current, next = older;
            var classes = grid.Classes;
            ushort[] ofCell = classes.OfCell;
            float[] self = classes.Self, neighbour = classes.Neighbour, previous = classes.Previous;
            int strideY = grid.Box.SizeX, strideZ = strideY * grid.Box.SizeY;
            for (int i = start; i < start + count; i++)
            {
                int c = ofCell[i];
                if (c == WaveClasses.Solid) continue;
                float sum = p[i - 1] + p[i + 1] + p[i - strideY] + p[i + strideY] + p[i - strideZ] + p[i + strideZ];
                next[i] = self[c] * p[i] + neighbour[c] * sum + previous[c] * next[i];
            }
        }
    }
}
