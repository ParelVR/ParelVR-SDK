using System;
using System.Diagnostics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Optional low-band pass: per zone, an FDTD solve of the wave equation over the zone and its opening-linked zones
    /// measures the zone's low decay and how much energy reaches each zone.
    /// </summary>
    public static class WavePass
    {
        /// <summary>
        /// beta[z] is the wall admittance for zone z (normalized specific admittance, 0..1, see <see cref="WaveAbsorption"/>); duration[z] the seconds to run
        /// for z, capped by MaxDuration (a null array runs MaxDuration). skip may be null. Returns one result per zone: null
        /// for zones skipped, over the cell budget, or with no probe in air. progress gets (done, total) zones on this thread.
        /// </summary>
        public static WaveZoneResult[] Run(RoomSpace space, RoomZoning zoning, WaveSettings settings, bool[] skip, float[] beta, float[] duration, Action<int, int> progress)
        {
            if (beta == null || beta.Length < zoning.ZoneCount) throw new ArgumentException("beta needs one value per zone.");
            settings ??= new WaveSettings();
            var results = new WaveZoneResult[zoning.ZoneCount];
            int total = 0, done = 0;
            for (int z = 0; z < results.Length; z++)
                if (!Skipped(skip, z)) total++;
            for (int z = 0; z < results.Length; z++)
            {
                if (Skipped(skip, z)) continue;
                results[z] = RunZone(space, zoning, settings, beta, z, Seconds(settings, duration, z));
                progress?.Invoke(++done, total);
            }
            return results;
        }

        static WaveZoneResult RunZone(RoomSpace space, RoomZoning zoning, WaveSettings settings, float[] beta, int zone, float seconds)
        {
            var clock = Stopwatch.StartNew();
            var box = WaveBox.For(space, zoning, zone, settings);
            if (box.Cells > settings.CellBudget) return null;
            var grid = WaveGrid.Build(space, zoning, zone, box, beta);
            var sources = WaveSources.Pick(space, zoning, grid, zone, settings.SourcesPerZone);
            if (sources.Count == 0) return null;
            int steps = grid.StepsFor(seconds);
            var receivers = WaveReceivers.Find(space, zoning, grid, zone, steps);
            using var solver = new WaveSolver(grid, settings.CutoffHz);
            foreach (var source in sources) solver.Run(receivers, source.Cell, source.At, steps);
            return new WaveZoneResult
            {
                Zone = zone,
                Decay = receivers.Decay(),
                EnergyByZone = receivers.EnergyByZone(),
                Cells = box.Cells,
                Seconds = clock.Elapsed.TotalSeconds,
            };
        }

        static bool Skipped(bool[] skip, int zone) => skip != null && skip[zone];

        static float Seconds(WaveSettings settings, float[] duration, int zone)
        {
            float wanted = duration != null && duration[zone] > 0 ? duration[zone] : settings.MaxDuration;
            return Math.Min(wanted, settings.MaxDuration);
        }
    }
}
