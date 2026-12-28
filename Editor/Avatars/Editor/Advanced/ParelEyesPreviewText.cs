using ParelVR.AvatarSDK;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>The eyes preview's readout: the target, what Eye Look or the tracker does, where the eyes land, and blinking.</summary>
    internal static class ParelEyesPreviewText
    {
        public static void Status(ParelPreviewEyes eyes, Vector3 target, bool tracked, float now)
        {
            ParelAvatarEyes section = eyes.Section;
            Vector3 toTarget = target - eyes.EyesMiddle;
            EditorGUILayout.Space();
            Line("Target", $"{toTarget.magnitude:0.##} m away, {Vector3.Angle(eyes.Facing * Vector3.forward, toTarget):0}° off centre");
            if (!eyes.MovesEyes) Line("Eyes", "No eye bones the game turns: set the humanoid eyes, or Eye Look's eyes in the Avatar Descriptor.");
            else if (tracked) Line("Tracker", $"Aims the eyes {Turn(eyes.TrackedGaze)}, within {section.TrackedSideways:0}° sideways and {section.TrackedUpDown:0}° up and down");
            else Line("Eye Look", EyeLook(eyes, section, target, now));
            if (tracked || eyes.LookingAtTarget) Landing(eyes, target);
            Line("Blink shapes", BlinkShapes(eyes, section, tracked, now));
            if (eyes.LidBones) Line("Eyelid bones", LidBones(eyes, section, tracked, now));
        }

        private static string EyeLook(ParelPreviewEyes eyes, ParelAvatarEyes section, Vector3 target, float now)
        {
            if (!eyes.UsesEyeLook) return "Off: the game's own wander moves these eyes, which the preview doesn't show. Eye tracker aims them.";
            string next = $"next look in {eyes.NextLookIn(now):0.0} s";
            if (eyes.LookingAtTarget) return $"Looking at the target, {next}";
            if (eyes.InReach(target)) return $"Looking around, {next}; each look picks the target {eyes.FaceChance * 100f:0}% of the time";
            if (section.FaceDistance <= 0f) return "Looking around; looking at faces is off (Notice faces within is 0 m)";
            Vector3 fromHead = target - eyes.Head.position;
            return fromHead.magnitude >= section.FaceDistance
                ? $"Looking around; the target is more than {section.FaceDistance:0.#} m from the head"
                : $"Looking around; the target is more than {section.FaceAngle:0}° off centre";
        }

        private static void Landing(ParelPreviewEyes eyes, Vector3 target)
        {
            bool left = eyes.Gaze(0, out Vector3 leftFrom, out Vector3 leftLook), right = eyes.Gaze(1, out Vector3 rightFrom, out Vector3 rightLook);
            float leftOff = left ? Vector3.Angle(leftLook, target - leftFrom) : 0f, rightOff = right ? Vector3.Angle(rightLook, target - rightFrom) : 0f;
            if (left && right) Line("Eyes land", $"{leftOff:0.0}° and {rightOff:0.0}° from the target");
            else if (left || right) Line("Eye lands", $"{(left ? leftOff : rightOff):0.0}° from the target");
        }

        private static string BlinkShapes(ParelPreviewEyes eyes, ParelAvatarEyes section, bool tracked, float now)
        {
            string shape = eyes.BlinkShape;
            if (shape == null) return "None on this avatar (the Avatar Descriptor's Blink)";
            if (tracked && section.TrackedLidsOnShapes) return $"{shape}, held {eyes.TrackedClosed * 100f:0}% closed by the tracker";
            return eyes.ShapesClosing ? $"{shape}, blinking" : $"{shape}, next blink in {eyes.NextShapeBlinkIn(now):0.0} s";
        }

        private static string LidBones(ParelPreviewEyes eyes, ParelAvatarEyes section, bool tracked, float now)
        {
            if (tracked && section.TrackedLidsOnBones) return $"Held {eyes.TrackedClosed * 100f:0}% closed by the tracker";
            float next = eyes.NextLidBlinkIn(now);
            return next <= 0f ? "Blinking" : $"Next blink in {next:0.0} s";
        }

        private static string Turn(Vector2 degrees) =>
            $"{Mathf.Abs(degrees.x):0}° {(degrees.x >= 0f ? "right" : "left")} and {Mathf.Abs(degrees.y):0}° {(degrees.y >= 0f ? "up" : "down")}";

        private static void Line(string label, string text) => EditorGUILayout.LabelField(label, text, EditorStyles.wordWrappedLabel);
    }
}
