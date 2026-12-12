namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>What the wave pass measured for one zone.</summary>
    public sealed class WaveZoneResult
    {
        public int Zone;

        /// <summary>Low-band T60 in seconds from the zone's Schroeder curve; NaN when it never fell 25 dB.</summary>
        public float Decay;

        /// <summary>
        /// Per zone id: the mean over its receivers of the time integral of p squared, averaged over runs; NaN where the grid
        /// held no receivers. Receivers within 2 m of a run's source are left out unless that leaves their zone none.
        /// </summary>
        public float[] EnergyByZone;

        public long Cells;
        public double Seconds;
    }
}
