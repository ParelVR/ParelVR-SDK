using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>How far bones may turn: limits per humanoid bone, each finger's range, and the VR body's wrists and forearms.</summary>
    [CreateAssetMenu(fileName = "Rotation Limits", menuName = "ParelVR/Avatars/Advanced/Rotation Limits", order = 14)]
    public sealed partial class ParelAvatarLimits : ParelAvatarSection
    {
        /// <summary>
        /// One bone's limits in degrees from its T-pose, applied after the body IK on the wearer's client (others see the
        /// limited pose). Bend: toward the front (toes up for feet). Side: away from the body for arms and legs (up for
        /// arms), to the left for the spine and head. Twist: about the bone. Left bones mirror the right ones.
        /// </summary>
        [Serializable]
        public struct BoneLimit
        {
            public HumanBodyBones bone;
            [Tooltip("The same limits on the other side's bone, mirrored.")]
            public bool bothSides;
            public bool limitBend;
            public Vector2 bend;
            public bool limitSide;
            public Vector2 side;
            public bool limitTwist;
            public Vector2 twist;
        }

        public static readonly HumanBodyBones[] Limitable =
        {
            HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.Head, HumanBodyBones.Jaw,
            HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm,
            HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg,
            HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes,
        };

        [Tooltip("Limits per humanoid bone (fingers have their ranges above, eyes come with the eye settings).")]
        public List<BoneLimit> bones = new List<BoneLimit>();

        public override string Title => "Rotation limits";

        public override string Summary => bones.Count == 0 ? base.Summary : base.Summary + ", " + bones.Count + (bones.Count == 1 ? " bone limited" : " bones limited");

        public override IReadOnlyList<ParelSettingSpec> Settings => All;

        public override IEnumerable<string> Conflicts()
        {
            var seen = new HashSet<HumanBodyBones>();
            foreach (BoneLimit limit in bones)
            {
                if (Array.IndexOf(Limitable, limit.bone) < 0)
                {
                    yield return $"{limit.bone} cannot be limited here.";
                    continue;
                }
                if (!seen.Add(limit.bone) || (limit.bothSides && Mirror(limit.bone) != limit.bone && !seen.Add(Mirror(limit.bone))))
                    yield return $"{limit.bone} is limited more than once; the first entry wins.";
                if (BadRange(limit.limitBend, limit.bend) || BadRange(limit.limitSide, limit.side) || BadRange(limit.limitTwist, limit.twist))
                    yield return $"{limit.bone} has a range with its least past its most, or outside -180 to 180.";
            }
            for (int f = 0; f < FingerNames.Length; f++)
            {
                if (FingerOpen(f) > FingerClosed(f)) yield return $"The {FingerNames[f]} opens to more curl than it closes to, so it moves backwards.";
            }
        }

        private static bool BadRange(bool on, Vector2 range) => on && (range.x > range.y || range.x < -180f || range.y > 180f);

        /// <summary>The same bone on the other side of the body, or itself on the middle line.</summary>
        public static HumanBodyBones Mirror(HumanBodyBones bone)
        {
            string name = bone.ToString();
            if (name.StartsWith("Left", StringComparison.Ordinal)) return (HumanBodyBones)Enum.Parse(typeof(HumanBodyBones), "Right" + name.Substring(4));
            if (name.StartsWith("Right", StringComparison.Ordinal)) return (HumanBodyBones)Enum.Parse(typeof(HumanBodyBones), "Left" + name.Substring(5));
            return bone;
        }

        /// <summary>
        /// A finger's value in the hand driver's range (x: 1 straight to -1 curled into the palm, y: spread) moved into this
        /// avatar's range for that finger (0 thumb to 4 little). Unchanged while the finger's range is the game's.
        /// </summary>
        public Vector2 FingerRanged(int finger, Vector2 value)
        {
            if (!OpenSetting(finger).on && !ClosedSetting(finger).on && !SpreadSetting(finger).on) return value;
            float curl = Mathf.Clamp01((1f - value.x) * 0.5f);
            float open = FingerOpen(finger);
            curl = open + curl * (FingerClosed(finger) - open);
            return new Vector2(1f - 2f * curl, value.y * FingerSpread(finger));
        }

        public float FingerOpen(int finger) => OpenSpecs[finger].Of(OpenSetting(finger));
        public float FingerClosed(int finger) => ClosedSpecs[finger].Of(ClosedSetting(finger));
        public float FingerSpread(int finger) => SpreadSpecs[finger].Of(SpreadSetting(finger));

        public float WristFreeThumb => WristFreeThumbSpec.Of(wristFreeThumb);
        public float WristFreeLittle => WristFreeLittleSpec.Of(wristFreeLittle);
        public float WristFreeFlex => WristFreeFlexSpec.Of(wristFreeFlex);
        public float WristSideTurn => WristSideTurnSpec.Of(wristSideTurn);
        public float WristFlexTurn => WristFlexTurnSpec.Of(wristFlexTurn);
        public float ForearmUp => ForearmUpSpec.Of(forearmUp);
        public float ForearmDown => ForearmDownSpec.Of(forearmDown);
    }
}
