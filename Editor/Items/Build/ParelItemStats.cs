using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.SDK.Items.Build
{
    /// <summary>What an item costs to draw: triangles, material slots, and the space it fills (in its own root's space).</summary>
    public sealed class ParelItemStats
    {
        public int Triangles;
        public int MaterialSlots;
        public int Lights;
        public int ParticleSystems;
        public Bounds LocalBounds;
        public bool HasRenderers;

        public static ParelItemStats Measure(GameObject root)
        {
            var stats = new ParelItemStats();
            if (root == null) return stats;
            Matrix4x4 toRoot = root.transform.worldToLocalMatrix;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                Mesh mesh = MeshOf(r);
                if (mesh != null) stats.Triangles += CountTriangles(mesh);
                stats.MaterialSlots += r.sharedMaterials.Length;
                Encapsulate(stats, toRoot, r.bounds);
            }
            stats.Lights = root.GetComponentsInChildren<Light>(true).Length;
            stats.ParticleSystems = root.GetComponentsInChildren<ParticleSystem>(true).Length;
            return stats;
        }

        private static Mesh MeshOf(Renderer r)
        {
            if (r is SkinnedMeshRenderer skinned) return skinned.sharedMesh;
            return r.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
        }

        private static int CountTriangles(Mesh mesh)
        {
            long count = 0;
            for (int i = 0; i < mesh.subMeshCount; i++) count += mesh.GetIndexCount(i) / 3;
            return (int)count;
        }

        // A renderer's world bounds, corner by corner into the root's space (the root may be anywhere in the scene).
        private static void Encapsulate(ParelItemStats stats, Matrix4x4 toRoot, Bounds world)
        {
            Vector3 min = world.min, max = world.max;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z);
                Vector3 local = toRoot.MultiplyPoint3x4(corner);
                if (!stats.HasRenderers)
                {
                    stats.LocalBounds = new Bounds(local, Vector3.zero);
                    stats.HasRenderers = true;
                }
                else stats.LocalBounds.Encapsulate(local);
            }
        }
    }
}
