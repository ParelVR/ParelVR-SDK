using System.Collections.Generic;
using ParelVR.WorldSDK;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Second simulation pass: sound let loose in each zone, followed until it leaves through an opening, fades or flies
    /// off into the sky, with everything it does tallied per zone (see <see cref="AudioRoomsZoneTally"/>).
    /// </summary>
    internal sealed class AudioRoomsCouplingPass : AudioRoomsTraceListener
    {
        internal const int RaysPerZone = 4096;
        private const float Off = 0.02f;

        private readonly RoomZoning _zoning;
        private readonly AudioRoomsWallWalk _walls;
        private readonly AudioRoomsOpeningRects _rects;
        private readonly Bounds[] _bounds;
        internal readonly AudioRoomsZoneTally[] Tallies;

        private AudioRoomsCouplingPass(RoomSpace space, RoomZoning zoning)
        {
            _zoning = zoning;
            _walls = new AudioRoomsWallWalk(space, zoning.ZoneOfLeaf);
            _rects = new AudioRoomsOpeningRects(zoning);
            _bounds = new Bounds[zoning.ZoneCount];
            Tallies = new AudioRoomsZoneTally[zoning.ZoneCount];
            for (int z = 0; z < Tallies.Length; z++)
            {
                Tallies[z] = new AudioRoomsZoneTally();
                _bounds[z].SetMinMax(zoning.Zones[z].Min.ToUnity(), zoning.Zones[z].Max.ToUnity());
            }
        }

        internal static AudioRoomsZoneTally[] Run(AudioRoomsTracer tracer, RoomSpace space, RoomZoning zoning)
        {
            var pass = new AudioRoomsCouplingPass(space, zoning);
            List<Vector3>[] starts = pass.Starts(space);
            var rays = new List<BakeRay>();
            for (int z = 0; z < zoning.ZoneCount; z++)
            {
                for (int i = 0; i < RaysPerZone && starts[z].Count > 0; i++) rays.Add(BakeRay.Start(starts[z][i % starts[z].Count], z, rays.Count));
                pass.Tallies[z].Rays = starts[z].Count > 0 ? RaysPerZone : 0;
            }

            tracer.Run(rays.ToArray(), pass);
            return pass.Tallies;
        }

        /// <summary>Where each zone's rays start: its probes that lie in it after the boundaries moved, else its middle.</summary>
        private List<Vector3>[] Starts(RoomSpace space)
        {
            var starts = new List<Vector3>[_zoning.ZoneCount];
            for (int z = 0; z < starts.Length; z++) starts[z] = new List<Vector3>();
            for (int p = 0; p < space.Probes.Length; p++)
            {
                int zone = _zoning.ZoneOfProbe[p];
                if (zone >= 0 && _zoning.ZoneAt(space.Probes[p]) == zone) starts[zone].Add(space.Probes[p].ToUnity());
            }

            for (int z = 0; z < starts.Length; z++)
                if (starts[z].Count == 0 && _zoning.ZoneAt(_zoning.Zones[z].Centre) == z) starts[z].Add(_zoning.Zones[z].Centre.ToUnity());
            return starts;
        }

        internal override bool Segment(ref BakeRay ray, Vector3 to, float length, bool hit)
        {
            AudioRoomsZoneTally t = Tallies[ray.owner];
            int opening = _rects.FirstCrossed(ray.owner, ray.from, ray.dir, length, out float at);
            if (opening >= 0)
            {
                Fly(t, ray, at, out float l0, out float l1, out float l2);
                AudioRoomsZoneTally.Add(t.Crossed, opening, ray.e0 * l0, ray.e1 * l1, ray.e2 * l2);
                return false;
            }

            if (!hit)
            {
                Bounds b = _bounds[ray.owner];
                float inside = AudioRoomsVectors.BoxExit(b.min, b.max, ray.from, ray.dir);
                Fly(t, ray, Mathf.Min(inside, length), out float s0, out float s1, out float s2);
                t.Sky[0] += ray.e0 * s0;
                t.Sky[1] += ray.e1 * s1;
                t.Sky[2] += ray.e2 * s2;
                return false;
            }

            Fly(t, ray, length, out float k0, out float k1, out float k2);
            t.Hits += 1.0;
            t.HitLength += length;
            return Stays(t, ray, to, k0, k1, k2);
        }

        internal override bool Hit(ref BakeRay ray, RaycastHit hit, Vector3 normal, ParelAcoustic m)
        {
            AudioRoomsZoneTally t = Tallies[ray.owner];
            t.Absorbed[0] += ray.e0 * m.aL;
            t.Absorbed[1] += ray.e1 * m.aM;
            t.Absorbed[2] += ray.e2 * m.aH;
            int behind = _walls.Through(hit.point, normal, m, out float k0, out float k1, out float k2);
            if (behind >= 0 && behind != ray.owner) AudioRoomsZoneTally.Add(t.Through, behind, ray.e0 * k0, ray.e1 * k1, ray.e2 * k2);
            return true;
        }

        /// <summary>False if the ray has strayed into another zone without passing a known opening: it counts as gone through the likeliest gap.</summary>
        private bool Stays(AudioRoomsZoneTally t, BakeRay ray, Vector3 to, float k0, float k1, float k2)
        {
            int now = _zoning.ZoneAt((to - ray.dir * Off).ToNumerics());
            if (now < 0 || now == ray.owner) return true;
            t.Strays++;
            int opening = _rects.Largest(ray.owner, now);
            AudioRoomsZoneTally.Add(opening >= 0 ? t.Crossed : t.Through, opening >= 0 ? opening : now, ray.e0 * k0, ray.e1 * k1, ray.e2 * k2);
            return false;
        }

        /// <summary>Tallies a flight of <paramref name="length"/> m: energy times distance, and what the air took; outputs what is left of each band.</summary>
        private static void Fly(AudioRoomsZoneTally t, in BakeRay ray, float length, out float l0, out float l1, out float l2)
        {
            l0 = Flight(t, 0, ray.e0, length);
            l1 = Flight(t, 1, ray.e1, length);
            l2 = Flight(t, 2, ray.e2, length);
        }

        private static float Flight(AudioRoomsZoneTally t, int band, float energy, float length)
        {
            float m = ParelRaycastAudioEngine.AirSabine[band], left = AudioRoomsTracer.AirLeft(band, length);
            t.Flown[band] += energy * (m > 0f ? (1f - left) / m : length);
            t.Absorbed[band] += energy * (1f - left);
            return left;
        }
    }
}
