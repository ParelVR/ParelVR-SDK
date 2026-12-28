using System.Linq;
using ParelVR.AvatarSDK;
using PVR.Avatar;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>The rotation limits preview's readout: the picked bone's bend, side and twist against its limits, the bones a limit holds, and the hands.</summary>
    internal static class ParelLimitsPreviewText
    {
        private static readonly GUIContent BendLabel = new GUIContent("Bend", "Toward the front (toes up for feet).");
        private static readonly GUIContent SideLabel = new GUIContent("Side", "Away from the body for arms and legs (up for arms), to the left for the spine and head.");
        private static readonly GUIContent TwistLabel = new GUIContent("Twist", "About the bone.");
        private static readonly GUIContent HeldLabel = new GUIContent("Held by a limit");

        public static void Status(ParelLimitsPoser poser, int joint)
        {
            PVRBoneLimitSet limits = poser.Limits;
            EditorGUILayout.Space();
            if (limits != null && joint < limits.Count)
            {
                ParelAvatarLimits.BoneLimit limit = limits.Limit(joint);
                Vector3 asked = limits.Angles(joint), now = limits.Frame(joint).Angles();
                Line(BendLabel, Axis(asked.x, now.x, limit.limitBend, limit.bend));
                Line(SideLabel, Axis(asked.y, now.y, limit.limitSide, limit.side));
                Line(TwistLabel, Axis(asked.z, now.z, limit.limitTwist, limit.twist));
                Line(HeldLabel, Held(limits));
            }
            if (poser.GestureShaped) EditorGUILayout.HelpBox("The Hands section's own shape makes this gesture, so the finger ranges don't change it.", MessageType.None);
        }

        public static string Name(HumanBodyBones bone) => ObjectNames.NicifyVariableName(bone.ToString());

        private static string Axis(float asked, float now, bool limited, Vector2 range)
        {
            string turn = $"{now:0}°";
            if (!limited) return turn + ", free";
            if (Mathf.Abs(asked - now) >= 0.5f) turn += $" (asked {asked:0}°)";
            return $"{turn}, may turn {range.x:0}° to {range.y:0}°";
        }

        private static string Held(PVRBoneLimitSet limits)
        {
            string held = string.Join(", ", Enumerable.Range(0, limits.Count).Where(limits.AtLimit).Select(i => Name(limits.Frame(i).Human)));
            return held.Length > 0 ? held : "None";
        }

        private static void Line(GUIContent label, string text) => EditorGUILayout.LabelField(label, new GUIContent(text), EditorStyles.wordWrappedLabel);
    }
}
