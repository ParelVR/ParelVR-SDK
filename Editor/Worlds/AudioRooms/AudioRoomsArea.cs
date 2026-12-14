using System.Collections.Generic;
using ParelVR.WorldSDK;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Which layers block sound, where players start, where to look for floors, and the area the bake covers.</summary>
    internal static class AudioRoomsArea
    {

        internal static int Mask(List<ParelRaycastAudio> owners)
        {
            int mask = 0;
            foreach (ParelRaycastAudio o in owners) mask |= o.occluders.value;
            mask &= ParelRaycastAudio.DefaultOccluderMask;
            return mask != 0 ? mask : ParelRaycastAudio.DefaultOccluderMask;
        }

        /// <summary>Where players arrive: spawn points and both ends of local portals.</summary>
        internal static List<Vector3> Starts(Scene scene)
        {
            var starts = new List<Vector3>();
            foreach (ParelVRSpawnPoint s in AudioRoomsBaker.InScene<ParelVRSpawnPoint>(scene))
                if (s.isActiveAndEnabled && s.EnabledForRuntime) starts.Add(s.transform.position);
            foreach (ParelVRLocalPortalEnd p in AudioRoomsBaker.InScene<ParelVRLocalPortalEnd>(scene)) starts.Add(p.transform.position);
            return starts;
        }

        /// <summary>
        /// Where to look for floors: round everything but wide flat ground, the starts, the Room boxes and the 3D Audio
        /// areas, searchReach further out, within the world.
        /// </summary>
        internal static Bounds ScanRegion(AudioRoomsGeometry g, List<Vector3> starts, List<ParelRaycastAudio> owners, List<ParelAudioRoom> rooms, float searchReach)
        {
            bool any = g.AnyBuilt;
            Bounds region = g.AnyBuilt ? g.Built : g.World;
            foreach (Vector3 p in starts) Grow(ref region, ref any, new Bounds(p, Vector3.one));
            foreach (ParelAudioRoom r in rooms) Grow(ref region, ref any, r.WorldBounds);
            foreach (ParelRaycastAudio o in owners)
                if (o is ParelRaycastAudioZone zone) Grow(ref region, ref any, ZoneBounds(zone));
            region.Expand(new Vector3(2f * searchReach, 0f, 2f * searchReach));
            Vector3 min = Vector3.Max(region.min, g.World.min), max = Vector3.Min(region.max, g.World.max);
            region.SetMinMax(new Vector3(min.x, g.World.min.y, min.z), new Vector3(Mathf.Max(min.x, max.x), g.World.max.y, Mathf.Max(min.z, max.z)));
            return region;
        }

        /// <summary>The playable floors and the air over them, and every Room box; the 3D Audio areas when no floor is playable.</summary>
        internal static Bounds Of(AudioRoomsFloors floors, List<ParelRaycastAudio> owners, List<ParelAudioRoom> rooms)
        {
            bool any = floors.PlayableBounds(out Bounds area);
            foreach (ParelAudioRoom r in rooms) Grow(ref area, ref any, r.WorldBounds);
            if (any) return area;
            foreach (ParelRaycastAudio o in owners)
                if (o is ParelRaycastAudioZone zone) Grow(ref area, ref any, ZoneBounds(zone));
            return area;
        }

        private static void Grow(ref Bounds area, ref bool any, Bounds b)
        {
            if (any) area.Encapsulate(b);
            else area = b;
            any = true;
        }

        private static Bounds ZoneBounds(ParelRaycastAudioZone zone)
        {
            switch (zone.shape)
            {
                case ParelRaycastAudioZone.ZoneShape.Sphere:
                    Vector3 sc = zone.transform.lossyScale;
                    float r = zone.radius * Mathf.Max(Mathf.Abs(sc.x), Mathf.Max(Mathf.Abs(sc.y), Mathf.Abs(sc.z)));
                    return new Bounds(zone.transform.TransformPoint(zone.center), Vector3.one * (2f * r));
                case ParelRaycastAudioZone.ZoneShape.Colliders:
                    var b = new Bounds(zone.transform.position, Vector3.one);
                    foreach (Collider c in zone.GetComponentsInChildren<Collider>()) b.Encapsulate(c.bounds);
                    return b;
                default:
                    return ParelAudioRoom.BoxBounds(zone.transform, zone.center, zone.size);
            }
        }
    }
}
