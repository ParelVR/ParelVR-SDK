using System;
using ParelVR.WorldSDK;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// First simulation pass: a burst of sound from each anchor probe, and how loud its echoes are at every probe. Only
    /// sound that has bounced twice counts, so the levels say which space a probe shares with each anchor, not how near
    /// it is: the same all over one room, a step down past each opening. A listening sphere cut by a wall hears in
    /// proportion to the air in it, so its level is divided by that share. Only covered probes listen: out under the sky
    /// levels are too faint and patchy to compare.
    /// </summary>
    internal sealed class AudioRoomsProfilePass : AudioRoomsTraceListener
    {

        private const int AirSamples = 6;
        private const float MinAir = 0.05f;

        private readonly AudioRoomsReceivers _receivers;
        private readonly float[,] _heard;
        private readonly ParelAudioRoomsSettings.Rays _rays;

        private AudioRoomsProfilePass(AudioRoomsReceivers receivers, int probes, int anchors, ParelAudioRoomsSettings.Rays rays)
        {
            _receivers = receivers;
            _heard = new float[probes, anchors];
            _rays = rays;
        }

        /// <summary>The echo level in dB at each listening probe (first index, in the order given) from each anchor probe (second).</summary>
        internal static float[,] Run(AudioRoomsTracer tracer, RoomSpace space, int[] listening, int[] anchors, float spacing)
        {
            float radius = spacing * 0.5f;
            Vector3[] probes = Array.ConvertAll(listening, p => space.Probes[p].ToUnity());
            var pass = new AudioRoomsProfilePass(new AudioRoomsReceivers(probes, radius), probes.Length, anchors.Length, tracer.Rays);
            int per = tracer.Rays.raysPerAnchor;
            var rays = new BakeRay[anchors.Length * per];
            for (int i = 0; i < rays.Length; i++) rays[i] = BakeRay.Start(space.Probes[anchors[i / per]].ToUnity(), i / per, i);
            tracer.Run(rays, pass);
            return pass.ToDb(AirShares(space, listening, radius));
        }

        /// <summary>The share of each listening probe's sphere that is open air, from a lattice of points in it.</summary>
        private static float[] AirShares(RoomSpace space, int[] listening, float radius)
        {
            var share = new float[listening.Length];
            System.Threading.Tasks.Parallel.For(0, share.Length, p =>
            {
                int inside = 0, air = 0;
                for (int i = 0; i < AirSamples * AirSamples * AirSamples; i++)
                {
                    var offset = new System.Numerics.Vector3(i % AirSamples, i / AirSamples % AirSamples, i / (AirSamples * AirSamples));
                    offset = ((offset + new System.Numerics.Vector3(0.5f)) / AirSamples * 2f - System.Numerics.Vector3.One) * radius;
                    if (offset.Length() > radius) continue;
                    inside++;
                    int leaf = space.Tree.LeafAt(space.Probes[listening[p]] + offset);
                    if (leaf >= 0 && !space.Tree.Solid[leaf] && space.Kept[leaf]) air++;
                }

                share[p] = Mathf.Max(MinAir, (float)air / Mathf.Max(1, inside));
            });
            return share;
        }

        internal override bool Segment(ref BakeRay ray, Vector3 to, float length, bool hit)
        {
            if (ray.bounces < _rays.fromBounce) return true;
            Span<int> probes = stackalloc int[AudioRoomsReceivers.MaxPerStretch];
            Span<float> lengths = stackalloc float[AudioRoomsReceivers.MaxPerStretch];
            int n = _receivers.Pass(ray.from, to, probes, lengths);
            for (int i = 0; i < n; i++) _heard[probes[i], ray.owner] += ray.e1 * lengths[i];
            return true;
        }

        internal override bool Hit(ref BakeRay ray, RaycastHit hit, Vector3 normal, ParelAcoustic material) => true;

        private float[,] ToDb(float[] air)
        {
            int probes = _heard.GetLength(0), anchors = _heard.GetLength(1);
            var db = new float[probes, anchors];
            System.Threading.Tasks.Parallel.For(0, anchors, a =>
            {
                float loudest = 1e-12f;
                for (int p = 0; p < probes; p++) loudest = Mathf.Max(loudest, _heard[p, a] / air[p]);
                float silence = loudest * Mathf.Pow(10f, -_rays.rangeDb / 10f);
                for (int p = 0; p < probes; p++) db[p, a] = 10f * Mathf.Log10(Mathf.Max(_heard[p, a] / air[p], silence));
            });
            return db;
        }
    }
}
