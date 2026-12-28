using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>Twist bones that share a limb's twist, and corrective shapes a joint's angle drives. Both run on every player's screen.</summary>
    [CreateAssetMenu(fileName = "Twist and Correctives", menuName = "ParelVR/Avatars/Advanced/Twist and Correctives", order = 15)]
    public sealed class ParelAvatarCorrectives : ParelAvatarSection
    {
        public const int MaxTwistBones = 16, MaxCorrectives = 32;

        /// <summary>Which of a joint's angles drives a corrective (see <see cref="ParelAvatarLimits.BoneLimit"/> for the directions).</summary>
        public enum Measure { Bend = 0, Side = 1, Twist = 2 }

        [Serializable]
        public struct TwistBone
        {
            [Tooltip("A bone along a limb, not a humanoid one: an upper arm, forearm, thigh or shin twist bone.")]
            public ParelBoneRef bone;
            [Tooltip("The humanoid bone whose twist it shares: the hand for a forearm twist bone, the upper arm itself for an upper arm one.")]
            public HumanBodyBones follows;
            [Range(-1f, 1f), Tooltip("Share of that twist it takes; below 0 turns the other way.")]
            public float share;
        }

        [Serializable]
        public struct Corrective
        {
            [Tooltip("Shown in the debug view.")]
            public string name;
            public HumanBodyBones joint;
            public Measure measure;
            [Tooltip("The angle where the fix starts (weight 0), in degrees from the T-pose.")]
            public float start;
            [Tooltip("The angle where the fix is full (weight 1).")]
            public float full;
            [Tooltip("Optional shape of the weight from start to full. Empty is a straight line.")]
            public AnimationCurve curve;
            [Tooltip("A blend shape the weight sets: the mesh's path from the avatar's root.")]
            public string meshPath;
            public string blendShape;
            [Tooltip("A helper bone the weight turns and moves.")]
            public ParelBoneRef helper;
            [Tooltip("The helper's turn at full weight, in degrees about its own axes.")]
            public Vector3 helperTurn;
            [Tooltip("The helper's move at full weight, in its parent's space.")]
            public Vector3 helperMove;

            public bool HasBlendShape => !string.IsNullOrEmpty(meshPath) && !string.IsNullOrEmpty(blendShape);

            /// <summary>The weight, 0 to 1, at a joint angle.</summary>
            public float Weight(float angle)
            {
                float w = Mathf.InverseLerp(start, full, angle);
                return curve != null && curve.length > 0 ? Mathf.Clamp01(curve.Evaluate(w)) : w;
            }
        }

        public List<TwistBone> twistBones = new List<TwistBone>();
        public List<Corrective> correctives = new List<Corrective>();

        public override string Title => "Twist bones and corrective shapes";

        public override string Summary => twistBones.Count + (twistBones.Count == 1 ? " twist bone, " : " twist bones, ") + correctives.Count + (correctives.Count == 1 ? " corrective" : " correctives");

        public override IReadOnlyList<ParelSettingSpec> Settings => Array.Empty<ParelSettingSpec>();

        public override IEnumerable<string> Conflicts()
        {
            if (twistBones.Count > MaxTwistBones) yield return $"Only the first {MaxTwistBones} twist bones are used.";
            if (correctives.Count > MaxCorrectives) yield return $"Only the first {MaxCorrectives} correctives are used.";
            for (int i = 0; i < twistBones.Count; i++)
            {
                TwistBone t = twistBones[i];
                if (!t.bone.IsSet) yield return $"Twist bone {i + 1} has no bone.";
                else if (t.bone.kind == ParelBoneRef.Kind.Humanoid) yield return $"Twist bone {i + 1} is a humanoid bone; twist bones are the extra ones along a limb.";
                if (Array.IndexOf(ParelAvatarLimits.Limitable, t.follows) < 0) yield return $"Twist bone {i + 1} follows {t.follows}, which has no twist to share.";
            }
            for (int i = 0; i < correctives.Count; i++)
            {
                Corrective c = correctives[i];
                string label = string.IsNullOrEmpty(c.name) ? "#" + (i + 1) : c.name;
                if (Array.IndexOf(ParelAvatarLimits.Limitable, c.joint) < 0) yield return $"Corrective {label} reads {c.joint}, which is not measured.";
                if (Mathf.Approximately(c.start, c.full)) yield return $"Corrective {label} starts and is full at the same angle, so it only switches on and off.";
                if (!c.HasBlendShape && !c.helper.IsSet) yield return $"Corrective {label} has no blend shape or helper bone to move.";
                if (c.helper.IsSet && c.helper.kind == ParelBoneRef.Kind.Humanoid) yield return $"Corrective {label}'s helper is a humanoid bone, which the pose already moves.";
            }
        }
    }
}
