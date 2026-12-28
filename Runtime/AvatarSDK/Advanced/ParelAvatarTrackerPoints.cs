using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>Bones outside the humanoid rig (a tail, wings, a prop) that a spare full-body tracker can drive.</summary>
    [CreateAssetMenu(fileName = "Tracker Points", menuName = "ParelVR/Avatars/Advanced/Tracker Points", order = 12)]
    public sealed class ParelAvatarTrackerPoints : ParelAvatarSection
    {
        public const int MaxPoints = 8;

        [Serializable]
        public struct Point
        {
            [Tooltip("Shown in the debug view.")]
            public string name;
            public ParelBoneRef bone;
        }

        [Tooltip("At full-body calibration each spare tracker goes to the nearest point, and everyone sees the bone where the tracker puts it.")]
        public List<Point> points = new List<Point>();

        public override string Title => "Extra tracker points";

        public override string Summary => points.Count == 1 ? "1 point" : points.Count + " points";

        public override IReadOnlyList<ParelSettingSpec> Settings => Array.Empty<ParelSettingSpec>();

        public override IEnumerable<string> Conflicts()
        {
            if (points.Count > MaxPoints) yield return $"Only the first {MaxPoints} tracker points are used.";
            for (int i = 0; i < points.Count; i++)
            {
                ParelBoneRef bone = points[i].bone;
                if (!bone.IsSet) yield return $"Tracker point {Label(i)} has no bone.";
                else if (bone.kind == ParelBoneRef.Kind.Humanoid) yield return $"Tracker point {Label(i)} is a humanoid bone, which the trackers already drive.";
            }
        }

        public string Label(int index) => string.IsNullOrEmpty(points[index].name) ? "#" + (index + 1) : points[index].name;
    }
}
