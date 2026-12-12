namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Zoning thresholds: dB, m3, m and m. Two clusters are compared only over the anchors one of them hears within
    /// HeardDb of where that anchor is loudest: fainter levels rest on few rays, and a far space both hear faintly says
    /// nothing about whether they are one room. After the cut, touching zones sharing at least WideShare times the
    /// smaller one's volume^(2/3) of boundary are one room.
    /// </summary>
    public sealed class RoomZoningSettings
    {
        public float SplitDb = 4f;
        public float HeardDb = 6f;
        public float WideShare = 0.5f;
        public float MinZoneVolume = 4f;
        public float CutReach = 2f;
        public float LookupLeaf = 0.125f;
    }
}
