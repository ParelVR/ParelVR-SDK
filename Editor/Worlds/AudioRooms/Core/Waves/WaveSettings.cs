namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Settings of the optional low-band wave pass.</summary>
    public sealed class WaveSettings
    {
        /// <summary>Cubic cell edge in metres.</summary>
        public float Cell = 0.125f;

        /// <summary>How far the grid may reach past the zone's own box into its linked zones, in metres.</summary>
        public float Reach = 4f;

        /// <summary>Zones whose grid needs more cells are not solved.</summary>
        public long CellBudget = 4_000_000;

        /// <summary>The source pulse's spectrum is about 20 dB below its peak here.</summary>
        public float CutoffHz = 400f;

        public int SourcesPerZone = 2;

        /// <summary>Most seconds simulated per run.</summary>
        public float MaxDuration = 1.5f;
    }
}
