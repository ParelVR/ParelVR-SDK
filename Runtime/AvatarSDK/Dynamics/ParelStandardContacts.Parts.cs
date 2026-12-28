using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>Colliders &amp; Contacts' colliders on body parts past the standard slots and on any bone.</summary>
    public static partial class ParelStandardContacts
    {
        private static bool TryPart(Animator animator, ParelAvatarContacts.BodyCollider c, float avatarScale, bool wearerIsLocal, out Build build)
        {
            build = default;
            bool anyBone = c.part == ParelAvatarContacts.Part.Bone;
            Transform bone = anyBone ? (c.bone.IsSet ? c.bone.Resolve(animator) : null) : animator.GetBoneTransform(BoneOf(c.part));
            if (bone == null) return false;

            float toBone = avatarScale / Mathf.Max(0.0001f, bone.lossyScale.y);
            float radius = c.radius > 0f ? c.radius : UsualRadius(c.part);
            Transform next = c.fitToBone ? NextOf(animator, c.part, bone) : null;
            Vector3 along = next != null ? bone.InverseTransformPoint(next.position) : Vector3.zero;
            bool fitted = along.sqrMagnitude > 1e-8f;

            build = new Build
            {
                Name = "ParelVR Collider " + (anyBone ? bone.name : c.part.ToString()),
                Bone = bone,
                Shape = ShapeOf(c.shape, fitted ? ParelContactBase.ShapeType.Capsule : ParelContactBase.ShapeType.Sphere),
                Radius = radius * toBone,
                Size = BoxSize(c.boxSize, radius, c.height) * toBone,
                Position = fitted ? along * 0.5f : c.position * toBone,
                Rotation = fitted ? Quaternion.FromToRotation(Vector3.up, along) : Quaternion.Euler(c.rotation),
                Tags = WithExtra(TagsOf(c.part), c.tags),
                Contacts = Uses(c.contacts, true),
                MotionBones = Uses(c.motionBones, false),
                HapticHand = wearerIsLocal && Uses(c.haptics, false) ? ArmSide(animator, bone) : 0,
            };
            build.Height = c.height > 0f ? c.height * toBone : fitted ? along.magnitude + 2f * build.Radius : 4f * build.Radius;
            if (fitted && c.shape == ParelAvatarContacts.Shape.Box && !(c.boxSize.x > 0f && c.boxSize.y > 0f && c.boxSize.z > 0f))
                build.Size = new Vector3(2f * build.Radius, along.magnitude, 2f * build.Radius);
            return build.Contacts || build.MotionBones;
        }

        private static HumanBodyBones BoneOf(ParelAvatarContacts.Part part)
        {
            switch (part)
            {
                case ParelAvatarContacts.Part.ThumbL: return HumanBodyBones.LeftThumbDistal;
                case ParelAvatarContacts.Part.ThumbR: return HumanBodyBones.RightThumbDistal;
                case ParelAvatarContacts.Part.Hips: return HumanBodyBones.Hips;
                case ParelAvatarContacts.Part.Chest: return HumanBodyBones.Chest;
                case ParelAvatarContacts.Part.UpperChest: return HumanBodyBones.UpperChest;
                case ParelAvatarContacts.Part.Neck: return HumanBodyBones.Neck;
                case ParelAvatarContacts.Part.UpperArmL: return HumanBodyBones.LeftUpperArm;
                case ParelAvatarContacts.Part.UpperArmR: return HumanBodyBones.RightUpperArm;
                case ParelAvatarContacts.Part.ForearmL: return HumanBodyBones.LeftLowerArm;
                case ParelAvatarContacts.Part.ForearmR: return HumanBodyBones.RightLowerArm;
                case ParelAvatarContacts.Part.UpperLegL: return HumanBodyBones.LeftUpperLeg;
                case ParelAvatarContacts.Part.UpperLegR: return HumanBodyBones.RightUpperLeg;
                case ParelAvatarContacts.Part.LowerLegL: return HumanBodyBones.LeftLowerLeg;
                default: return HumanBodyBones.RightLowerLeg;
            }
        }

        /// <summary>The bone a fitted collider reaches to: the next humanoid bone, else the bone's first child.</summary>
        private static Transform NextOf(Animator animator, ParelAvatarContacts.Part part, Transform bone)
        {
            HumanBodyBones next;
            switch (part)
            {
                case ParelAvatarContacts.Part.Hips: next = HumanBodyBones.Spine; break;
                case ParelAvatarContacts.Part.Chest: next = animator.GetBoneTransform(HumanBodyBones.UpperChest) != null ? HumanBodyBones.UpperChest : HumanBodyBones.Neck; break;
                case ParelAvatarContacts.Part.UpperChest: next = HumanBodyBones.Neck; break;
                case ParelAvatarContacts.Part.Neck: next = HumanBodyBones.Head; break;
                case ParelAvatarContacts.Part.UpperArmL: next = HumanBodyBones.LeftLowerArm; break;
                case ParelAvatarContacts.Part.UpperArmR: next = HumanBodyBones.RightLowerArm; break;
                case ParelAvatarContacts.Part.ForearmL: next = HumanBodyBones.LeftHand; break;
                case ParelAvatarContacts.Part.ForearmR: next = HumanBodyBones.RightHand; break;
                case ParelAvatarContacts.Part.UpperLegL: next = HumanBodyBones.LeftLowerLeg; break;
                case ParelAvatarContacts.Part.UpperLegR: next = HumanBodyBones.RightLowerLeg; break;
                case ParelAvatarContacts.Part.LowerLegL: next = HumanBodyBones.LeftFoot; break;
                case ParelAvatarContacts.Part.LowerLegR: next = HumanBodyBones.RightFoot; break;
                default: return bone.childCount > 0 ? bone.GetChild(0) : null;
            }
            return animator.GetBoneTransform(next);
        }

        /// <summary>Metres at the uploaded size, for a collider whose radius is left at 0.</summary>
        private static float UsualRadius(ParelAvatarContacts.Part part)
        {
            switch (part)
            {
                case ParelAvatarContacts.Part.ThumbL:
                case ParelAvatarContacts.Part.ThumbR: return 0.01f;
                case ParelAvatarContacts.Part.Hips:
                case ParelAvatarContacts.Part.Chest:
                case ParelAvatarContacts.Part.UpperChest: return 0.12f;
                case ParelAvatarContacts.Part.ForearmL:
                case ParelAvatarContacts.Part.ForearmR: return 0.04f;
                case ParelAvatarContacts.Part.UpperLegL:
                case ParelAvatarContacts.Part.UpperLegR: return 0.07f;
                default: return 0.05f;
            }
        }

        /// <summary>The standard tags of the parts past the 14 slots; any bone has none of its own.</summary>
        public static List<string> TagsOf(ParelAvatarContacts.Part part)
        {
            switch (part)
            {
                case ParelAvatarContacts.Part.Bone: return new List<string>();
                case ParelAvatarContacts.Part.ThumbL:
                case ParelAvatarContacts.Part.ThumbR: return Sided("Finger", "FingerThumb" + Side(part));
                case ParelAvatarContacts.Part.Hips: return new List<string> { "Hips" };
                case ParelAvatarContacts.Part.Chest: return new List<string> { "Torso", "Chest" };
                case ParelAvatarContacts.Part.UpperChest: return new List<string> { "Torso", "UpperChest" };
                case ParelAvatarContacts.Part.Neck: return new List<string> { "Neck" };
                case ParelAvatarContacts.Part.UpperArmL:
                case ParelAvatarContacts.Part.UpperArmR: return Sided("Arm", "UpperArm" + Side(part));
                case ParelAvatarContacts.Part.ForearmL:
                case ParelAvatarContacts.Part.ForearmR: return Sided("Arm", "Forearm" + Side(part));
                case ParelAvatarContacts.Part.UpperLegL:
                case ParelAvatarContacts.Part.UpperLegR: return Sided("Leg", "UpperLeg" + Side(part));
                default: return Sided("Leg", "LowerLeg" + Side(part));
            }
        }

        private static string Side(ParelAvatarContacts.Part part) => part.ToString().Substring(part.ToString().Length - 1);

        /// <summary>The hand whose controller buzzes for a collider on this bone: 1 left, 2 right, 0 off the arms.</summary>
        private static int ArmSide(Animator animator, Transform bone)
        {
            Transform left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if (left != null && bone.IsChildOf(left)) return 1;
            if (right != null && bone.IsChildOf(right)) return 2;
            return 0;
        }
    }
}
