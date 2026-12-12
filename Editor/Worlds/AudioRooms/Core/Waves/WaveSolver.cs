using System;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Runs on one wave grid: each run plays the pulse at one source cell and lets the receivers listen. Dispose stops its threads.</summary>
    internal sealed class WaveSolver : IDisposable
    {
        internal readonly WaveField Field;
        readonly float[] pulse;
        int source;

        internal WaveSolver(WaveGrid grid, float cutoffHz)
        {
            Field = new WaveField(grid);
            pulse = WaveSource.Pulse(cutoffHz, grid.TimeStep);
        }

        internal int PulseSteps => pulse.Length;

        public void Dispose() => Field.Dispose();

        internal void Run(WaveReceivers receivers, int sourceCell, Vector3 sourceAt, int steps)
        {
            Begin(sourceCell);
            receivers.Begin(sourceAt);
            for (int n = 0; n < steps; n++)
            {
                Advance(n);
                receivers.Record(Field.Pressure, n);
            }
            receivers.End();
        }

        internal void Begin(int sourceCell)
        {
            Field.Clear();
            source = sourceCell;
        }

        /// <summary>Time step n: the update, then the pulse sample added at the source (a soft source).</summary>
        internal void Advance(int n)
        {
            Field.Step();
            if (n < pulse.Length) Field.Add(source, pulse[n]);
        }
    }
}
