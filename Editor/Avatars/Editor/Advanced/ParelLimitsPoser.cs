using System;
using System.Collections.Generic;
using System.Linq;
using ParelVR.AvatarSDK;
using PVR.Avatar;
using UnityEngine;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// A preview copy in the T-pose that rotation limits measure from. Bones turned by hand stop where the game's limits
    /// stop them, and both hands make a controller gesture shaped by the finger ranges, as the hand driver shapes it.
    /// </summary>
    internal sealed class ParelLimitsPoser : IDisposable
    {
        private const float FallbackLength = 0.1f;

        private readonly ParelAvatarDescriptor _source;
        private readonly ParelPreviewAvatar _copy;
        private readonly PVRRestPose _rest;
        private readonly Transform[] _bones;
        private readonly Quaternion[] _restTurns;
        private readonly Vector3[] _restPlaces;
        private readonly Transform[] _fingers;
        private readonly Quaternion[] _fingerTurns;
        private readonly ParelLimitsPose _pose;
        private Vector3[] _twistMarks = Array.Empty<Vector3>();

        public ParelLimitsPoser(ParelAvatarDescriptor source, ParelLimitsPose pose)
        {
            _source = source;
            _pose = pose;
            _copy = new ParelPreviewAvatar(source);
            Animator animator = _copy.Animator;
            animator.runtimeAnimatorController = null;
            _rest = new PVRRestPose(animator);
            _bones = animator.GetComponentsInChildren<Transform>(true).Where(bone => bone != animator.transform).ToArray();
            _restTurns = _bones.Select(_rest.LocalRotation).ToArray();
            _restPlaces = _bones.Select(bone => bone.localPosition).ToArray();
            _fingers = Enumerable.Range((int)HumanBodyBones.LeftThumbProximal, HumanBodyBones.RightLittleDistal - HumanBodyBones.LeftThumbProximal + 1)
                .Select(bone => animator.GetBoneTransform((HumanBodyBones)bone)).ToArray();
            _fingerTurns = new Quaternion[_fingers.Length];
            Rebuild();
        }

        /// <summary>
        /// The finger ranges, the only section settings this preview shows. The wrist and forearm settings and the Hands
        /// section's settings act in the game's own drivers, which the SDK doesn't have.
        /// </summary>
        private static readonly HashSet<ParelSettingSpec> Shaped = new HashSet<ParelSettingSpec>
        {
            ParelAvatarLimits.ThumbOpenSpec, ParelAvatarLimits.IndexOpenSpec, ParelAvatarLimits.MiddleOpenSpec, ParelAvatarLimits.RingOpenSpec, ParelAvatarLimits.LittleOpenSpec,
            ParelAvatarLimits.ThumbClosedSpec, ParelAvatarLimits.IndexClosedSpec, ParelAvatarLimits.MiddleClosedSpec, ParelAvatarLimits.RingClosedSpec, ParelAvatarLimits.LittleClosedSpec,
            ParelAvatarLimits.ThumbSpreadSpec, ParelAvatarLimits.IndexSpreadSpec, ParelAvatarLimits.MiddleSpreadSpec, ParelAvatarLimits.RingSpreadSpec, ParelAvatarLimits.LittleSpreadSpec,
        };

        public static IEnumerable<ParelSettingSpec> RunSettings => Shaped;
        public static bool Runs(ParelSettingSpec setting) => Shaped.Contains(setting);

        public Animator Animator => _copy.Animator;

        /// <summary>The section's limited bones on the copy; null when it limits none.</summary>
        public PVRBoneLimitSet Limits { get; private set; }

        /// <summary>True while the Hands section's own shape makes the gesture, which the finger ranges don't change.</summary>
        public bool GestureShaped { get; private set; }

        /// <summary>Shapes the hands again after the pose's gesture changed.</summary>
        public void Reshape()
        {
            ShapeHands();
            Pose();
        }

        /// <summary>Takes the sections as they are now, keeping the turns asked of bones that are still limited.</summary>
        public void Rebuild()
        {
            ToRest();
            Limits = PVRBoneLimitSet.Build(_copy.Animator, ParelAdvancedAvatarDescriptor.For<ParelAvatarLimits>(_source));
            var limited = new HashSet<HumanBodyBones>();
            _twistMarks = new Vector3[Limits?.Count ?? 0];
            for (int i = 0; i < _twistMarks.Length; i++)
            {
                PVRJointFrame frame = Limits.Frame(i);
                limited.Add(frame.Human);
                _twistMarks[i] = Quaternion.Inverse(frame.Bone.rotation) * frame.BendAxis;
            }
            _pose.Keep(limited);
            ShapeHands();
            Pose();
        }

        /// <summary>The world rotation asked of a limited bone, which its limits may hold back.</summary>
        public Quaternion Asked(int joint)
        {
            PVRJointFrame frame = Limits.Frame(joint);
            Quaternion local = _pose.TryGet(frame.Human, out Quaternion turn) ? turn : _rest.LocalRotation(frame.Bone);
            return frame.Bone.parent.rotation * local;
        }

        public void Ask(int joint, Quaternion world)
        {
            PVRJointFrame frame = Limits.Frame(joint);
            _pose.Set(frame.Human, Quaternion.Inverse(frame.Bone.parent.rotation) * world);
            Pose();
        }

        public void ResetPose()
        {
            _pose.ClearTurns();
            Pose();
        }

        /// <summary>A direction square to the bone that turns with its twist, in world space.</summary>
        public Vector3 TwistMark(int joint) => Limits.Frame(joint).Bone.rotation * _twistMarks[joint];

        /// <summary>How long to draw a joint's ranges: its bone's T-pose length, in world space.</summary>
        public float Length(int joint)
        {
            float length = _rest.Length(Limits.Frame(joint).Human);
            return (length > 0f ? length : FallbackLength) * _copy.Animator.transform.lossyScale.x;
        }

        public void Dispose() => _copy.Dispose();

        private void ShapeHands()
        {
            GestureShaped = false;
            if (_pose.gesture < 0) return;
            ParelAvatarLimits ranges = ParelAdvancedAvatarDescriptor.For<ParelAvatarLimits>(_source);
            GestureShaped = ParelAdvancedAvatarDescriptor.For<ParelAvatarHands>(_source).TryShape(_pose.gesture, false, out ParelAvatarHands.HandShape shape);
            Animator animator = _copy.Animator;
            ToRest();
            var pose = new HumanPose();
            using (var handler = new HumanPoseHandler(animator.avatar, animator.transform))
            {
                handler.GetHumanPose(ref pose);
                for (int finger = 0; finger < 5; finger++)
                {
                    Vector2 value = GestureShaped ? shape.DriverValue(finger) : ranges.FingerRanged(finger, PVRGestureShapes.Of(_pose.gesture, finger));
                    PVRFingerMuscles.Set(pose.muscles, PVRFingerMuscles.First(true, finger), PVRFingerMuscles.Snap(value));
                    PVRFingerMuscles.Set(pose.muscles, PVRFingerMuscles.First(false, finger), PVRFingerMuscles.Snap(value));
                }
                handler.SetHumanPose(ref pose);
            }
            for (int i = 0; i < _fingers.Length; i++) _fingerTurns[i] = _fingers[i] != null ? _fingers[i].localRotation : Quaternion.identity;
        }

        private void Pose()
        {
            ToRest();
            if (_pose.gesture >= 0) PoseFingers();
            for (int i = 0; i < _pose.bones.Count; i++) _copy.Animator.GetBoneTransform(_pose.bones[i]).localRotation = _pose.turns[i];
            Limits?.LimitAll();
        }

        private void PoseFingers()
        {
            for (int i = 0; i < _fingers.Length; i++)
            {
                if (_fingers[i] != null) _fingers[i].localRotation = _fingerTurns[i];
            }
        }

        private void ToRest()
        {
            for (int i = 0; i < _bones.Length; i++) _bones[i].SetLocalPositionAndRotation(_restPlaces[i], _restTurns[i]);
        }
    }
}
