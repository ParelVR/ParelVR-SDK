using System.Globalization;
using System.IO;
using System.Text;
using ParelVR.ItemSDK;
using UnityEditor;
using UnityEngine;
using Spec = ParelVR.ItemSDK.ParelPortalFrameSpec;

namespace ParelVR.SDK.Items.Template
{
    /// <summary>
    /// The portal frame template as an OBJ for modelling programs (Blender, Maya, 3ds Max): the floor, a 1.75 m
    /// player, the built-in ring, the doorway to keep clear and the outer limit, each its own object, in metres, at
    /// the reference size. Model the frame round them, delete them, and export your frame with the origin unchanged.
    /// </summary>
    public static class ParelFrameObjExport
    {
        [MenuItem("ParelVR/Cosmetics/Export Portal Frame Template (OBJ)...", false, 53)]
        public static void Export()
        {
            string path = EditorUtility.SaveFilePanel("Export Portal Frame Template", "", "ParelVR Portal Frame Template.obj", "obj");
            if (string.IsNullOrEmpty(path)) return;
            File.WriteAllText(path, Build());
            EditorUtility.RevealInFinder(path);
        }

        public static string Build()
        {
            var obj = new StringBuilder();
            obj.AppendLine("# ParelVR portal frame template, reference size. Units: metres. Y up; players walk through along Z.");
            obj.AppendLine("# Opening diameter " + Spec.Both(Spec.OpeningRadius * 2f) + ", middle " + Spec.Both(Spec.CentreHeight) + " above the floor.");
            int offset = 1;
            Vector3 c = Spec.Centre;
            Add(obj, ref offset, "Floor_origin_under_the_middle", Box(new Vector3(0f, -0.005f, 0f), new Vector3(Spec.MaxRadius * 2f + 0.6f, 0.01f, 1.2f)));
            Add(obj, ref offset, "Player_1.75m", Box(new Vector3(0f, Spec.ReferencePlayerHeight * 0.5f, 0f), new Vector3(0.45f, Spec.ReferencePlayerHeight, 0.25f)));
            Add(obj, ref offset, "Reference_built_in_ring", ParelLatheMesh.Ring("ring", ParelLatheMesh.Chamfered(Spec.RingInner, Spec.RingOuter, 0.12f, 0.03f), c, 64));
            Add(obj, ref offset, "Keep_clear_doorway_1.71m", ParelLatheMesh.Ring("clear", ParelLatheMesh.Chamfered(Spec.ClearRadius - 0.01f, Spec.ClearRadius, 0.005f, 0.002f), c, 96));
            Add(obj, ref offset, "Outer_limit_2.80m", ParelLatheMesh.Ring("limit", ParelLatheMesh.Chamfered(Spec.MaxRadius - 0.01f, Spec.MaxRadius, 0.005f, 0.002f), c, 96));
            return obj.ToString();
        }

        private static Mesh Box(Vector3 centre, Vector3 size)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh source = cube.GetComponent<MeshFilter>().sharedMesh;
            var mesh = new Mesh();
            Vector3[] vertices = source.vertices;
            for (int i = 0; i < vertices.Length; i++) vertices[i] = centre + Vector3.Scale(vertices[i], size);
            mesh.vertices = vertices;
            mesh.triangles = source.triangles;
            Object.DestroyImmediate(cube);
            return mesh;
        }

        // OBJ is right-handed: x is mirrored and the winding turned, so the file lands the right way round in every program.
        private static void Add(StringBuilder obj, ref int offset, string name, Mesh mesh)
        {
            obj.Append("o ").AppendLine(name);
            foreach (Vector3 v in mesh.vertices)
                obj.Append("v ").Append(F(-v.x)).Append(' ').Append(F(v.y)).Append(' ').Append(F(v.z)).AppendLine();
            int[] t = mesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
                obj.Append("f ").Append(t[i] + offset).Append(' ').Append(t[i + 2] + offset).Append(' ').Append(t[i + 1] + offset).AppendLine();
            offset += mesh.vertexCount;
            Object.DestroyImmediate(mesh);
        }

        private static string F(float value) => value.ToString("0.#####", CultureInfo.InvariantCulture);
    }
}
