using System;
using System.Collections.Generic;
using ParelVR.AvatarSDK;
using PVR.Avatar;
using PVR.Drivers;
using Unity.Mathematics;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// A preview copy's eyes, eyelids and blink shapes, moved the way the game moves them: Eye Look looks around and at a
    /// face, or an eye tracker aims the eyes. Eyes without Eye Look follow only a tracker, as in the game.
    /// </summary>
    internal sealed class ParelPreviewEyes : IDisposable
    {
        private struct Eye
        {
            public Transform Bone;
            public Vector3 Axis;
            public Quaternion Rest;
            public PVREyeAxes Axes;
            public PVRAvatarSpot Point;
        }

        private readonly ParelPreviewAvatar _copy;
        private readonly ParelAvatarDescriptor _descriptor;
        private readonly Transform _root;
        private readonly Eye[] _eyes = new Eye[2];
        private readonly List<PVRExtraEye> _extraEyes = new List<PVRExtraEye>();
        private readonly PVREyeLook _look;
        private readonly SkinnedMeshRenderer _blinkFace;
        private readonly int _blinkShape;
        private PVRBlinkClock _blink;
        private bool _tracking;

        public ParelPreviewEyes(ParelAvatarDescriptor avatar, float now)
        {
            _copy = new ParelPreviewAvatar(avatar);
            _descriptor = _copy.Root.GetComponent<ParelAvatarDescriptor>();
            _root = _copy.Root.transform;
            Animator animator = _copy.Animator;
            if (_descriptor.AvatarAnimator == null) _descriptor.AvatarAnimator = animator;
            Head = animator.GetBoneTransform(HumanBodyBones.Head);
            Section = ParelAdvancedAvatarDescriptor.For<ParelAvatarEyes>(_descriptor);
            UsesEyeLook = _descriptor.CustomEyeLook;

            ParelAvatarPoints points = ParelAdvancedAvatarDescriptor.For<ParelAvatarPoints>(_descriptor);
            Vector3 view = _descriptor.EyeWorldPosition(animator);
            for (int i = 0; i < _eyes.Length; i++) _eyes[i] = FindEye(points, animator, i == 0, view);
            if (UsesEyeLook)
            {
                PVRExtraEye.Fill(_extraEyes, points, animator);
                _look = new PVREyeLook(_descriptor, _root, _eyes[0].Point, _eyes[1].Point, _extraEyes);
                _look.Restart(now);
            }

            _blinkFace = PVRLipSyncRig.BlinkFace(_descriptor, PVRLipSyncRig.FaceMesh(_descriptor), out _blinkShape);
            _blink.Schedule(now, PVRBlinkTiming.Shapes(Section), Random.value, Random.value);
        }

        public ParelAvatarEyes Section { get; }
        public bool UsesEyeLook { get; }
        public Transform Head { get; }
        public bool LookingAtTarget { get; private set; }
        public Vector2 TrackedGaze { get; private set; }
        public float TrackedClosed { get; private set; }
        public Quaternion Facing => _root.rotation;
        public bool MovesEyes => _eyes[0].Bone != null || _eyes[1].Bone != null;
        public bool LidBones => _look != null && _look.BlinksBones;
        public bool ShapesClosing => _blink.Closing;
        public string BlinkShape => _blinkFace != null ? $"{_blinkFace.sharedMesh.GetBlendShapeName(_blinkShape)} on {_blinkFace.name}" : null;
        public float FaceChance => _look != null ? Section.FaceChance(_look.Confidence) : 0f;

        public Vector3 EyesMiddle
        {
            get
            {
                bool left = _eyes[0].Point.IsSet, right = _eyes[1].Point.IsSet;
                if (left && right) return (_eyes[0].Point.Position + _eyes[1].Point.Position) * 0.5f;
                if (left || right) return _eyes[left ? 0 : 1].Point.Position;
                return Head != null ? Head.position : _root.position;
            }
        }

        public float NextLookIn(float now) => _look != null ? _look.NextLookIn(now) : 0f;
        public float NextLidBlinkIn(float now) => _look != null ? _look.NextBlinkIn(now) : 0f;
        public float NextShapeBlinkIn(float now) => Mathf.Max(0f, (float)(_blink.NextBlink - now));

        public bool InReach(Vector3 target)
        {
            float nearest = float.PositiveInfinity;
            return _look != null && _look.Nearer(target, ref nearest);
        }

        /// <summary>Where an eye looks from and along, for the eyes this preview turns.</summary>
        public bool Gaze(int eye, out Vector3 from, out Vector3 direction)
        {
            Eye e = _eyes[eye];
            from = direction = Vector3.zero;
            if (e.Bone == null) return false;
            from = e.Point.IsSet ? e.Point.Position : e.Bone.position;
            direction = e.Bone.rotation * e.Axis;
            return true;
        }

        public void Step(float now, float deltaTime, Vector3 target, bool tracked, float trackedClosed)
        {
            if (tracked) Track(deltaTime, target, trackedClosed);
            else _tracking = false;
            if (_look != null) MoveEyeLook(now, deltaTime, target, tracked);
            else TurnTrackedEyes(tracked);
            if (_blinkFace != null && _blink.Step(now, PVRBlinkTiming.Shapes(Section), tracked && Section.TrackedLidsOnShapes ? TrackedClosed : -1f,
                    Random.value, Random.value, out float closed))
            {
                _blinkFace.SetBlendShapeWeight(_blinkShape, closed * 100f);
            }
        }

        public void Dispose() => _copy.Dispose();

        private Eye FindEye(ParelAvatarPoints points, Animator animator, bool left, Vector3 view)
        {
            ParelAvatarDescriptor.CustomEyeLookSettings look = _descriptor.EyeLookSettings;
            Transform lookEye = !UsesEyeLook ? null : left ? look.leftEye : look.rightEye;
            HumanBodyBones human = left ? HumanBodyBones.LeftEye : HumanBodyBones.RightEye;
            var eye = new Eye { Point = PVRAvatarSpot.Eye(left ? points.leftEye : points.rightEye, animator, lookEye, human, view) };
            if (UsesEyeLook)
            {
                if (lookEye == null || lookEye.parent == null) return eye;
                eye.Bone = lookEye;
                eye.Axis = Quaternion.Inverse(lookEye.parent.rotation * PVREyeLook.Pick(look.eyesLookingStraight, left)) * _root.forward;
                return eye;
            }
            Transform bone = animator.GetBoneTransform(human);
            if (bone == null || Head == null) return eye;
            eye.Bone = bone;
            eye.Rest = bone.localRotation;
            eye.Axes = PVREyeAxes.Find(bone, Head);
            eye.Axis = eye.Axes.Forward;
            return eye;
        }

        private void Track(float deltaTime, Vector3 target, float closedIn)
        {
            float ease = _tracking ? Section.TrackedEase(deltaTime) : 1f;
            TrackedGaze = Vector2.Lerp(TrackedGaze, Section.TrackedAim(PVREyeLook.Degrees(_root, target - EyesMiddle)), ease);
            TrackedClosed = Mathf.Lerp(TrackedClosed, closedIn, ease);
            _tracking = true;
        }

        private void MoveEyeLook(float now, float deltaTime, Vector3 target, bool tracked)
        {
            if (tracked)
            {
                LookingAtTarget = false;
                _look.Follow(TrackedGaze);
            }
            else Wander(now, target);
            _look.Step(deltaTime, tracked);
            _look.PoseEyes();
            _look.UpdateBlink(now, tracked, TrackedClosed);
            _look.PoseEyelids();
        }

        private void Wander(float now, Vector3 target)
        {
            if (LookingAtTarget && !_look.Aim(target)) LookingAtTarget = false;
            if (!_look.Due(now)) return;
            float nearest = float.PositiveInfinity;
            LookingAtTarget = _look.TakesFace() && _look.Nearer(target, ref nearest) && _look.Aim(target);
            _look.Glance(now, LookingAtTarget);
        }

        private void TurnTrackedEyes(bool tracked)
        {
            quaternion turn = quaternion.identity;
            float2 yawPitch = math.radians(new float2(TrackedGaze.x, TrackedGaze.y));
            foreach (Eye eye in _eyes)
            {
                if (eye.Bone == null) continue;
                if (tracked) turn = eye.Axes.Turn(yawPitch);
                eye.Bone.localRotation = eye.Rest * (Quaternion)turn;
            }
        }
    }
}
