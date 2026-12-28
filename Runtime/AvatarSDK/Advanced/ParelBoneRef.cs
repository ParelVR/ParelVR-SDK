using System;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>
    /// A bone named so that one shared section works on every avatar with the same rig: a humanoid bone, a path below
    /// a humanoid bone (tails, ears, twist bones), or a path from the avatar's root.
    /// </summary>
    [Serializable]
    public struct ParelBoneRef
    {
        public enum Kind
        {
            None = 0,
            Humanoid = 1,
            BelowHumanoid = 2,
            FromRoot = 3,
        }

        public Kind kind;
        public HumanBodyBones humanBone;
        public string path;

        public bool IsSet => kind != Kind.None;

        public Transform Resolve(Animator animator)
        {
            if (animator == null) return null;
            switch (kind)
            {
                case Kind.Humanoid:
                    return HumanoidBone(animator, humanBone);
                case Kind.BelowHumanoid:
                    Transform anchor = HumanoidBone(animator, humanBone);
                    return anchor != null && !string.IsNullOrEmpty(path) ? anchor.Find(path) : null;
                case Kind.FromRoot:
                    return !string.IsNullOrEmpty(path) ? animator.transform.Find(path) : null;
                default:
                    return null;
            }
        }

        /// <summary>The reference that finds <paramref name="bone"/> on this avatar and on others with the same rig.</summary>
        public static ParelBoneRef For(Transform bone, Animator animator)
        {
            if (bone == null || animator == null) return default;
            Transform root = animator.transform;
            if (animator.isHuman)
            {
                for (Transform t = bone; t != null && t != root.parent; t = t.parent)
                {
                    HumanBodyBones? human = HumanoidBoneOf(animator, t);
                    if (human == null) continue;
                    return t == bone
                        ? new ParelBoneRef { kind = Kind.Humanoid, humanBone = human.Value }
                        : new ParelBoneRef { kind = Kind.BelowHumanoid, humanBone = human.Value, path = PathBelow(bone, t) };
                }
            }
            return bone.IsChildOf(root) && bone != root ? new ParelBoneRef { kind = Kind.FromRoot, path = PathBelow(bone, root) } : default;
        }

        public override string ToString() => kind switch
        {
            Kind.Humanoid => humanBone.ToString(),
            Kind.BelowHumanoid => humanBone + "/" + path,
            Kind.FromRoot => path,
            _ => "None",
        };

        private static Transform HumanoidBone(Animator animator, HumanBodyBones bone) =>
            animator.isHuman && bone >= 0 && bone < HumanBodyBones.LastBone ? animator.GetBoneTransform(bone) : null;

        private static HumanBodyBones? HumanoidBoneOf(Animator animator, Transform t)
        {
            for (HumanBodyBones b = 0; b < HumanBodyBones.LastBone; b++)
            {
                if (animator.GetBoneTransform(b) == t) return b;
            }
            return null;
        }

        private static string PathBelow(Transform bone, Transform anchor)
        {
            string path = bone.name;
            for (Transform t = bone.parent; t != null && t != anchor; t = t.parent) path = t.name + "/" + path;
            return path;
        }
    }
}
