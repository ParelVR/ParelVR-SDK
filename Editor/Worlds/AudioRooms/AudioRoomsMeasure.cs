using ParelVR.WorldSDK;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Turns the second pass's tallies into what the game reads: each zone's absorption, decay and enclosure, whether it
    /// is outdoors, and how much sound each opening and wall passes, from both sides' rays. Sound that leaves a zone for
    /// open air does not come back, so for the decay it counts as taken, like sound gone to the sky; the enclosure is the
    /// share of all that is taken by the zone's own surfaces and air.
    /// </summary>
    internal sealed class AudioRoomsMeasure
    {
        private const float MinDecay = 0.05f, MaxDecay = 12f;

        internal ParelBands[] Absorption, Decay;
        internal float[] Surface, Enclosure;
        internal bool[] Outdoors;
        internal ParelBands[] OpeningCoupling, WallTransmission;

        /// <summary>Per opening, mid band: the area of the sound that crossed it outside its rectangle (see <see cref="AudioRoomsZoneTally"/>).</summary>
        internal float[] OpeningLeak;
        internal AudioRoomsZoneTally[] Tallies;
        internal int Strays;

        internal static AudioRoomsMeasure From(RoomZoning zoning, AudioRoomsZoneTally[] tallies)
        {
            var m = new AudioRoomsMeasure { Tallies = tallies };
            int zones = zoning.ZoneCount;
            m.Absorption = new ParelBands[zones];
            m.Decay = new ParelBands[zones];
            m.Surface = new float[zones];
            m.Outdoors = new bool[zones];
            m.Enclosure = new float[zones];
            for (int z = 0; z < zones; z++) m.Zone(zoning, tallies[z], z);
            m.OpeningCoupling = new ParelBands[zoning.Openings.Length];
            m.OpeningLeak = new float[zoning.Openings.Length];
            for (int o = 0; o < m.OpeningCoupling.Length; o++) m.Opening(zoning, tallies, o);
            m.WallTransmission = new ParelBands[zoning.Walls.Length];
            for (int w = 0; w < m.WallTransmission.Length; w++) m.Wall(zoning, tallies, w);
            return m;
        }

        private void Zone(RoomZoning zoning, AudioRoomsZoneTally t, int z)
        {
            var zone = zoning.Zones[z];
            float v = zone.Volume;
            Strays += t.Strays;
            Outdoors[z] = zone.Forced ? zone.ForcedOutdoors : zone.Open;
            Surface[z] = t.HitLength > 0.0 ? (float)(4.0 * v * t.Hits / t.HitLength) : 0f;
            double[] gone = ToOpenAir(zoning, t, z);
            float a0 = Mathf.Max(0.5f, t.Area(t.Absorbed[0] + t.Sky[0], 0, v));
            float a1 = Mathf.Max(0.5f, t.Area(t.Absorbed[1] + t.Sky[1], 1, v));
            float a2 = Mathf.Max(0.5f, t.Area(t.Absorbed[2] + t.Sky[2], 2, v));
            Absorption[z] = new ParelBands(a0, a1, a2);
            Decay[z] = new ParelBands(DecayOf(v, a0 + t.Area(gone[0], 0, v)), DecayOf(v, a1 + t.Area(gone[1], 1, v)), DecayOf(v, a2 + t.Area(gone[2], 2, v)));
            double taken = t.Absorbed[1] + t.Sky[1] + gone[1];
            Enclosure[z] = Outdoors[z] ? 0f : taken > 0.0 ? (float)(t.Absorbed[1] / taken) : 1f;
        }

        /// <summary>Per band: what the zone's rays carried out through openings into open zones.</summary>
        private static double[] ToOpenAir(RoomZoning zoning, AudioRoomsZoneTally t, int z)
        {
            var gone = new double[3];
            foreach (var (o, e) in t.Crossed)
            {
                RoomOpening opening = zoning.Openings[o];
                int other = opening.A == z ? opening.B : opening.A;
                if (!zoning.Zones[other].Open) continue;
                for (int b = 0; b < 3; b++) gone[b] += e[b];
            }

            return gone;
        }

        private static float DecayOf(float volume, float absorption) => Mathf.Clamp(0.161f * volume / absorption, MinDecay, MaxDecay);

        private void Opening(RoomZoning zoning, AudioRoomsZoneTally[] tallies, int o)
        {
            var opening = zoning.Openings[o];
            float Band(int b) => Both(opening.A, opening.B,
                Passed(tallies[opening.A], tallies[opening.A].Crossed, o, b, zoning.Zones[opening.A].Volume),
                Passed(tallies[opening.B], tallies[opening.B].Crossed, o, b, zoning.Zones[opening.B].Volume));
            OpeningCoupling[o] = new ParelBands(Band(0), Band(1), Band(2));
            OpeningLeak[o] = Both(opening.A, opening.B,
                Passed(tallies[opening.A], tallies[opening.A].Leaked, o, 1, zoning.Zones[opening.A].Volume),
                Passed(tallies[opening.B], tallies[opening.B].Leaked, o, 1, zoning.Zones[opening.B].Volume));
        }

        private void Wall(RoomZoning zoning, AudioRoomsZoneTally[] tallies, int w)
        {
            var wall = zoning.Walls[w];
            float area = Mathf.Max(wall.Area, 0.01f);
            float Band(int b) => Mathf.Clamp01(Both(wall.A, wall.B,
                Passed(tallies[wall.A], tallies[wall.A].Through, wall.B, b, zoning.Zones[wall.A].Volume),
                Passed(tallies[wall.B], tallies[wall.B].Through, wall.A, b, zoning.Zones[wall.B].Volume)) / area);
            WallTransmission[w] = new ParelBands(Band(0), Band(1), Band(2));
        }

        private static float Passed(AudioRoomsZoneTally t, System.Collections.Generic.Dictionary<int, double[]> tally, int key, int band, float volume) =>
            tally.TryGetValue(key, out double[] e) ? t.Area(e[band], band, volume) : 0f;

        /// <summary>One value from both sides' estimates: the indoor side's alone when the other is outdoors (its sound is not spread evenly).</summary>
        private float Both(int a, int b, float fromA, float fromB)
        {
            if (Outdoors[a] != Outdoors[b]) return Outdoors[a] ? fromB : fromA;
            if (fromA <= 0f || fromB <= 0f) return Mathf.Max(fromA, fromB);
            return 0.5f * (fromA + fromB);
        }
    }
}
