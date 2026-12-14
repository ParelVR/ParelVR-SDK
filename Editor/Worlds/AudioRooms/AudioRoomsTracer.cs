using System.Collections.Generic;
using System.Threading.Tasks;
using ParelVR.WorldSDK;
using Unity.Collections;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// What a pass does with the rays: tallies along each stretch and at each surface; false ends the ray. Rays of
    /// different owners are handled on different threads at once, so a pass keeps its tallies per owner.
    /// </summary>
    internal abstract class AudioRoomsTraceListener
    {
        /// <summary>A stretch from the ray's start to <paramref name="to"/>, before the air takes its share.</summary>
        internal abstract bool Segment(ref BakeRay ray, Vector3 to, float length, bool hit);

        /// <summary>The ray meets a surface; after this it loses the material's absorption and bounces.</summary>
        internal abstract bool Hit(ref BakeRay ray, RaycastHit hit, Vector3 normal, ParelAcoustic material);
    }

    /// <summary>
    /// Bounces sound rays through the bake's physics world in parallel batches: air and surface absorption per band,
    /// mostly mirror-like reflections with some scattering, until the ray fades, runs out of length, passes the open edge
    /// (<see cref="AudioRoomsGeometry.Open"/>) or a pass stops it.
    /// Rays must be sorted by owner.
    /// </summary>
    internal sealed class AudioRoomsTracer
    {
        private const float Faded = 1e-4f;
        private const float Lift = 0.001f;

        private readonly AudioRoomsGeometry _g;
        internal readonly ParelAudioRoomsSettings.Rays Rays;

        internal AudioRoomsTracer(AudioRoomsGeometry g, ParelAudioRoomsSettings.Rays rays) => (_g, Rays) = (g, rays);

        /// <summary>How much of a band's energy is left after <paramref name="metres"/> of air.</summary>
        internal static float AirLeft(int band, float metres) => Mathf.Exp(-ParelRaycastAudioEngine.AirSabine[band] * metres);

        internal void Run(BakeRay[] rays, AudioRoomsTraceListener listener)
        {
            var alive = new int[rays.Length];
            var results = new RaycastHit[rays.Length];
            var groups = new List<int>();
            using var commands = new NativeArray<RaycastCommand>(rays.Length, Allocator.TempJob);
            using var hits = new NativeArray<RaycastHit>(rays.Length, Allocator.TempJob);
            while (true)
            {
                int n = Gather(rays, alive, commands);
                if (n == 0) return;
                RaycastCommand.ScheduleBatch(commands.GetSubArray(0, n), hits.GetSubArray(0, n), 128, 1).Complete();
                NativeArray<RaycastHit>.Copy(hits, results, n);
                Group(rays, alive, n, groups);
                Parallel.For(0, groups.Count - 1, g =>
                {
                    for (int i = groups[g]; i < groups[g + 1]; i++) Step(ref rays[alive[i]], results[i], listener);
                });
            }
        }

        private static void Group(BakeRay[] rays, int[] alive, int n, List<int> starts)
        {
            starts.Clear();
            for (int i = 0; i < n; i++)
                if (i == 0 || rays[alive[i]].owner != rays[alive[i - 1]].owner) starts.Add(i);
            starts.Add(n);
        }

        private int Gather(BakeRay[] rays, int[] alive, NativeArray<RaycastCommand> commands)
        {
            int n = 0;
            for (int r = 0; r < rays.Length; r++)
            {
                if (!rays[r].alive) continue;
                alive[n] = r;
                float reach = Mathf.Min(Rays.longestPath - rays[r].travelled, _g.ToOpenEdge(rays[r].from, rays[r].dir));
                commands[n++] = new RaycastCommand(_g.Physics, rays[r].from, rays[r].dir, AudioRoomsGeometry.Query, reach);
            }

            return n;
        }

        private void Step(ref BakeRay ray, RaycastHit hit, AudioRoomsTraceListener listener)
        {
            bool struck = !AudioRoomsColliderId.Of(hit).IsNone;
            float length = struck ? hit.distance : Rays.longestPath - ray.travelled;
            Vector3 to = ray.from + ray.dir * length;
            bool more = listener.Segment(ref ray, to, length, struck);
            ray.Scale(AirLeft(0, length), AirLeft(1, length), AirLeft(2, length));
            ray.travelled += length;
            if (!more || !struck)
            {
                ray.alive = false;
                return;
            }

            Vector3 normal = Vector3.Dot(hit.normal, ray.dir) > 0f ? -hit.normal : hit.normal;
            ParelAcoustic m = _g.Materials[_g.MaterialOf(AudioRoomsColliderId.Of(hit))];
            more = listener.Hit(ref ray, hit, normal, m);
            ray.Scale(1f - m.aL, 1f - m.aM, 1f - m.aH);
            ray.bounces++;
            ray.from = hit.point + normal * Lift;
            ray.dir = Reflect(ref ray, normal, Rays.scattering);
            ray.alive = more && ray.bounces < Rays.mostBounces && ray.travelled < Rays.longestPath && Mathf.Max(ray.e0, Mathf.Max(ray.e1, ray.e2)) > Faded;
        }

        private static Vector3 Reflect(ref BakeRay ray, Vector3 normal, float scattering)
        {
            if (ray.NextRandom() >= scattering) return Vector3.Reflect(ray.dir, normal);
            Vector3 diffuse = normal + ray.RandomDirection();
            return diffuse.sqrMagnitude > 1e-6f ? diffuse.normalized : normal;
        }
    }
}
