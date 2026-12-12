using System;
using System.Collections.Generic;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Every probe in a wave grid, as a receiver in its probe's zone. Each run leaves out receivers within NearSource of the
    /// source (direct sound) unless that leaves their zone none. Over runs it keeps each zone's mean integral of p^2 and,
    /// for the grid's own zone, p^2 summed into 1 ms bins for the decay.
    /// </summary>
    internal sealed class WaveReceivers
    {
        internal const float NearSource = 2f;
        internal const double BinSeconds = 0.001;

        readonly int[] cells, zones;
        readonly Vector3[] places;
        readonly bool[] counted;
        readonly double[] energy, zoneSum, zoneTotal, bins;
        readonly int[] zoneCount, zoneRuns;
        readonly int ownZone;
        readonly double timeStep;

        WaveReceivers(List<(int Probe, int Cell)> found, RoomSpace space, RoomZoning zoning, WaveGrid grid, int ownZone, int steps)
        {
            cells = new int[found.Count];
            zones = new int[found.Count];
            places = new Vector3[found.Count];
            for (int r = 0; r < found.Count; r++)
            {
                cells[r] = found[r].Cell;
                zones[r] = zoning.ZoneOfProbe[found[r].Probe];
                places[r] = space.Probes[found[r].Probe];
            }
            counted = new bool[found.Count];
            energy = new double[found.Count];
            zoneSum = new double[zoning.ZoneCount];
            zoneTotal = new double[zoning.ZoneCount];
            zoneCount = new int[zoning.ZoneCount];
            zoneRuns = new int[zoning.ZoneCount];
            this.ownZone = ownZone;
            timeStep = grid.TimeStep;
            bins = new double[(int)(steps * timeStep / BinSeconds) + 1];
        }

        internal static WaveReceivers Find(RoomSpace space, RoomZoning zoning, WaveGrid grid, int zone, int steps)
        {
            var found = new List<(int Probe, int Cell)>();
            for (int p = 0; p < space.Probes.Length; p++)
            {
                int cell = grid.AirCellNear(space.Probes[p]);
                if (cell >= 0) found.Add((p, cell));
            }
            return new WaveReceivers(found, space, zoning, grid, zone, steps);
        }

        internal void Begin(Vector3 source)
        {
            Array.Clear(energy, 0, energy.Length);
            Array.Clear(zoneCount, 0, zoneCount.Length);
            for (int r = 0; r < counted.Length; r++)
            {
                counted[r] = Vector3.DistanceSquared(places[r], source) >= NearSource * NearSource;
                if (counted[r]) zoneCount[zones[r]]++;
            }
            for (int r = 0; r < counted.Length; r++)
                if (zoneCount[zones[r]] == 0) counted[r] = true;
        }

        internal void Record(float[] pressure, int step)
        {
            int bin = Math.Min((int)(step * timeStep / BinSeconds), bins.Length - 1);
            for (int r = 0; r < cells.Length; r++)
            {
                if (!counted[r]) continue;
                double square = pressure[cells[r]] * (double)pressure[cells[r]];
                energy[r] += square;
                if (zones[r] == ownZone) bins[bin] += square;
            }
        }

        internal void End()
        {
            Array.Clear(zoneSum, 0, zoneSum.Length);
            Array.Clear(zoneCount, 0, zoneCount.Length);
            for (int r = 0; r < cells.Length; r++)
            {
                if (!counted[r]) continue;
                zoneSum[zones[r]] += energy[r] * timeStep;
                zoneCount[zones[r]]++;
            }
            for (int z = 0; z < zoneSum.Length; z++)
            {
                if (zoneCount[z] == 0) continue;
                zoneTotal[z] += zoneSum[z] / zoneCount[z];
                zoneRuns[z]++;
            }
        }

        internal float[] EnergyByZone()
        {
            var result = new float[zoneTotal.Length];
            for (int z = 0; z < result.Length; z++) result[z] = zoneRuns[z] > 0 ? (float)(zoneTotal[z] / zoneRuns[z]) : float.NaN;
            return result;
        }

        internal float Decay() => WaveDecay.T60(bins, BinSeconds);
    }
}
