using System.Collections.Generic;
using System.Linq;
using ParelVR.AvatarSDK;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Avatars.Inspectors
{
    internal sealed class ParelBodyIKPreview : EditorWindow
    {
        private const double SolveInterval = 1.0 / 60.0;
        private static readonly Color TargetColor = new Color(0.35f, 0.8f, 1f);
        private static readonly GUIContent TrackingLabel = new GUIContent("Tracking", "Full-body trackers: drag the head, hips, hands and feet. Desktop: the body plays its clip and the head looks where you turn it.");
        private static readonly GUIContent SpineLockLabel = new GUIContent("Spine lock", "The game's Spine Lock setting: which of the head and hips the spine holds exactly.");
        private static readonly GUIContent BodyClipLabel = new GUIContent("Body clip", "What the body plays under the solver, as the game's locomotion does. Starts as the Walking section's Idle or Stand clip; with none the body holds its rest pose.");
        private static readonly GUIContent[] Trackings = { new GUIContent("Full-body trackers"), new GUIContent("Desktop") };
        private static readonly GUIContent[] SpineLocks = { new GUIContent("Lock Hips"), new GUIContent("Lock Head"), new GUIContent("Lock Both") };
        private static readonly PVRIKLockMode[] SpineLockModes = { PVRIKLockMode.LockHips, PVRIKLockMode.LockHead, PVRIKLockMode.LockBoth };
        private static readonly string[] TargetNames = { "Head", "Hips", "Left hand", "Right hand", "Left foot", "Right foot" };

        private readonly Posed _posed = new Posed();
        private readonly ParelPoseChange _poseChange = new ParelPoseChange();
        private ParelPreviewUndo _undo;
        private ParelSectionEdits _edits;
        private ParelAvatarDescriptor _avatar;
        private ParelBodyIKPoser _poser;
        private int _selected = -1, _sections;
        private bool _toolsWereHidden, _runsShown;
        private double _started, _solved;

        public static void Open(ParelAvatarDescriptor avatar)
        {
            var window = GetWindow<ParelBodyIKPreview>(true, "Body IK preview");
            window.Stop();
            window._avatar = avatar;
            window._posed.body = StandingClip(avatar);
            window.Begin();
        }

        private bool Desktop => _posed.tracking == 1;

        private bool CanPose
        {
            get
            {
                Animator animator = _avatar != null ? ParelAdvancedAutoSetup.AnimatorOf(_avatar) : null;
                return animator != null && animator.isHuman && _avatar.gameObject.scene.IsValid();
            }
        }

        private void OnEnable()
        {
            _undo = new ParelPreviewUndo(_posed, Restored);
            _edits = new ParelSectionEdits(Sections);
            SceneView.duringSceneGui += DrawTargets;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= DrawTargets;
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            Stop();
            _edits.Dispose();
        }

        private void OnGUI()
        {
            if (!CanPose)
            {
                EditorGUILayout.HelpBox("Open it from the Body IK or Head and Neck section of a humanoid avatar in a scene.", MessageType.Info);
                return;
            }
            EditorGUI.BeginChangeCheck();
            int tracking = EditorGUILayout.Popup(TrackingLabel, _posed.tracking, Trackings);
            int spineLock = tracking == 1 ? _posed.spineLock : EditorGUILayout.Popup(SpineLockLabel, _posed.spineLock, SpineLocks);
            var body = (AnimationClip)EditorGUILayout.ObjectField(BodyClipLabel, _posed.body, typeof(AnimationClip), false);
            if (EditorGUI.EndChangeCheck()) Change("Body IK preview settings", () => Set(tracking, spineLock, body));
            EditorGUILayout.LabelField(Desktop ? "Turn the look at the eyes in the Scene view." : "Click a target in the Scene view, then move or turn it.", EditorStyles.wordWrappedMiniLabel);
            _runsShown = ParelPoseChangeDrawing.RunSettings(_runsShown, ParelBodyIKPoser.RunSettings);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(_poser == null))
                {
                    if (GUILayout.Button("Reset targets")) Change("Reset Body IK targets", ResetTargets);
                }
                if (GUILayout.Button(_poser != null ? "Stop" : "Pose in the Scene view"))
                {
                    if (_poser != null) Stop();
                    else Begin();
                }
            }
            if (_poser != null) ParelPoseChangeDrawing.Window(_poseChange, _edits, ParelBodyIKPoser.Runs);
        }

        private void Begin()
        {
            if (!CanPose) return;
            _poser = new ParelBodyIKPoser(_avatar, _posed.body);
            _sections = SectionsVersion();
            ResetTargets();
            _started = EditorApplication.timeSinceStartup;
            _solved = 0.0;
            _toolsWereHidden = UnityEditor.Tools.hidden;
            UnityEditor.Tools.hidden = true;
            _edits.Remember();
            _poseChange.Clear();
            _undo.Begin();
        }

        private void Stop()
        {
            if (_poser == null) return;
            _undo.End();
            _poser.Dispose();
            _poser = null;
            _selected = -1;
            UnityEditor.Tools.hidden = _toolsWereHidden;
            SceneView.RepaintAll();
        }

        private void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode) Stop();
        }

        private void Set(int tracking, int spineLock, AnimationClip body)
        {
            _posed.tracking = tracking;
            _posed.spineLock = spineLock;
            _posed.body = body;
            _sections = -1;
        }

        private void Change(string name, System.Action change)
        {
            _undo.Change(name, change);
            Forget();
        }

        private void Restored()
        {
            Forget();
            _sections = -1;
            Repaint();
            SceneView.RepaintAll();
        }

        /// <summary>The preview's own state changed, so the last edit's comparison no longer holds.</summary>
        private void Forget()
        {
            _poseChange.Clear();
            _edits.EndEdit();
        }

        private void ResetTargets()
        {
            for (int i = 0; i < _posed.targets.Length; i++) _posed.targets[i] = _poser.Rest((ParelBodyIKPoser.Target)i);
            _posed.look = _poser.Facing;
        }

        private void Tick()
        {
            if (_poser == null) return;
            if (!CanPose)
            {
                Stop();
                Repaint();
                return;
            }
            double now = EditorApplication.timeSinceStartup;
            if (now - _solved < SolveInterval) return;
            _solved = now;
            float bodyTime = (float)(now - _started);
            Follow(bodyTime);
            Pose(bodyTime);
            SceneView.RepaintAll();
        }

        /// <summary>
        /// Rebuilds the solver after section edits. For an edit the window can name, it poses the old and the new
        /// settings at the same body time, so that only the edit shows as moved, not the body clip playing on.
        /// </summary>
        private void Follow(float bodyTime)
        {
            ParelSectionEdits.Found found = _edits.Check(this);
            if (found == ParelSectionEdits.Found.First)
            {
                Pose(bodyTime);
                _poseChange.Before(_poser.Animator, bodyTime);
            }
            int sections = SectionsVersion();
            if (sections != _sections)
            {
                _sections = sections;
                _poser.Rebuild(_posed.body);
            }
            if (found == ParelSectionEdits.Found.Nothing) return;
            Pose(_poseChange.At);
            _poseChange.After(_poser.Animator);
        }

        private void Pose(float bodyTime)
        {
            if (Desktop) _poser.PoseDesktop(_posed.look, bodyTime);
            else _poser.PoseTracked(_posed.targets, SpineLockModes[_posed.spineLock], bodyTime);
        }

        private int SectionsVersion() => EditorUtility.GetDirtyCount(_avatar) + ParelPreviewAvatar.SectionsVersion(_avatar);

        /// <summary>The sections the solver reads, whose edits the window names.</summary>
        private IEnumerable<ParelAvatarSection> Sections()
        {
            yield return ParelAdvancedAvatarDescriptor.For<ParelAvatarBodyIK>(_avatar);
            yield return ParelAdvancedAvatarDescriptor.For<ParelAvatarHeadNeck>(_avatar);
            yield return ParelAdvancedAvatarDescriptor.For<ParelAvatarWalking>(_avatar);
            yield return ParelAdvancedAvatarDescriptor.For<ParelAvatarLimits>(_avatar);
            yield return ParelAdvancedAvatarDescriptor.For<ParelAvatarCorrectives>(_avatar);
        }

        private void DrawTargets(SceneView view)
        {
            if (_poser == null) return;
            ParelPoseChangeDrawing.Scene(_poseChange, _poser.Animator);
            if (Desktop)
            {
                DrawLook();
                return;
            }
            for (int i = 0; i < _posed.targets.Length; i++)
            {
                Vector3 at = _posed.targets[i].position;
                float size = HandleUtility.GetHandleSize(at) * 0.08f;
                Handles.color = i == _selected ? Handles.selectedColor : TargetColor;
                if (Handles.Button(at, _posed.targets[i].rotation, size, size, Handles.SphereHandleCap))
                {
                    _selected = i;
                    Repaint();
                }
                Vector3 bone = _poser.Bone((ParelBodyIKPoser.Target)i).position;
                if ((bone - at).sqrMagnitude > 1e-4f) Handles.DrawDottedLine(at, bone, 3f);
            }
            if (_selected >= 0) MoveSelected();
        }

        private void MoveSelected()
        {
            Vector3 position = _posed.targets[_selected].position;
            Quaternion rotation = _posed.targets[_selected].rotation;
            Handles.Label(position, TargetNames[_selected], EditorStyles.whiteMiniLabel);
            EditorGUI.BeginChangeCheck();
            switch (UnityEditor.Tools.current)
            {
                case Tool.Rotate:
                    rotation = Handles.RotationHandle(rotation, position);
                    break;
                case Tool.Transform:
                    Handles.TransformHandle(ref position, ref rotation);
                    break;
                default:
                    position = Handles.PositionHandle(position, UnityEditor.Tools.pivotRotation == PivotRotation.Local ? rotation : Quaternion.identity);
                    break;
            }
            if (!EditorGUI.EndChangeCheck()) return;
            int target = _selected;
            Change("Move " + TargetNames[target], () => _posed.targets[target] = new Pose(position, rotation));
        }

        private void DrawLook()
        {
            Vector3 eye = _poser.Eye;
            Handles.color = TargetColor;
            Handles.DrawLine(eye, eye + _posed.look * Vector3.forward * HandleUtility.GetHandleSize(eye));
            EditorGUI.BeginChangeCheck();
            Quaternion look = Handles.RotationHandle(_posed.look, eye);
            if (EditorGUI.EndChangeCheck()) Change("Turn the look", () => _posed.look = look);
        }

        /// <summary>What the preview poses from, kept serializable so that Ctrl+Z can take a change back.</summary>
        [System.Serializable]
        private sealed class Posed
        {
            public Pose[] targets = new Pose[ParelBodyIKPoser.TargetBones.Length];
            public Quaternion look = Quaternion.identity;
            public int tracking, spineLock;
            public AnimationClip body;
        }

        private static AnimationClip StandingClip(ParelAvatarDescriptor avatar) =>
            ParelAdvancedAvatarDescriptor.For<ParelAvatarWalking>(avatar).clips
                .Where(row => row.clip != null && (row.slot == ParelAvatarWalking.LocomotionClip.Idle || row.slot == ParelAvatarWalking.LocomotionClip.Stand))
                .OrderBy(row => row.slot).Select(row => row.clip).FirstOrDefault();
    }
}
