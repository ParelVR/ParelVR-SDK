using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.WorldSDK
{
    /// <summary>
    /// 3D Audio Rooms for the engine: where the listener is, and for each sound in another zone the three ways it
    /// arrives, summed per band: through the openings (from the first one, delayed by the way round), through the wall
    /// the two zones share, and the energy of the sound's room flowing into the listener's.
    /// </summary>
    internal sealed class ParelAudioRoomsHearing
    {
        private const float DoorChange = 0.02f;
        private const float DoorCheckEvery = 0.1f;
        private const float BlendReach = 1f;

        private ParelAudioRoomsBake _bake;
        private ParelAudioRoomsData _data;
        private ParelAudioRoomsEnergy _energy;
        private ParelAudioRoomsPaths _paths;
        private float[] _doorSeen = new float[0];
        private int _listener = -1;
        private Vector3 _ear;
        private float _nextRun, _nextDoorCheck;
        private int _version;
        private readonly float[] _through = new float[3], _around = new float[3];

        internal bool Ready => _data != null && _listener >= 0;
        internal ParelAudioRoomsData Data => _data;
        internal ParelAudioRoomsBake Bake => _bake;
        internal int ListenerZone => _listener;

        internal void Clear()
        {
            _bake = null;
            _data = null;
            _listener = -1;
        }

        internal void Prepare(Vector3 ear, float now)
        {
            ParelAudioRoomsBake bake = ParelAudioRoomsBake.Around(ear);
            bool fresh = bake != _bake || (bake != null && bake.data != _data) || (_data != null && _data.Version != _version);
            if (fresh) Load(bake);
            if (_data == null) return;
            bool doorsMoved = false;
            if (fresh || now >= _nextDoorCheck)
            {
                _nextDoorCheck = now + DoorCheckEvery;
                doorsMoved = DoorsMoved();
            }

            if (fresh || doorsMoved) _energy.Rebuild(_bake);
            int zone = _data.ZoneAt(ear);
            bool due = fresh || doorsMoved || zone != _listener || now >= _nextRun || (ear - _ear).sqrMagnitude > 0.04f;
            _listener = zone;
            if (!due || zone < 0) return;
            _ear = ear;
            _nextRun = now + 0.1f;
            _paths.Run(_bake, zone, ear);
        }

        private void Load(ParelAudioRoomsBake bake)
        {
            _bake = bake;
            _data = bake != null ? bake.data : null;
            _listener = -1;
            if (_data == null) return;
            _version = _data.Version;
            _energy = new ParelAudioRoomsEnergy(_data);
            _paths = new ParelAudioRoomsPaths(_data);
            _doorSeen = new float[bake.doors.Length];
            for (int i = 0; i < _doorSeen.Length; i++) _doorSeen[i] = bake.DoorOpen(i);
        }

        private bool DoorsMoved()
        {
            bool moved = false;
            for (int i = 0; i < _doorSeen.Length; i++)
            {
                float open = _bake.DoorOpen(i);
                if (Mathf.Abs(open - _doorSeen[i]) < DoorChange) continue;
                _doorSeen[i] = open;
                moved = true;
            }

            return moved;
        }

        /// <summary>Works out one sound; false when it is outside the rooms (the caller uses rays instead).</summary>
        internal bool Trace(ParelRaycastAudioVoice v, ParelRaycastAudio owner, Vector3 ear, Vector3 at, float d)
        {
            if (!Ready || !_data.Contains(at)) return false;
            int zone = _data.ZoneAt(at);
            if (zone < 0) return false;
            v.HasPath = false;
            v.LastKind = 0;
            if (zone == _listener || !owner.muffleThroughWalls)
            {
                for (int b = 0; b < 3; b++) v.RawDirect[b] = ParelRaycastAudioEngine.Air(owner, b, d);
                return true;
            }

            float length = 0f, bend = 0f, open = 0f;
            Vector3 first = at;
            bool around = owner.aroundCorners && _paths.Best(zone, at, out length, out bend, out open, out first);
            Mix(v.Source, owner, zone, d, around, length, bend, open);
            for (int b = 0; b < 3; b++)
            {
                v.RawDirect[b] = _through[b] * ParelRaycastAudioEngine.Air(owner, b, d);
                v.RawEcho[b] = Mathf.Min(1f, owner.roomLeak * Mathf.Sqrt(_energy.Share(zone, _listener, b)));
            }

            v.EchoSet = true;
            if (around) Arrive(v, ear, d, length, first);
            return true;
        }

        private void Mix(AudioSource s, ParelRaycastAudio owner, int zone, float d, bool around, float length, float bend, float open)
        {
            int wall = _energy.WallBetween(zone, _listener);
            float roll = Mathf.Max(ParelRaycastAudioEngine.Rolloff(s, d), 0.0001f);
            float spread = around ? Mathf.Clamp01(ParelRaycastAudioEngine.Rolloff(s, length) / roll) : 0f;
            for (int b = 0; b < 3; b++)
            {
                float wallGets = wall >= 0 ? Mathf.Pow(Mathf.Sqrt(_data.walls[wall].transmission[b]), owner.wallStrength) : 0f;
                float way = around ? spread * Mathf.Sqrt(open) * ParelRaycastAudioEngine.BendLoss(b, bend) * ParelRaycastAudioEngine.Air(owner, b, length) : 0f;
                _through[b] = Mathf.Min(1f, Mathf.Max(wallGets, owner.Quietest(b)));
                _around[b] = Mathf.Min(1f, way);
            }
        }

        private void Arrive(ParelRaycastAudioVoice v, Vector3 ear, float d, float length, Vector3 first)
        {
            float extra = length - d;
            for (int b = 0; b < 3; b++)
            {
                if (extra < 0.6f) v.RawDirect[b] = Mathf.Min(1f, Mathf.Sqrt(v.RawDirect[b] * v.RawDirect[b] + _around[b] * _around[b]));
                else v.RawPath[b] = _around[b];
            }

            if (extra < 0.6f) return;
            v.HasPath = true;
            v.PathExtra = extra;
            v.PathPoint = first;
            v.PathDir = (first - ear).normalized;
        }

        /// <summary>The listener's room for the echo tail, blended with the next one across a nearby opening.</summary>
        internal bool Tail(out float closed, out float rtLow, out float rtHigh)
        {
            closed = rtLow = rtHigh = 0f;
            if (!Ready) return false;
            Room(_listener, out closed, out rtLow, out rtHigh);
            int other = NearestNeighbour(out float near);
            if (other < 0) return true;
            Room(other, out float c2, out float l2, out float h2);
            float w = 0.5f * near;
            closed = Mathf.Lerp(closed, c2, w);
            rtLow = Mathf.Lerp(rtLow, l2, w);
            rtHigh = Mathf.Lerp(rtHigh, h2, w);
            return true;
        }

        private void Room(int zone, out float closed, out float rtLow, out float rtHigh)
        {
            ParelAudioRoomsData.Zone z = _data.zones[zone];
            closed = z.outdoors ? 0f : 1f;
            rtLow = Mathf.Clamp(Mathf.Lerp(z.decaySeconds.low, z.decaySeconds.mid, 0.5f), 0.1f, 8f);
            rtHigh = Mathf.Clamp(Mathf.Min(z.decaySeconds.high, rtLow), 0.08f, 8f);
        }

        private int NearestNeighbour(out float near)
        {
            near = 0f;
            int other = -1;
            List<int> openings = _paths.OpeningsOf(_listener);
            for (int i = 0; i < openings.Count; i++)
            {
                ParelAudioRoomsData.Opening o = _data.openings[openings[i]];
                float n = 1f - Vector3.Distance(_ear, o.center) / (BlendReach + Mathf.Max(o.halfWidth, o.halfHeight));
                if (n <= near) continue;
                near = n;
                other = o.a == _listener ? o.b : o.a;
            }

            return other;
        }
    }
}
