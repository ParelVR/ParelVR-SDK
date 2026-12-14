using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.WorldSDK
{
    /// <summary>
    /// The shortest ways from the listener through the open openings (Dijkstra over the openings, once for every
    /// sound), and the ways a sound takes: one through each opening of its room that the listener reaches, the shortest
    /// first, each passing every opening on it where the line between its neighbours crosses it.
    /// </summary>
    internal sealed class ParelAudioRoomsPaths
    {
        /// <summary>
        /// One way from a sound to the listener: its length, total bend in degrees, how open it is (the product of its
        /// doors), its narrowest opening's area, the first point it passes on the listener's side and that opening.
        /// </summary>
        internal struct Way
        {
            public float length, bend, open, area;
            public Vector3 first;
            public int near;
        }

        private const int MostPicked = 64;

        private readonly ParelAudioRoomsData _data;
        private readonly List<int>[] _byZone;
        private readonly float[] _dist, _open;
        private float _shutBelow;
        private readonly int[] _prev;
        private readonly bool[] _done;
        private int[] _heap;
        private readonly int[] _chain;
        private readonly Vector3[] _points;
        private int _heapCount;
        private Vector3 _ear;
        private readonly float[] _pickedCost = new float[MostPicked];
        private readonly int[] _picked = new int[MostPicked];

        internal ParelAudioRoomsPaths(ParelAudioRoomsData data)
        {
            _data = data;
            int n = data.openings.Length;
            _dist = new float[n];
            _open = new float[n];
            _prev = new int[n];
            _done = new bool[n];
            _heap = new int[n * 2 + 4];
            _chain = new int[n];
            _points = new Vector3[n + 2];
            _byZone = new List<int>[data.zones.Length];
            for (int z = 0; z < _byZone.Length; z++) _byZone[z] = new List<int>();
            for (int o = 0; o < n; o++)
            {
                AddTo(data.openings[o].a, o);
                AddTo(data.openings[o].b, o);
            }
        }

        private void AddTo(int zone, int opening)
        {
            if (zone >= 0 && zone < _byZone.Length) _byZone[zone].Add(opening);
        }

        internal List<int> OpeningsOf(int zone) => _byZone[zone];

        internal void Run(ParelAudioRoomsBake bake, int listenerZone, Vector3 ear)
        {
            _ear = ear;
            _shutBelow = ParelAudioRoomsSettings.PlayingOf(bake.settings).shutBelow;
            _heapCount = 0;
            for (int o = 0; o < _dist.Length; o++)
            {
                _dist[o] = float.MaxValue;
                _prev[o] = -1;
                _done[o] = false;
                _open[o] = bake.DoorOpen(_data.openings[o].door);
            }

            List<int> first = _byZone[listenerZone];
            for (int i = 0; i < first.Count; i++) Relax(first[i], -1, Vector3.Distance(ear, _data.openings[first[i]].center));
            while (_heapCount > 0) Visit(Pop());
        }

        private void Visit(int o)
        {
            if (_done[o]) return;
            _done[o] = true;
            ParelAudioRoomsData.Opening at = _data.openings[o];
            VisitZone(o, at.a);
            VisitZone(o, at.b);
        }

        private void VisitZone(int from, int zone)
        {
            List<int> next = _byZone[zone];
            Vector3 c = _data.openings[from].center;
            for (int i = 0; i < next.Count; i++)
            {
                int o = next[i];
                if (o != from) Relax(o, from, _dist[from] + Vector3.Distance(c, _data.openings[o].center));
            }
        }

        private void Relax(int o, int from, float cost)
        {
            if (_done[o] || _open[o] < _shutBelow || cost >= _dist[o]) return;
            _dist[o] = cost;
            _prev[o] = from;
            Push(o);
        }

        /// <summary>
        /// The ways to a sound at <paramref name="at"/> in <paramref name="zone"/>, the shortest <paramref name="most"/>:
        /// one through each of the zone's openings the listener reaches, entering the zone there. Returns how many.
        /// </summary>
        internal int Ways(int zone, Vector3 at, Way[] into, int most)
        {
            int n = Pick(zone, at, Mathf.Min(most, Mathf.Min(into.Length, MostPicked)));
            for (int i = 0; i < n; i++)
            {
                int o = _picked[i];
                int count = Chain(o);
                Thread(count, at);
                Measure(count, out float length, out float bend);
                var way = new Way { length = length, bend = bend, open = 1f, area = float.MaxValue, first = _points[1], near = _chain[0] };
                for (int c = 0; c < count; c++)
                {
                    way.open *= _open[_chain[c]];
                    way.area = Mathf.Min(way.area, _data.openings[_chain[c]].area);
                }

                into[i] = way;
            }

            return n;
        }

        /// <summary>The zone's openings with a way in, by the way's length to the sound, the shortest <paramref name="most"/> kept in order.</summary>
        private int Pick(int zone, Vector3 at, int most)
        {
            int n = 0;
            List<int> ends = _byZone[zone];
            for (int i = 0; i < ends.Count; i++)
            {
                int o = ends[i];
                if (_dist[o] == float.MaxValue || !Enters(o, zone)) continue;
                float cost = _dist[o] + Vector3.Distance(_data.openings[o].center, at);
                if (n == most && cost >= _pickedCost[n - 1]) continue;
                int k = n < most ? n++ : n - 1;
                for (; k > 0 && _pickedCost[k - 1] > cost; k--) (_pickedCost[k], _picked[k]) = (_pickedCost[k - 1], _picked[k - 1]);
                (_pickedCost[k], _picked[k]) = (cost, o);
            }

            return n;
        }

        /// <summary>Whether the way to an opening of the zone arrives from its other side: not from inside the zone, which would only be a detour.</summary>
        private bool Enters(int o, int zone)
        {
            int prev = _prev[o];
            if (prev < 0) return true;
            ParelAudioRoomsData.Opening at = _data.openings[o], before = _data.openings[prev];
            int other = at.a == zone ? at.b : at.a;
            return before.a == other || before.b == other;
        }

        private int Chain(int last)
        {
            int count = 0;
            for (int o = last; o >= 0 && count < _chain.Length; o = _prev[o]) _chain[count++] = o;
            System.Array.Reverse(_chain, 0, count);
            return count;
        }

        private void Thread(int count, Vector3 at)
        {
            _points[0] = _ear;
            _points[count + 1] = at;
            for (int i = 0; i < count; i++) _points[i + 1] = _data.openings[_chain[i]].center;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < count; i++) _points[i + 1] = Through(_data.openings[_chain[i]], _points[i], _points[i + 2]);
        }

        private static Vector3 Through(ParelAudioRoomsData.Opening o, Vector3 from, Vector3 to)
        {
            Vector3 line = to - from;
            float across = Vector3.Dot(line, o.normal);
            Vector3 hit = Mathf.Abs(across) > 0.0001f ? from + line * Mathf.Clamp01(Vector3.Dot(o.center - from, o.normal) / across) : o.center;
            Vector3 offset = hit - o.center;
            float x = Mathf.Clamp(Vector3.Dot(offset, o.right), -o.halfWidth, o.halfWidth);
            float y = Mathf.Clamp(Vector3.Dot(offset, o.up), -o.halfHeight, o.halfHeight);
            return o.center + o.right * x + o.up * y;
        }

        private void Measure(int count, out float length, out float bend)
        {
            length = bend = 0f;
            for (int i = 0; i <= count; i++) length += Vector3.Distance(_points[i], _points[i + 1]);
            for (int i = 1; i <= count; i++) bend += Vector3.Angle(_points[i] - _points[i - 1], _points[i + 1] - _points[i]);
        }

        private void Push(int o)
        {
            if (_heapCount >= _heap.Length) System.Array.Resize(ref _heap, _heap.Length * 2);
            int i = _heapCount++;
            _heap[i] = o;
            while (i > 0)
            {
                int parent = (i - 1) >> 1;
                if (_dist[_heap[parent]] <= _dist[_heap[i]]) break;
                (_heap[parent], _heap[i]) = (_heap[i], _heap[parent]);
                i = parent;
            }
        }

        private int Pop()
        {
            int top = _heap[0];
            _heap[0] = _heap[--_heapCount];
            int i = 0;
            while (true)
            {
                int l = 2 * i + 1, r = l + 1, m = i;
                if (l < _heapCount && _dist[_heap[l]] < _dist[_heap[m]]) m = l;
                if (r < _heapCount && _dist[_heap[r]] < _dist[_heap[m]]) m = r;
                if (m == i) return top;
                (_heap[m], _heap[i]) = (_heap[i], _heap[m]);
                i = m;
            }
        }
    }
}
