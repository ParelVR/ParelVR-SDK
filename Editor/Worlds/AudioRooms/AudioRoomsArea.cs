using System.Collections.Generic;
using ParelVR.WorldSDK;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Where to look for rooms in a scene, which layers block sound there, and where sound is sure to be.</summary>
    internal static class AudioRoomsArea
    {
        private const float WholeWorldReach = 150f;

        internal static int Mask(List<ParelRaycastAudio> owners)
        {
            int mask = 0;
            foreach (ParelRaycastAudio o in owners) mask |= o.occluders.value;
            mask &= ParelRaycastAudio.DefaultOccluderMask;
            return mask != 0 ? mask : ParelRaycastAudio.DefaultOccluderMask;
        }

        internal static Bounds Of(Scene scene, List<ParelRaycastAudio> owners, List<ParelAudioRoom> rooms)
        {
            bool any = false;
            var area = new Bounds();
            foreach (ParelRaycastAudio o in owners) Grow(ref area, ref any, AreaOf(scene, o));
            foreach (ParelAudioRoom r in rooms) Grow(ref area, ref any, r.WorldBounds);
            return area;
        }

        private static void Grow(ref Bounds area, ref bool any, Bounds b)
        {
            if (any) area.Encapsulate(b);
            else area = b;
            any = true;
        }

        private static Bounds AreaOf(Scene scene, ParelRaycastAudio owner)
        {
            if (!(owner is ParelRaycastAudioZone zone)) return WorldAround(scene, owner.transform.position);
            switch (zone.shape)
            {
                case ParelRaycastAudioZone.ZoneShape.Sphere:
                    Vector3 sc = zone.transform.lossyScale;
                    float r = zone.radius * Mathf.Max(Mathf.Abs(sc.x), Mathf.Max(Mathf.Abs(sc.y), Mathf.Abs(sc.z)));
                    return new Bounds(zone.transform.TransformPoint(zone.center), Vector3.one * (2f * r));
                case ParelRaycastAudioZone.ZoneShape.Colliders:
                    return CollidersBounds(zone.GetComponentsInChildren<Collider>(), zone.transform.position);
                default:
                    return ParelAudioRoom.BoxBounds(zone.transform, zone.center, zone.size);
            }
        }

        private static Bounds WorldAround(Scene scene, Vector3 p)
        {
            var reach = new Bounds(p, Vector3.one * (2f * WholeWorldReach));
            var all = new List<Collider>();
            foreach (Collider c in AudioRoomsBaker.InScene<Collider>(scene))
                if (!c.isTrigger && reach.Intersects(c.bounds)) all.Add(c);
            Bounds b = CollidersBounds(all.ToArray(), p);
            b.SetMinMax(Vector3.Max(b.min, reach.min), Vector3.Min(b.max, reach.max));
            return b;
        }

        private static Bounds CollidersBounds(Collider[] colliders, Vector3 fallback)
        {
            var b = new Bounds(fallback, Vector3.one);
            foreach (Collider c in colliders) b.Encapsulate(c.bounds);
            return b;
        }

        /// <summary>Points that must end up in a zone: every sound in the area and the middle of every Room box.</summary>
        internal static List<System.Numerics.Vector3> Seeds(Scene scene, Bounds area, List<ParelAudioRoom> rooms)
        {
            var seeds = new List<System.Numerics.Vector3>();
            foreach (AudioSource s in AudioRoomsBaker.InScene<AudioSource>(scene))
                if (area.Contains(s.transform.position)) seeds.Add(s.transform.position.ToNumerics());
            foreach (ParelAudioRoom r in rooms) seeds.Add(r.WorldBounds.center.ToNumerics());
            return seeds;
        }
    }
}
