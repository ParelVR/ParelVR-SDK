using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.WorldSDK
{
    /// <summary>
    /// Sound energy filling the rooms like a gas: each zone soaks some up by its materials and passes the rest on to
    /// its neighbours, freely through open openings and by their transmission through walls and closed doors. Solved
    /// for the steady state, per band, for each zone a sound plays in.
    /// </summary>
    internal sealed class ParelAudioRoomsEnergy
    {
        private const int Sweeps = 300;
        private const float Tolerance = 1e-5f;

        private readonly ParelAudioRoomsData _data;
        private readonly int _zones;
        private readonly float[] _absorb;
        private readonly List<int>[] _links;
        private readonly List<int> _linkOther = new List<int>();
        private readonly List<float> _linkCoupling = new List<float>();
        private readonly Dictionary<int, float[]> _solved = new Dictionary<int, float[]>();
        private readonly Dictionary<int, int> _solvedAt = new Dictionary<int, int>();
        private int _epoch;
        private readonly Dictionary<long, int> _wallOf = new Dictionary<long, int>();

        internal ParelAudioRoomsEnergy(ParelAudioRoomsData data)
        {
            _data = data;
            _zones = data.zones.Length;
            _absorb = new float[3 * _zones];
            _links = new List<int>[_zones];
            for (int i = 0; i < _zones; i++) _links[i] = new List<int>();
            for (int w = 0; w < data.walls.Length; w++) _wallOf[Key(data.walls[w].a, data.walls[w].b)] = w;
        }

        /// <summary>The wall the two zones share, or -1.</summary>
        internal int WallBetween(int a, int b) => _wallOf.TryGetValue(Key(a, b), out int w) ? w : -1;

        /// <summary>Recomputes how the zones are joined (after a door moved); with no bake, every door is open.</summary>
        internal void Rebuild(ParelAudioRoomsBake bake)
        {
            _epoch++;
            _linkOther.Clear();
            _linkCoupling.Clear();
            for (int i = 0; i < _zones; i++)
            {
                _links[i].Clear();
                for (int b = 0; b < 3; b++) _absorb[b * _zones + i] = _data.zones[i].absorptionArea[b];
            }

            for (int o = 0; o < _data.openings.Length; o++) AddOpening(bake, _data.openings[o]);
            for (int w = 0; w < _data.walls.Length; w++)
            {
                ParelAudioRoomsData.Wall wall = _data.walls[w];
                Link(wall.a, wall.b, wall.area * wall.transmission.low, wall.area * wall.transmission.mid, wall.area * wall.transmission.high);
            }

            for (int i = 0; i < _absorb.Length; i++) _absorb[i] = Mathf.Max(_absorb[i], 0.5f);
        }

        private void AddOpening(ParelAudioRoomsBake bake, ParelAudioRoomsData.Opening o) =>
            Link(o.a, o.b, Passing(bake, o, 0), Passing(bake, o, 1), Passing(bake, o, 2));

        /// <summary>How far the opening's door is open (1 for no door, or with no bake).</summary>
        internal static float Open(ParelAudioRoomsBake bake, ParelAudioRoomsData.Opening o) => bake != null ? bake.DoorOpen(o.door) : 1f;

        /// <summary>What the opening passes now in one band, in m2: its coupling as far as the door is open, the rest through the shut door.</summary>
        internal static float Passing(ParelAudioRoomsBake bake, ParelAudioRoomsData.Opening o, int band)
        {
            float open = Open(bake, o);
            ParelAcoustic door = bake != null && o.door >= 0 && o.door < bake.doors.Length && bake.doors[o.door] != null
                ? bake.doors[o.door].Material
                : ParelAcoustic.Generic;
            return o.coupling[band] * open + o.area * (1f - open) * door.RoomTau(band);
        }

        private void Link(int a, int b, float low, float mid, float high)
        {
            if (a < 0 || b < 0 || a >= _zones || b >= _zones || a == b) return;
            AddHalf(a, b, low, mid, high);
            AddHalf(b, a, low, mid, high);
        }

        private void AddHalf(int from, int to, float low, float mid, float high)
        {
            _links[from].Add(_linkOther.Count);
            _linkOther.Add(to);
            _linkCoupling.Add(low);
            _linkCoupling.Add(mid);
            _linkCoupling.Add(high);
        }

        /// <summary>For a sound of unit power in <paramref name="source"/>: each zone's energy per band (band * zones + zone), 1/A in a lone room.</summary>
        internal float[] From(int source)
        {
            if (_solved.TryGetValue(source, out float[] x) && _solvedAt[source] == _epoch) return x;
            if (x == null) _solved[source] = x = new float[3 * _zones];
            for (int b = 0; b < 3; b++) Solve(source, b, x);
            _solvedAt[source] = _epoch;
            return x;
        }

        /// <summary>
        /// How loud a sound in <paramref name="source"/> fills <paramref name="listener"/>'s room, against the same sound
        /// played inside it (1 = as if in the same room), per band, as energy.
        /// </summary>
        internal float Share(int source, int listener, int band)
        {
            if (source == listener) return 1f;
            int at = band * _zones + listener;
            return Mathf.Min(1f, From(source)[at] * _absorb[at]);
        }

        private void Solve(int source, int band, float[] x)
        {
            int offset = band * _zones;
            for (int sweep = 0; sweep < Sweeps; sweep++)
            {
                float change = 0f, size = 0f;
                for (int i = 0; i < _zones; i++)
                {
                    float next = Settle(i, source, band, offset, x);
                    change = Mathf.Max(change, Mathf.Abs(next - x[offset + i]));
                    size = Mathf.Max(size, next);
                    x[offset + i] = next;
                }

                if (change <= size * Tolerance) return;
            }
        }

        private float Settle(int zone, int source, int band, int offset, float[] x)
        {
            float inflow = zone == source ? 1f : 0f, outflow = _absorb[offset + zone];
            List<int> links = _links[zone];
            for (int k = 0; k < links.Count; k++)
            {
                int link = links[k];
                float c = _linkCoupling[link * 3 + band];
                inflow += c * x[offset + _linkOther[link]];
                outflow += c;
            }

            return inflow / outflow;
        }

        private static long Key(int a, int b) => a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
    }
}
