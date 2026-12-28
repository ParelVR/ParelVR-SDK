using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ParelVR.AvatarSDK;
using PVR.Avatar;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Animations.Rigging;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace ParelVR.SDK.Avatars.Inspectors
{
    internal sealed class ParelBodyIKPoser : IDisposable
    {
        public enum Target { Head, Hips, LeftHand, RightHand, LeftFoot, RightFoot }

        public static readonly HumanBodyBones[] TargetBones =
        {
            HumanBodyBones.Head, HumanBodyBones.Hips, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot,
        };

        private static readonly Regex FingerMuscle = new Regex(@"^(Left|Right) (Thumb|Index|Middle|Ring|Little) (\d Stretched|Spread)$");

        private readonly ParelAvatarDescriptor _source;
        private readonly ParelPreviewAvatar _copy;
        private readonly RigBuilder _builder;
        private readonly PVRFullBodyIK _ik;
        private readonly Transform[] _bones;
        private readonly Quaternion[] _restTurns;
        private readonly Vector3[] _restPlaces;
        private readonly AnimationClip _restClip;
        private readonly Pose[] _rest = new Pose[TargetBones.Length];
        private PlayableGraph _graph;
        private AnimationClipPlayable _body;
        private PVRBoneLimitSet _limits;
        private PVRNeckBoneSet _neck;
        private PVRCorrectiveSet _fixes;
        private Vector3 _eyeInAvatar, _headFromEye;

        public ParelBodyIKPoser(ParelAvatarDescriptor source, AnimationClip body)
        {
            _source = source;
            _copy = new ParelPreviewAvatar(source);
            Animator animator = _copy.Animator;
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var rest = new PVRRestPose(animator);
            _bones = animator.GetComponentsInChildren<Transform>(true).Where(bone => bone != animator.transform).ToArray();
            _restTurns = _bones.Select(rest.LocalRotation).ToArray();
            _restPlaces = _bones.Select(bone => bone.localPosition).ToArray();
            ToRest();
            _restClip = RestClip(animator);

            var rig = new GameObject("Body IK") { hideFlags = ParelPreviewAvatar.Flags };
            rig.transform.SetParent(animator.transform, false);
            _ik = rig.AddComponent<PVRFullBodyIK>();
            _builder = animator.gameObject.AddComponent<RigBuilder>();
            _builder.layers.Add(new RigLayer(rig.AddComponent<Rig>()));
            Rebuild(body);
        }

        /// <summary>
        /// The section settings that act in this preview: the chest collisions (on avatars with chest and neck bones) and the
        /// desktop look. The solver's others need a shoulder or chest tracker, legs without trackers, or walking; the game's
        /// own body driver applies the rest (docs/advanced-avatar-descriptor.md).
        /// </summary>
        private static readonly HashSet<ParelSettingSpec> Shown = new HashSet<ParelSettingSpec>
        {
            ParelAvatarBodyIK.HandsOffChestSpec, ParelAvatarBodyIK.ChestSizeSpec, ParelAvatarBodyIK.HandSizeSpec, ParelAvatarBodyIK.HandClearanceSpec,
            ParelAvatarBodyIK.BodyClearanceSpec, ParelAvatarBodyIK.ProtectElbowsSpec, ParelAvatarHeadNeck.DesktopChestSpec, ParelAvatarHeadNeck.DesktopNeckSpec,
        };

        public static IEnumerable<ParelSettingSpec> RunSettings => Shown;
        public static bool Runs(ParelSettingSpec setting) => Shown.Contains(setting);

        public Animator Animator => _copy.Animator;
        public Quaternion Facing => _copy.Animator.transform.rotation;
        public Vector3 Eye => AvatarPoint(_eyeInAvatar);
        public Pose Rest(Target target) => _rest[(int)target];
        public Transform Bone(Target target) => _copy.Animator.GetBoneTransform(TargetBones[(int)target]);

        public void Rebuild(AnimationClip body)
        {
            Animator original = ParelAdvancedAutoSetup.AnimatorOf(_source);
            _eyeInAvatar = Quaternion.Inverse(original.transform.rotation) * (_source.EyeWorldPosition(original) - original.transform.position);
            Animator animator = _copy.Animator;
            Transform avatar = animator.transform;
            Quaternion facing = avatar.rotation;
            if (_graph.IsValid()) _graph.Destroy();
            avatar.rotation = Quaternion.identity;
            ToRest();
            animator.Rebind();
            ToRest();

            ParelAvatarBodyIK tune = ParelAdvancedAvatarDescriptor.For<ParelAvatarBodyIK>(_source);
            var data = default(PVRFullBodyData);
            PVRFullBodyRig.Bind(ref data, animator);
            PVRFullBodyRig.Tune(ref data, tune, ParelAdvancedAvatarDescriptor.For<ParelAvatarHeadNeck>(_source), ParelAdvancedAvatarDescriptor.For<ParelAvatarWalking>(_source));
            PVRFullBodyRig.SetSizes(ref data, tune, _eyeInAvatar.y > 0f ? _eyeInAvatar.y / PVRFullBodyRig.DefaultEyeHeight : 1f, SpineLength());
            PVRFullBodyRig.SetRestDirections(ref data, Bone(Target.LeftHand).rotation, Bone(Target.RightHand).rotation, Bone(Target.LeftFoot).rotation, Bone(Target.RightFoot).rotation);
            data.ShoulderLock = true;
            _headFromEye = Bone(Target.Head).position - AvatarPoint(_eyeInAvatar);

            _graph = PlayableGraph.Create("Body IK preview");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            _body = AnimationClipPlayable.Create(_graph, body != null ? body : _restClip);
            _body.SetApplyFootIK(false);
            AnimationPlayableOutput.Create(_graph, "Body", animator).SetSourcePlayable(_body);
            _ik.data = data;
            _builder.Build(_graph);

            avatar.rotation = facing;
            ToRest();
            for (int i = 0; i < TargetBones.Length; i++) _rest[i] = new Pose(Bone((Target)i).position, Bone((Target)i).rotation * Quaternion.Inverse(Offset(data, (Target)i)));
            Seed(ref data, facing);
            _ik.data = data;
            _limits = PVRBoneLimitSet.Build(animator, ParelAdvancedAvatarDescriptor.For<ParelAvatarLimits>(_source));
            _neck = PVRNeckBoneSet.Build(animator, ParelAdvancedAvatarDescriptor.For<ParelAvatarHeadNeck>(_source));
            _fixes = PVRCorrectiveSet.Build(animator, ParelAdvancedAvatarDescriptor.For<ParelAvatarCorrectives>(_source));
        }

        public void PoseTracked(Pose[] targets, PVRIKLockMode spineLock, float bodyTime)
        {
            PVRFullBodyData data = _ik.data;
            Pose head = targets[(int)Target.Head], hips = targets[(int)Target.Hips];
            Pose leftHand = targets[(int)Target.LeftHand], rightHand = targets[(int)Target.RightHand];
            Pose leftFoot = targets[(int)Target.LeftFoot], rightFoot = targets[(int)Target.RightFoot];
            data.PositionHead = head.position;
            data.RotationHead = head.rotation;
            data.PositionHips = hips.position;
            data.RotationHips = hips.rotation;
            data.PositionLeftHand = leftHand.position;
            data.RotationLeftHand = leftHand.rotation;
            data.PositionRightHand = rightHand.position;
            data.RotationRightHand = rightHand.rotation;
            data.LeftFootPosition = leftFoot.position;
            data.LeftFootRotation = leftFoot.rotation;
            data.RightFootPosition = rightFoot.position;
            data.RightFootRotation = rightFoot.rotation;
            data.IKLockMode = (float)(spineLock == PVRIKLockMode.LockHead ? PVRIKLockMode.LockHeadOnHipTracker : spineLock);
            data.DesktopStandLift = 0f;
            data.NaturalElbows = true;
            data.LeftLegAnimation = data.RightLegAnimation = 0f;
            data.EnabledLeftHand = data.EnabledRightHand = data.EnableLeftLeg = data.EnableRightLeg = true;
            PVRFullBodyRig.SetBendPreferences(ref data, hips.rotation, hips.rotation);
            Solve(data, bodyTime);
        }

        public void PoseDesktop(Quaternion look, float bodyTime)
        {
            Transform avatar = _copy.Animator.transform;
            PVRFullBodyData data = _ik.data;
            data.PositionHead = Eye + Quaternion.Euler(0f, look.eulerAngles.y, 0f) * _headFromEye;
            data.RotationHead = look;
            data.PositionHips = avatar.position;
            data.RotationHips = Quaternion.identity;
            data.IKLockMode = (float)PVRIKLockMode.AnimatedBody;
            data.DesktopStandLift = 1f;
            data.NaturalElbows = false;
            data.LeftLegAnimation = data.RightLegAnimation = 1f;
            data.EnabledLeftHand = data.EnabledRightHand = data.EnableLeftLeg = data.EnableRightLeg = false;
            PVRFullBodyRig.SetBendPreferences(ref data, avatar.rotation, avatar.rotation);
            Solve(data, bodyTime);
        }

        public void Dispose()
        {
            if (_graph.IsValid()) _graph.Destroy();
            Object.DestroyImmediate(_restClip);
            _copy.Dispose();
        }

        private void Solve(PVRFullBodyData data, float bodyTime)
        {
            _neck?.Straighten();
            _fixes?.PutBack();
            ToRest();
            _ik.data = data;
            _body.SetTime(bodyTime % Mathf.Max(_body.GetAnimationClip().length, 1e-3f));
            _builder.SyncLayers();
            _graph.Evaluate(0f);
            _limits?.LimitAll();
            _neck?.Curve();
            _fixes?.Apply();
        }

        private void ToRest()
        {
            for (int i = 0; i < _bones.Length; i++) _bones[i].SetLocalPositionAndRotation(_restPlaces[i], _restTurns[i]);
        }

        private static AnimationClip RestClip(Animator animator)
        {
            Transform root = animator.transform;
            root.GetPositionAndRotation(out Vector3 place, out Quaternion turn);
            Vector3 size = root.localScale;
            root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            root.localScale = Vector3.one;
            var pose = new HumanPose();
            using (var handler = new HumanPoseHandler(animator.avatar, root)) handler.GetHumanPose(ref pose);
            root.SetPositionAndRotation(place, turn);
            root.localScale = size;
            var clip = new AnimationClip { name = "Rest pose", hideFlags = HideFlags.HideAndDontSave };
            for (int i = 0; i < pose.muscles.Length; i++) Key(clip, FingerMuscle.Replace(HumanTrait.MuscleName[i], "$1Hand.$2.$3"), pose.muscles[i]);
            for (int axis = 0; axis < 3; axis++) Key(clip, "RootT." + "xyz"[axis], pose.bodyPosition[axis]);
            for (int axis = 0; axis < 4; axis++) Key(clip, "RootQ." + "xyzw"[axis], pose.bodyRotation[axis]);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            settings.loopBlendOrientation = settings.loopBlendPositionXZ = settings.loopBlendPositionY = true;
            settings.keepOriginalOrientation = settings.keepOriginalPositionXZ = settings.keepOriginalPositionY = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        private static void Key(AnimationClip clip, string property, float value) =>
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), property), AnimationCurve.Constant(0f, 1f, value));

        private Vector3 AvatarPoint(Vector3 local) => _copy.Animator.transform.position + _copy.Animator.transform.rotation * local;

        private Vector3 At(HumanBodyBones bone, Vector3 otherwise)
        {
            Transform found = _copy.Animator.GetBoneTransform(bone);
            return found != null ? found.position : otherwise;
        }

        private float SpineLength()
        {
            Vector3 hips = Bone(Target.Hips).position;
            Vector3 spine = At(HumanBodyBones.Spine, hips);
            Vector3 chest = At(HumanBodyBones.Chest, spine);
            Vector3 neck = At(HumanBodyBones.Neck, chest);
            return PVRFullBodyRig.SpineLength(hips, spine, chest, neck, Bone(Target.Head).position);
        }

        private void Seed(ref PVRFullBodyData data, Quaternion facing)
        {
            Vector3 hips = Bone(Target.Hips).position;
            data.ChestPosition = At(HumanBodyBones.Chest, At(HumanBodyBones.Spine, hips));
            data.LeftLowerArmPosition = At(HumanBodyBones.LeftLowerArm, hips);
            data.RightLowerArmPosition = At(HumanBodyBones.RightLowerArm, hips);
            data.PositionLeftLowerLeg = At(HumanBodyBones.LeftLowerLeg, hips);
            data.PositionRightLowerLeg = At(HumanBodyBones.RightLowerLeg, hips);
            data.OutGoingLeftToePosition = At(HumanBodyBones.LeftToes, Bone(Target.LeftFoot).position);
            data.OutGoingRightToePosition = At(HumanBodyBones.RightToes, Bone(Target.RightFoot).position);
            data.ChestRotation = data.LeftShoulderRotation = data.RightShoulderRotation = data.LeftLowerArmRotation = data.RightLowerArmRotation =
                data.RotationLeftLowerLeg = data.RotationRightLowerLeg = data.OutGoingLeftToeRotation = data.OutGoingRightToeRotation = facing;
        }

        private static Quaternion Offset(PVRFullBodyData data, Target target) => target switch
        {
            Target.Head => data.m_CalibratedRotationHead,
            Target.Hips => data.OffsetRotationHips,
            Target.LeftHand => data.m_CalibratedRotationLeftHand,
            Target.RightHand => data.m_CalibratedRotationRightHand,
            Target.LeftFoot => data.M_CalibrationLeftFootRotation,
            _ => data.M_CalibrationRightFootRotation,
        };
    }
}
