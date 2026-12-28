using System;
using System.Collections.Generic;
using System.Linq;
using ParelVR.AvatarSDK;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// Fill from the rig: rows an Advanced Descriptor section can find on the avatar itself. It only adds what is
    /// missing; rows the creator already has stay as they are.
    /// </summary>
    internal static partial class ParelAdvancedAutoSetup
    {
        private static readonly (HumanBodyBones Segment, HumanBodyBones End, HumanBodyBones Follows)[] Limbs =
        {
            (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftUpperArm),
            (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightUpperArm),
            (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.LeftHand),
            (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, HumanBodyBones.RightHand),
            (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftUpperLeg),
            (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightUpperLeg),
            (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftFoot),
            (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightFoot),
        };

        /// <summary>What Fill does for a kind of section, or null when it has nothing to fill.</summary>
        public static string What(Type section) =>
            section == typeof(ParelAvatarHeadNeck) ? "Adds the bones between the neck and the head, sharing the head's turn evenly."
            : section == typeof(ParelAvatarCorrectives) ? "Adds limb bones named twist or roll, each taking the share of the twist its place along the limb gives it."
            : section == typeof(ParelAvatarPoints) ? "Sets the mouth point to the middle of what the mouth-open shape moves."
            : section == typeof(ParelAvatarLipSync) ? "Adds a face tracking row for each blend shape named like a VRCFaceTracking Unified Expressions shape."
            : null;

        /// <summary>Adds what the section can find on the avatar; returns what it did.</summary>
        public static string Fill(ParelAvatarSection section, ParelAvatarDescriptor descriptor)
        {
            Animator animator = AnimatorOf(descriptor);
            if (animator == null || !animator.isHuman) return "The avatar needs a humanoid Animator.";
            Undo.RecordObject(section, "Fill from the rig");
            string done = section switch
            {
                ParelAvatarHeadNeck neck => NeckBones(neck, animator),
                ParelAvatarCorrectives correctives => TwistBones(correctives, animator),
                ParelAvatarPoints points => Mouth(points, descriptor, animator),
                ParelAvatarLipSync lipSync => TrackedShapes(lipSync, descriptor),
                _ => null,
            };
            EditorUtility.SetDirty(section);
            return done;
        }

        /// <summary>The descriptor's Animator, or the first one on the avatar when the descriptor names none.</summary>
        public static Animator AnimatorOf(ParelAvatarDescriptor descriptor) =>
            descriptor.AvatarAnimator != null ? descriptor.AvatarAnimator : descriptor.GetComponentInChildren<Animator>();

        private static string NeckBones(ParelAvatarHeadNeck section, Animator animator)
        {
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            HashSet<Transform> humanoid = Humanoid(animator);
            var chain = new List<Transform>();
            Transform above = head != null ? head.parent : null;
            while (above != null && !humanoid.Contains(above))
            {
                chain.Insert(0, above);
                above = above.parent;
            }
            if (above == null || chain.Count == 0) return "There are no bones between the neck and the head.";

            float share = 1f / (chain.Count + 1);
            int added = 0;
            foreach (Transform bone in chain)
            {
                if (section.neckBones.Count >= ParelAvatarHeadNeck.MaxNeckBones) break;
                if (section.neckBones.Any(n => n.bone.Resolve(animator) == bone)) continue;
                section.neckBones.Add(new ParelAvatarHeadNeck.NeckBone { bone = ParelBoneRef.For(bone, animator), share = share });
                added++;
            }
            return added == 0 ? "Every bone between the neck and the head is listed already." : $"Added {Count(added, "neck bone")}, each taking {share:P0} of the head's turn.";
        }

        private static string TwistBones(ParelAvatarCorrectives section, Animator animator)
        {
            HashSet<Transform> humanoid = Humanoid(animator);
            var listed = new HashSet<Transform>(section.twistBones.Select(t => t.bone.Resolve(animator)).Where(t => t != null));
            int added = 0;
            foreach ((HumanBodyBones segment, HumanBodyBones end, HumanBodyBones follows) in Limbs)
            {
                Transform start = animator.GetBoneTransform(segment), stop = animator.GetBoneTransform(end);
                if (start == null || stop == null) continue;
                var shares = new Dictionary<Transform, float>();
                foreach (Transform bone in TwistBonesUnder(start, humanoid))
                {
                    float along = Along(bone.position, start.position, stop.position);
                    float total = follows == segment ? along - 1f : along;
                    shares[bone] = total;
                    if (listed.Contains(bone) || section.twistBones.Count >= ParelAvatarCorrectives.MaxTwistBones) continue;
                    section.twistBones.Add(new ParelAvatarCorrectives.TwistBone
                    {
                        bone = ParelBoneRef.For(bone, animator),
                        follows = follows,
                        share = Mathf.Clamp(total - ShareAbove(bone, start, shares), -1f, 1f),
                    });
                    added++;
                }
            }
            return added == 0 ? "Found no new twist bones (limb bones named twist or roll)." : $"Added {Count(added, "twist bone")}.";
        }

        private static IEnumerable<Transform> TwistBonesUnder(Transform limb, HashSet<Transform> humanoid)
        {
            foreach (Transform child in limb)
            {
                if (humanoid.Contains(child)) continue;
                if (IsTwistBone(child)) yield return child;
                foreach (Transform below in TwistBonesUnder(child, humanoid)) yield return below;
            }
        }

        private static bool IsTwistBone(Transform bone)
        {
            string name = bone.name.ToLowerInvariant();
            bool leaf = bone.childCount == 0 && name.EndsWith("end");
            return !leaf && (name.Contains("twist") || name.Contains("roll"));
        }

        /// <summary>The share the nearest twist bone above this one already turns it by (it is that bone's child).</summary>
        private static float ShareAbove(Transform bone, Transform limb, Dictionary<Transform, float> shares)
        {
            for (Transform t = bone.parent; t != null && t != limb; t = t.parent)
            {
                if (shares.TryGetValue(t, out float share)) return share;
            }
            return 0f;
        }

        private static float Along(Vector3 point, Vector3 from, Vector3 to)
        {
            Vector3 limb = to - from;
            return limb.sqrMagnitude < 1e-10f ? 0f : Mathf.Clamp01(Vector3.Dot(point - from, limb) / limb.sqrMagnitude);
        }

        private static HashSet<Transform> Humanoid(Animator animator)
        {
            var bones = new HashSet<Transform>();
            for (HumanBodyBones b = 0; b < HumanBodyBones.LastBone; b++)
            {
                Transform t = animator.GetBoneTransform(b);
                if (t != null) bones.Add(t);
            }
            return bones;
        }

        private static string Count(int n, string thing) => n == 1 ? "1 " + thing : n + " " + thing + "s";
    }
}
