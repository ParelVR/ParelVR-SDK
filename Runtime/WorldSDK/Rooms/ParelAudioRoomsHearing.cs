using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.WorldSDK
{
    /// <summary>
    /// 3D Audio Rooms for the engine: where the listener is, and for each sound in another zone the three ways it
    /// arrives, summed per band: through the openings (every way round at once, delayed and turned as they point on the
    /// whole), through the wall the two zones share, and the energy of the sound's room flowing into the listener's.
    /// </summary>
    internal sealed class ParelAudioRoomsHearing
    {
        private const int WaysRoom = 64;
        private const float MidWave = 0.343f;

        private ParelAudioRoomsBake _bake;
        private ParelAudioRoomsData _data;
        private ParelAudioRoomsEnergy _energy;
        private ParelAudioRoomsPaths _paths;
        private float[] _doorSeen = new float[0];
        private int _listener = -1;
        private Vector3 _ear;
        private float _nextRun, _nextDoorCheck;
        private int _version;
        private readonly float[] _through = new float[3], _near = new float[3], _far = new float[3];
        private readonly ParelAudioRoomsPaths.Way[] _ways = new ParelAudioRoomsPaths.Way[WaysRoom];
        private readonly float[] _wayMid = new float[WaysRoom];

        internal bool Ready => _data != null && _listener >= 0;
        internal ParelAudioRoomsData Data => _data;
        internal ParelAudioRoomsBake Bake => _bake;
        internal int ListenerZone => _listener;
        private ParelAudioRoomsSettings.Playing Playing => ParelAudioRoomsSettings.PlayingOf(_bake != null ? _bake.settings : null);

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
                _nextDoorCheck = now + Playing.doorCheckEvery;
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
            float change = Playing.doorChange;
            for (int i = 0; i < _doorSeen.Length; i++)
            {
                float open = _bake.DoorOpen(i);
                if (Mathf.Abs(open - _doorSeen[i]) < change) continue;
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

            int ways = owner.aroundCorners ? _paths.Ways(zone, at, _ways, Mathf.Clamp(Playing.mostWays, 1, WaysRoom)) : 0;
            Through(owner, zone);
            for (int b = 0; b < 3; b++)
            {
                v.RawDirect[b] = _through[b] * ParelRaycastAudioEngine.Air(owner, b, d);
                v.RawEcho[b] = Mathf.Min(1f, owner.roomLeak * Mathf.Sqrt(_energy.Share(zone, _listener, b)));
            }

            v.EchoSet = true;
            if (ways > 0) Around(v, owner, ear, d, ways);
            return true;
        }

        private void Through(ParelRaycastAudio owner, int zone)
        {
            int wall = _energy.WallBetween(zone, _listener);
            for (int b = 0; b < 3; b++)
            {
                float wallGets = wall >= 0 ? Mathf.Pow(Mathf.Sqrt(_data.walls[wall].transmission[b]), owner.wallStrength) : 0f;
                _through[b] = Mathf.Min(1f, Mathf.Max(wallGets, owner.Quietest(b)));
            }
        }

        /// <summary>
        /// Adds up the ways round through the openings as energy, each weighed by how much its narrowest opening lets
        /// by (Pass) next to the most open way: a sliver beside a doorway adds little, two windows side by side add as
        /// two. Ways through the same opening on the listener's side arrive through it once: the strongest counts. Ways
        /// barely longer than the straight line join the direct sound; the rest arrive late, from where they point on the
        /// whole, or from the loudest when they disagree.
        /// </summary>
        private void Around(ParelRaycastAudioVoice v, ParelRaycastAudio owner, Vector3 ear, float d, int count)
        {
            ParelAudioRoomsSettings.Playing p = Playing;
            float widest = 0f;
            for (int i = 0; i < count; i++) widest = Mathf.Max(widest, Pass(_ways[i], ear));
            if (widest <= 0f) return;
            float roll = Mathf.Max(ParelRaycastAudioEngine.Rolloff(v.Source, d), 0.0001f);
            for (int i = 0; i < count; i++) _wayMid[i] = Energy(_ways[i], owner, v.Source, ear, roll, widest, 1);
            for (int b = 0; b < 3; b++) _near[b] = _far[b] = 0f;
            Vector3 toward = Vector3.zero, loudestDir = Vector3.zero;
            float late = 0f, reach = 0f, weight = 0f, loudest = 0f;
            for (int i = 0; i < count; i++)
            {
                if (!Strongest(i, count)) continue;
                ParelAudioRoomsPaths.Way w = _ways[i];
                float extra = w.length - d, mid = _wayMid[i];
                for (int b = 0; b < 3; b++)
                {
                    float e = b == 1 ? mid : Energy(w, owner, v.Source, ear, roll, widest, b);
                    if (extra < p.directWithin) _near[b] += e;
                    else _far[b] += e;
                }

                if (extra < p.directWithin || mid <= 0f) continue;
                Vector3 dir = (w.first - ear).normalized;
                toward += dir * mid;
                late += extra * mid;
                reach += Vector3.Distance(w.first, ear) * mid;
                weight += mid;
                if (mid <= loudest) continue;
                loudest = mid;
                loudestDir = dir;
            }

            for (int b = 0; b < 3; b++) v.RawDirect[b] = Mathf.Min(1f, Mathf.Sqrt(v.RawDirect[b] * v.RawDirect[b] + _near[b]));
            if (weight <= 0f) return;
            for (int b = 0; b < 3; b++) v.RawPath[b] = Mathf.Min(1f, Mathf.Sqrt(_far[b]));
            v.HasPath = true;
            v.PathExtra = late / weight;
            v.PathDir = toward.magnitude >= p.agree * weight ? toward.normalized : loudestDir;
            v.PathPoint = ear + v.PathDir * (reach / weight);
        }

        /// <summary>The energy a way brings in one band: by how much its narrowest opening passes next to the widest way's, spreading, doors, bends and air.</summary>
        private static float Energy(ParelAudioRoomsPaths.Way w, ParelRaycastAudio owner, AudioSource source, Vector3 ear, float roll, float widest, int band)
        {
            float share = Pass(w, ear) / widest;
            float spread = Mathf.Clamp01(ParelRaycastAudioEngine.Rolloff(source, w.length) / roll);
            float g = spread * Mathf.Sqrt(w.open) * ParelRaycastAudioEngine.BendLoss(band, w.bend) * ParelRaycastAudioEngine.Air(owner, band, w.length);
            return share * g * g;
        }

        /// <summary>Whether way i brings the most of the ways through its opening on the listener's side (the first of equals).</summary>
        private bool Strongest(int i, int count)
        {
            for (int j = 0; j < count; j++)
                if (j != i && _ways[j].near == _ways[i].near && (_wayMid[j] > _wayMid[i] || (_wayMid[j] == _wayMid[i] && j < i))) return false;
            return true;
        }

        /// <summary>
        /// How much of a sound a way's narrowest opening lets by: its area against the first Fresnel zone's at 1 kHz
        /// between the listener's side and the sound's. An opening much wider than that zone passes all of it.
        /// </summary>
        private static float Pass(ParelAudioRoomsPaths.Way w, Vector3 ear)
        {
            float near = Mathf.Max(0.1f, Vector3.Distance(w.first, ear)), far = Mathf.Max(0.1f, w.length - near);
            float zone = Mathf.PI * MidWave * near * far / (near + far);
            return w.area / (w.area + zone);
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
            closed = z.outdoors ? 0f : _data.format >= 2 ? z.enclosure : 1f;
            rtLow = Mathf.Clamp(Mathf.Lerp(z.decaySeconds.low, z.decaySeconds.mid, 0.5f), 0.1f, 8f);
            rtHigh = Mathf.Clamp(Mathf.Min(z.decaySeconds.high, rtLow), 0.08f, 8f);
        }

        private int NearestNeighbour(out float near)
        {
            near = 0f;
            int other = -1;
            float blend = Playing.blendReach;
            List<int> openings = _paths.OpeningsOf(_listener);
            for (int i = 0; i < openings.Count; i++)
            {
                ParelAudioRoomsData.Opening o = _data.openings[openings[i]];
                float n = 1f - Vector3.Distance(_ear, o.center) / (blend + Mathf.Max(o.halfWidth, o.halfHeight));
                if (n <= near) continue;
                near = n;
                other = o.a == _listener ? o.b : o.a;
            }

            return other;
        }
    }
}
