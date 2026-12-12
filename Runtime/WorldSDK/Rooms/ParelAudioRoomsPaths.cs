using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.WorldSDK
{
    /// <summary>
    /// The shortest ways from the listener through the open openings (Dijkstra over the openings, once for every
    /// sound), and the path a sound takes: through each opening where the line between its neighbours crosses it.
    /// </summary>
    internal sealed class ParelAudioRoomsPaths
    {
        private const float ShutBelow = 0.02f;

        private readonly ParelAudioRoomsData _data;
        private readonly List<int>[] _byZone;
        private readonly float[] _dist, _open;
        private readonly int[] _prev;
        private readonly bool[] _done;
        private int[] _heap;
        private readonly int[] _chain;
        private readonly Vector3[] _points;
        private int _heapCount;
        private Vector3 _ear;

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
            if (_done[o] || _open[o] < ShutBelow || cost >= _dist[o]) return;
            _dist[o] = cost;
            _prev[o] = from;
            Push(o);
        }

        /// <summary>
        /// The best way to a sound at <paramref name="at"/> in <paramref name="zone"/>: its length, total bend in
        /// degrees, how open it is (the product of its doors), and the first point it passes on the listener's side.
        /// </summary>
        internal bool Best(int zone, Vector3 at, out float length, out float bend, out float open, out Vector3 first)
        {
            length = bend = open = 0f;
            first = at;
            int last = -1;
            float best = float.MaxValue;
            List<int> ends = _byZone[zone];
            for (int i = 0; i < ends.Count; i++)
            {
                int o = ends[i];
                if (_dist[o] == float.MaxValue) continue;
                float cost = _dist[o] + Vector3.Distance(_data.openings[o].center, at);
                if (cost >= best) continue;
                best = cost;
                last = o;
            }

            if (last < 0) return false;
            int count = Chain(last);
            Thread(count, at);
            Measure(count, out length, out bend);
            open = 1f;
            for (int i = 0; i < count; i++) open *= _open[_chain[i]];
            first = _points[1];
            return true;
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
