using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.SDK.Items.Template
{
    /// <summary>
    /// Rings made by turning a cross-section round the opening's middle: the starter frame's parts. The section is a
    /// closed outline of (distance from the middle, depth) points, wound clockwise as seen with the middle to the left.
    /// Every edge of the section gets its own vertices, so its corners stay sharp.
    /// </summary>
    internal static class ParelLatheMesh
    {
        public static Mesh Ring(string name, IList<Vector2> section, Vector3 centre, int segments)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            float perimeter = 0f;
            for (int e = 0; e < section.Count; e++) perimeter += Vector2.Distance(section[e], section[(e + 1) % section.Count]);

            float along = 0f;
            for (int e = 0; e < section.Count; e++)
            {
                Vector2 a = section[e], b = section[(e + 1) % section.Count];
                Vector2 dir = (b - a).normalized;
                // Outward in the section's plane (radius, depth) for a clockwise outline.
                var outward = new Vector2(-dir.y, dir.x);
                float v0 = along / perimeter;
                along += Vector2.Distance(a, b);
                float v1 = along / perimeter;
                int start = vertices.Count;
                for (int s = 0; s <= segments; s++)
                {
                    float angle = s * Mathf.PI * 2f / segments;
                    var round = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    vertices.Add(centre + round * a.x + Vector3.forward * a.y);
                    vertices.Add(centre + round * b.x + Vector3.forward * b.y);
                    Vector3 normal = (round * outward.x + Vector3.forward * outward.y).normalized;
                    normals.Add(normal);
                    normals.Add(normal);
                    uvs.Add(new Vector2((float)s / segments, v0));
                    uvs.Add(new Vector2((float)s / segments, v1));
                }
                for (int s = 0; s < segments; s++)
                {
                    int i = start + s * 2;
                    triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
                    triangles.Add(i + 1); triangles.Add(i + 3); triangles.Add(i + 2);
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        /// <summary>A box section from <paramref name="inner"/> to <paramref name="outer"/>, <paramref name="halfDepth"/> each way, corners cut by <paramref name="chamfer"/>.</summary>
        public static Vector2[] Chamfered(float inner, float outer, float halfDepth, float chamfer) => new[]
        {
            new Vector2(inner, -halfDepth + chamfer), new Vector2(inner, halfDepth - chamfer),
            new Vector2(inner + chamfer, halfDepth), new Vector2(outer - chamfer, halfDepth),
            new Vector2(outer, halfDepth - chamfer), new Vector2(outer, -halfDepth + chamfer),
            new Vector2(outer - chamfer, -halfDepth), new Vector2(inner + chamfer, -halfDepth),
        };
    }
}
