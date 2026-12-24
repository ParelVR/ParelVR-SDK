using System.Collections.Generic;
using ParelVR.ItemSDK;
using ParelVR.SDK.Items.Build;
using UnityEngine;

namespace ParelVR.SDK.Items.Validation
{
    /// <summary>
    /// A portal frame's rules: it keeps out of the doorway, stays inside its space round the opening, rests on the
    /// floor, and fits the triangle budget. Measured vertex by vertex at the reference size.
    /// </summary>
    internal static class ParelFrameChecks
    {
        // Modelling slack (m): a vertex this close to a line is on it.
        private const float Slack = 0.01f;

        private struct Reach
        {
            public int InDoorway, OutsideRadius, TooDeep, BelowFloor;
            public Object FirstInDoorway;
            public float Outermost, Deepest, Lowest;
        }

        public static void Run(ParelPortalFrame frame, ParelItemStats stats, List<ParelItemCheck> checks)
        {
            if (stats.Triangles > ParelPortalFrameSpec.MaxTrianglesPc)
                checks.Add(new ParelItemCheck(true, $"{stats.Triangles:N0} triangles; a portal frame may have {ParelPortalFrameSpec.MaxTrianglesPc:N0}.", frame));
            else if (stats.Triangles > ParelPortalFrameSpec.MaxTrianglesQuest)
                checks.Add(new ParelItemCheck(false, $"{stats.Triangles:N0} triangles: fine on PC; Quest players get a lighter look above {ParelPortalFrameSpec.MaxTrianglesQuest:N0}.", frame));

            Reach reach = Measure(frame.transform);
            if (reach.InDoorway > 0)
                checks.Add(new ParelItemCheck(true, $"{reach.InDoorway:N0} vertices are inside the doorway (closer than {ParelItemChecks.Both(ParelPortalFrameSpec.ClearRadius)} to the middle). Players walk and look through it: keep the frame outside the dashed circle of the template.", reach.FirstInDoorway));
            if (reach.OutsideRadius > 0)
                checks.Add(new ParelItemCheck(true, $"The frame reaches {ParelItemChecks.Both(reach.Outermost)} from the middle; it may reach {ParelItemChecks.Both(ParelPortalFrameSpec.MaxRadius)}.", frame));
            if (reach.TooDeep > 0)
                checks.Add(new ParelItemCheck(true, $"The frame is {ParelItemChecks.Both(reach.Deepest)} in front of or behind the opening; it may be {ParelItemChecks.Both(ParelPortalFrameSpec.MaxHalfDepth)}.", frame));
            if (reach.BelowFloor > 0)
                checks.Add(new ParelItemCheck(true, $"The frame goes {ParelItemChecks.Both(-reach.Lowest)} below the floor; it may sink {ParelItemChecks.Both(ParelPortalFrameSpec.MaxSink)}. The origin is on the floor under the middle of the opening.", frame));

            Parts(frame, checks);
        }

        private static void Parts(ParelPortalFrame frame, List<ParelItemCheck> checks)
        {
            Transform root = frame.transform;
            foreach (Transform part in frame.spinParts)
            {
                if (part == null) continue;
                if (part == root) checks.Add(new ParelItemCheck(true, "The frame itself is in Spin Parts: list the parts that turn, under it.", frame));
                else if (!part.IsChildOf(root)) checks.Add(new ParelItemCheck(true, $"Spin part '{part.name}' isn't part of the frame.", frame));
            }
            foreach (Renderer r in frame.glowRenderers)
                if (r != null && !r.transform.IsChildOf(root)) checks.Add(new ParelItemCheck(true, $"Glow renderer '{r.name}' isn't part of the frame.", frame));
            if (frame.signAnchor != null && !frame.signAnchor.IsChildOf(root))
                checks.Add(new ParelItemCheck(true, "The Sign Anchor isn't part of the frame.", frame));
            if (frame.glowRenderers.Length == 0)
                checks.Add(new ParelItemCheck(false, "No Glow Renderers: the frame won't light up as the portal opens. Optional, but it is how players see a portal is ready.", frame));
        }

        private static Reach Measure(Transform root)
        {
            var reach = new Reach { Lowest = float.MaxValue };
            Matrix4x4 toRoot = root.worldToLocalMatrix;
            Vector3 centre = ParelPortalFrameSpec.Centre;
            var vertices = new List<Vector3>();
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                Mesh mesh = r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null;
                if (mesh == null) continue;
                vertices.Clear();
                mesh.GetVertices(vertices);
                Matrix4x4 m = toRoot * r.transform.localToWorldMatrix;
                foreach (Vector3 v in vertices)
                {
                    Vector3 p = m.MultiplyPoint3x4(v);
                    Vector2 fromCentre = new Vector2(p.x - centre.x, p.y - centre.y);
                    float d = fromCentre.magnitude;
                    float depth = Mathf.Abs(p.z);
                    if (d < ParelPortalFrameSpec.ClearRadius - Slack && depth < ParelPortalFrameSpec.MaxHalfDepth)
                    {
                        reach.InDoorway++;
                        if (reach.FirstInDoorway == null) reach.FirstInDoorway = r;
                    }
                    if (d > ParelPortalFrameSpec.MaxRadius + Slack) { reach.OutsideRadius++; reach.Outermost = Mathf.Max(reach.Outermost, d); }
                    if (depth > ParelPortalFrameSpec.MaxHalfDepth + Slack) { reach.TooDeep++; reach.Deepest = Mathf.Max(reach.Deepest, depth); }
                    if (p.y < -ParelPortalFrameSpec.MaxSink - Slack) reach.BelowFloor++;
                    reach.Lowest = Mathf.Min(reach.Lowest, p.y);
                }
            }
            return reach;
        }
    }
}
