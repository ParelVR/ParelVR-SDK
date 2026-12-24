using ParelVR.ItemSDK;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Items.Template
{
    /// <summary>
    /// The measurements drawn round every Portal Frame in the Scene view, at the reference size: the floor, the
    /// doorway that must stay clear (dashed), the built-in ring's band for comparison, the outer limit, the depth
    /// limit and where the world's card hangs, each with its size in m and cm. Nothing here is part of the build.
    /// </summary>
    internal static class ParelPortalFrameGuides
    {
        private const string ShowKey = "ParelVR.SDK.PortalFrameGuides";
        private const string MenuPath = "ParelVR/Cosmetics/Show Portal Frame Measurements";

        private static readonly Color Ink = new Color(0.92f, 0.92f, 0.95f, 0.9f);
        private static readonly Color Clear = new Color(1f, 0.42f, 0.32f, 0.95f);
        private static readonly Color Band = new Color(0.55f, 0.6f, 0.68f, 0.85f);
        private static readonly Color Limit = new Color(0.95f, 0.78f, 0.3f, 0.9f);

        public static bool Show
        {
            get => EditorPrefs.GetBool(ShowKey, true);
            set => EditorPrefs.SetBool(ShowKey, value);
        }

        [MenuItem(MenuPath, false, 52)]
        private static void Toggle()
        {
            Show = !Show;
            SceneView.RepaintAll();
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleCheck()
        {
            Menu.SetChecked(MenuPath, Show);
            return true;
        }

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        private static void Draw(ParelPortalFrame frame, GizmoType type)
        {
            if (!Show) return;
            using (new Handles.DrawingScope(frame.transform.localToWorldMatrix))
            {
                Vector3 c = ParelPortalFrameSpec.Centre;
                Floor();
                Handles.color = Clear;
                DashedCircle(c, ParelPortalFrameSpec.ClearRadius);
                Handles.color = Band;
                Handles.DrawWireDisc(c, Vector3.forward, ParelPortalFrameSpec.RingInner);
                Handles.DrawWireDisc(c, Vector3.forward, ParelPortalFrameSpec.RingOuter);
                Handles.color = Limit;
                LimitArc(c);
                DepthLines(c);
                Handles.color = Ink;
                Handles.DrawLine(c + Vector3.left * 0.12f, c + Vector3.right * 0.12f);
                Handles.DrawLine(c + Vector3.down * 0.12f, c + Vector3.up * 0.12f);
                if ((type & GizmoType.Selected) != 0) Labels(frame, c);
            }
        }

        private static void Floor()
        {
            float r = ParelPortalFrameSpec.MaxRadius;
            Handles.color = Ink;
            Handles.DrawLine(new Vector3(-r - 0.4f, 0f, 0f), new Vector3(r + 0.4f, 0f, 0f));
            for (float x = -r; x <= r + 0.001f; x += 0.5f)
                Handles.DrawLine(new Vector3(x, 0f, 0f), new Vector3(x - 0.12f, -0.12f, 0f));
        }

        private static void DashedCircle(Vector3 centre, float radius)
        {
            const int Dashes = 72;
            for (int i = 0; i < Dashes; i += 2)
            {
                float a = i * Mathf.PI * 2f / Dashes, b = (i + 1) * Mathf.PI * 2f / Dashes;
                Handles.DrawLine(centre + Round(a) * radius, centre + Round(b) * radius);
            }
        }

        // The outer limit, cut by the floor (nothing goes below it).
        private static void LimitArc(Vector3 centre)
        {
            float r = ParelPortalFrameSpec.MaxRadius;
            float below = Mathf.Asin(Mathf.Clamp(centre.y / r, -1f, 1f));
            float start = -below, sweep = Mathf.PI + 2f * below;
            Vector3 previous = centre + Round(start) * r;
            for (int i = 1; i <= 96; i++)
            {
                Vector3 next = centre + Round(start + sweep * i / 96f) * r;
                Handles.DrawLine(previous, next);
                previous = next;
            }
        }

        private static void DepthLines(Vector3 centre)
        {
            float d = ParelPortalFrameSpec.MaxHalfDepth, top = centre.y + ParelPortalFrameSpec.MaxRadius;
            foreach (float z in new[] { -d, d })
            {
                Handles.DrawLine(new Vector3(0f, 0f, z), new Vector3(0f, top, z));
                Handles.DrawLine(new Vector3(0f, top, z), new Vector3(0f, top, -z));
            }
        }

        private static void Labels(ParelPortalFrame frame, Vector3 c)
        {
            GUIStyle style = EditorStyles.whiteMiniLabel;
            Handles.Label(c + Vector3.down * ParelPortalFrameSpec.ClearRadius + Vector3.up * 0.15f,
                "Doorway: keep clear  Ø " + ParelPortalFrameSpec.Both(ParelPortalFrameSpec.ClearRadius * 2f), style);
            Handles.Label(c + Round(Mathf.PI * 0.25f) * ParelPortalFrameSpec.RingOuter,
                "Built-in ring  " + ParelPortalFrameSpec.Both(ParelPortalFrameSpec.RingInner) + " to " + ParelPortalFrameSpec.Both(ParelPortalFrameSpec.RingOuter) + " from the middle", style);
            Handles.Label(c + Round(Mathf.PI * 0.75f) * ParelPortalFrameSpec.MaxRadius,
                "Outer limit  " + ParelPortalFrameSpec.Both(ParelPortalFrameSpec.MaxRadius) + " from the middle", style);
            Handles.Label(c + Vector3.right * 0.15f, "Middle of the opening, " + ParelPortalFrameSpec.Both(c.y) + " above the floor", style);
            Handles.Label(new Vector3(0f, c.y + ParelPortalFrameSpec.MaxRadius + 0.2f, ParelPortalFrameSpec.MaxHalfDepth),
                "Depth  ±" + ParelPortalFrameSpec.Both(ParelPortalFrameSpec.MaxHalfDepth), style);
            Vector3 sign = frame.signAnchor != null ? frame.transform.InverseTransformPoint(frame.signAnchor.position) : new Vector3(0f, ParelPortalFrameSpec.SignHeight, 0f);
            Handles.Label(sign, "World card hangs here", style);
            Handles.Label(new Vector3(ParelPortalFrameSpec.MaxRadius, -0.2f, 0f), "Floor (origin under the middle)", style);
        }

        private static Vector3 Round(float angle) => new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
    }
}
