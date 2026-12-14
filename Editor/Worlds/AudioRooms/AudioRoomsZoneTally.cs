using System.Collections.Generic;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// What the rays of one zone did, per band: energy times distance flown inside it, energy soaked up (surfaces and
    /// air), lost to the open sky, passed out through each opening and through the walls into each other zone. Leaked
    /// is the part of each opening's crossings that went through solid leaves away from its rectangle: through gaps
    /// finer than the leaves, such as the holes of a grille the octree did not find.
    /// </summary>
    internal sealed class AudioRoomsZoneTally
    {
        internal readonly double[] Flown = new double[3], Absorbed = new double[3], Sky = new double[3];
        internal readonly Dictionary<int, double[]> Crossed = new Dictionary<int, double[]>();
        internal readonly Dictionary<int, double[]> Leaked = new Dictionary<int, double[]>();
        internal readonly Dictionary<int, double[]> Through = new Dictionary<int, double[]>();
        internal double Hits, HitLength;
        internal int Rays, Strays;

        internal static void Add(Dictionary<int, double[]> into, int key, double e0, double e1, double e2)
        {
            if (!into.TryGetValue(key, out double[] t)) into[key] = t = new double[3];
            t[0] += e0;
            t[1] += e1;
            t[2] += e2;
        }

        /// <summary>
        /// A tallied energy as the area that would take it in a diffuse field, in m2: power through S is (c/4) E S and
        /// the energy times distance over the zone is c E V, so S = 4 V tally / flown.
        /// </summary>
        internal float Area(double tally, int band, float volume) => Flown[band] > 0.0 ? (float)(4.0 * volume * tally / Flown[band]) : 0f;
    }
}
