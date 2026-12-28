using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>
    /// Where the avatar's eyes, mouth, face, grab points and nameplate are, extra eyes that follow the gaze, and named
    /// anchors world scripts can find (VoltPlayer.GetAvatarPointPosition).
    /// </summary>
    [CreateAssetMenu(fileName = "Points & Anchors", menuName = "ParelVR/Avatars/Advanced/Points & Anchors", order = 21)]
    public sealed class ParelAvatarPoints : ParelAvatarSection
    {
        public const int MaxAnchors = 32, MaxExtraEyes = 16;

        [Serializable]
        public struct Point
        {
            public ParelBoneRef bone;
            [Tooltip("Metres along the bone's own axes, at the avatar's uploaded size.")]
            public Vector3 offset;

            public bool IsSet => bone.IsSet;

            /// <summary>The bone and the offset in its local space, taken at the avatar's uploaded size.</summary>
            public bool Resolve(Animator animator, out Transform at, out Vector3 local)
            {
                at = IsSet ? bone.Resolve(animator) : null;
                local = at != null ? Divide(offset, at.lossyScale) : Vector3.zero;
                return at != null;
            }
        }

        [Serializable]
        public struct ExtraEye
        {
            public string name;
            public ParelBoneRef bone;
            [Tooltip("Turns in degrees about the bone's own axes from its rest pose: looking straight ahead, up, down, left and right.")]
            public Vector3 straight, up, down, left, right;
        }

        [Serializable]
        public struct Anchor
        {
            [Tooltip("The name world scripts ask for.")]
            public string name;
            public Point point;
            [Tooltip("Turn in degrees about the bone's own axes.")]
            public Vector3 turn;
        }

        [Tooltip("Where each eye sees from: the eyes turn in toward near faces from here. Empty: the eye bone.")]
        public Point leftEye, rightEye;
        [Tooltip("More eye bones that look where the eyes look, with Eye Look.")]
        public List<ExtraEye> extraEyes = new List<ExtraEye>();
        [Tooltip("Where the voice comes from. Empty: 4 cm up and 24 cm forward along the head bone's axes.")]
        public Point mouth;
        [Tooltip("What cameras focus on and other avatars' eyes look at. Empty: the head bone.")]
        public Point face;
        [Tooltip("Where each hand grabs Motion Bones. Empty: the middle of the palm.")]
        public Point leftGrab, rightGrab;
        public List<Anchor> anchors = new List<Anchor>();
        public ParelFloatSetting nameplateHeight;

        public static readonly ParelFloatSpec NameplateHeightSpec = new ParelFloatSpec(nameof(nameplateHeight), "Nameplate", "Raise the nameplate by", 0f, -100f, 200f, "cm",
            "Moves the nameplate, and the chat bubble and voice ring on it, up or down from where the game puts it, at the avatar's uploaded size.");

        private static readonly ParelSettingSpec[] All = { NameplateHeightSpec };

        public override string Title => "Points & Anchors";

        public override IReadOnlyList<ParelSettingSpec> Settings => All;

        public override string Summary => $"{SetPoints} points, {extraEyes.Count} extra eyes, {anchors.Count} anchors" + (ChangedCount > 0 ? ", nameplate moved" : "");

        public float NameplateLift => NameplateHeightSpec.Of(nameplateHeight) / 100f;

        private int SetPoints
        {
            get
            {
                int count = 0;
                foreach (Point p in new[] { leftEye, rightEye, mouth, face, leftGrab, rightGrab }) count += p.IsSet ? 1 : 0;
                return count;
            }
        }

        public override IEnumerable<string> Conflicts()
        {
            if (anchors.Count > MaxAnchors) yield return $"Only the first {MaxAnchors} anchors are used.";
            if (extraEyes.Count > MaxExtraEyes) yield return $"Only the first {MaxExtraEyes} extra eyes are used.";
            var names = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < anchors.Count; i++)
            {
                string name = anchors[i].name;
                if (string.IsNullOrWhiteSpace(name)) yield return $"Anchor #{i + 1} has no name.";
                else if (!names.Add(name)) yield return $"Two anchors are called \"{name}\"; scripts get the first.";
                if (!anchors[i].point.IsSet) yield return $"Anchor {Label(name, i)} has no bone.";
            }
            for (int i = 0; i < extraEyes.Count; i++)
            {
                if (!extraEyes[i].bone.IsSet) yield return $"Extra eye {Label(extraEyes[i].name, i)} has no bone.";
            }
        }

        /// <summary>Where a named anchor is right now, on an avatar standing at its uploaded size (the editor's simulator).</summary>
        public bool TryPlace(string name, Animator animator, out Vector3 position, out Quaternion rotation)
        {
            foreach (Anchor anchor in anchors)
            {
                if (!string.Equals(anchor.name, name, StringComparison.Ordinal) || !anchor.point.Resolve(animator, out Transform bone, out Vector3 local)) continue;
                position = bone.TransformPoint(local);
                rotation = bone.rotation * Quaternion.Euler(anchor.turn);
                return true;
            }
            position = Vector3.zero;
            rotation = Quaternion.identity;
            return false;
        }

        private static string Label(string name, int index) => string.IsNullOrWhiteSpace(name) ? "#" + (index + 1) : name;

        private static Vector3 Divide(Vector3 v, Vector3 by) => new Vector3(v.x / NonZero(by.x), v.y / NonZero(by.y), v.z / NonZero(by.z));

        private static float NonZero(float f) => Mathf.Abs(f) < 1e-6f ? 1e-6f : f;
    }
}
