using System.Collections.Generic;
using System.Linq;
using ParelVR.AvatarSDK;
using PVR.Avatar;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// Turns the avatar's limited bones in the Scene view to show where the game's rotation limits stop them, with its
    /// hands in a controller gesture shaped by the finger ranges.
    /// </summary>
    internal sealed class ParelLimitsPreview : EditorWindow
    {
        private const double CheckInterval = 0.2;
        private static readonly GUIContent BoneLabel = new GUIContent("Bone", "The limited bone the handle turns. Clicking a joint in the Scene view picks it too.");
        private static readonly GUIContent HandsLabel = new GUIContent("Hands make", "A controller gesture, shaped by the section's finger ranges as the game shapes it.");
        private static readonly GUIContent[] Gestures = new[] { new GUIContent("Nothing (T-pose)") }
            .Concat(Enumerable.Range(0, PVRGestureShapes.Count).Select(g => new GUIContent(ObjectNames.NicifyVariableName(((ParelAvatarHands.ShapeFor)g).ToString()))))
            .ToArray();

        private ParelAvatarDescriptor _avatar;
        private ParelLimitsPoser _poser;
        private GUIContent[] _bones = new GUIContent[0];
        private readonly ParelLimitsPose _pose = new ParelLimitsPose();
        private readonly ParelPoseChange _poseChange = new ParelPoseChange();
        private ParelPreviewUndo _undo;
        private ParelSectionEdits _edits;
        private int _selected, _version, _live;
        private bool _toolsWereHidden, _runsShown;
        private double _checked;

        public static void Open(ParelAvatarDescriptor avatar)
        {
            var window = GetWindow<ParelLimitsPreview>(true, "Rotation limits preview");
            window.Stop();
            window._avatar = avatar;
            window.Begin();
        }

        private bool CanPreview => ParelPreviewAvatar.CanCopy(_avatar, true);

        private void OnEnable()
        {
            _undo = new ParelPreviewUndo(_pose, Restored);
            _edits = new ParelSectionEdits(Sections);
            SceneView.duringSceneGui += DrawScene;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= DrawScene;
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            Stop();
            _edits.Dispose();
        }

        private void OnGUI()
        {
            if (!CanPreview)
            {
                EditorGUILayout.HelpBox(EditorApplication.isPlayingOrWillChangePlaymode
                    ? "The rotation limits preview runs outside Play Mode."
                    : "Open it from the Rotation Limits section of a humanoid avatar in a scene.", MessageType.Info);
                return;
            }
            if (_poser != null) PickBone();
            EditorGUI.BeginChangeCheck();
            int gesture = EditorGUILayout.Popup(HandsLabel, _pose.gesture + 1, Gestures) - 1;
            if (EditorGUI.EndChangeCheck()) Changed("Hands make " + Gestures[gesture + 1].text, () => SetGesture(gesture));
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(_poser == null))
                {
                    if (GUILayout.Button("Reset pose")) Changed("Reset pose", _poser.ResetPose);
                }
                if (GUILayout.Button(_poser != null ? "Stop" : "Pose in the Scene view"))
                {
                    if (_poser != null) Stop();
                    else Begin();
                }
            }
            if (_poser != null) ParelLimitsPreviewText.Status(_poser, _selected);
            if (_poser != null) ParelPoseChangeDrawing.Window(_poseChange, _edits, ParelLimitsPoser.Runs);
            _runsShown = ParelPoseChangeDrawing.RunSettings(_runsShown, ParelLimitsPoser.RunSettings);
        }

        private void PickBone()
        {
            if (_bones.Length == 0)
            {
                EditorGUILayout.HelpBox("This section limits no bones yet. Add rows to its bone limits to turn them here.", MessageType.Info);
                return;
            }
            EditorGUI.BeginChangeCheck();
            _selected = EditorGUILayout.Popup(BoneLabel, _selected, _bones);
            if (EditorGUI.EndChangeCheck()) SceneView.RepaintAll();
            EditorGUILayout.LabelField("Turn it with the handle in the Scene view: it stops where the game stops it.", EditorStyles.wordWrappedMiniLabel);
        }

        private void Changed(string name, System.Action change)
        {
            _undo.Change(name, change);
            Forget();
            SceneView.RepaintAll();
        }

        private void Restored()
        {
            Forget();
            Refresh(ParelSectionEdits.Found.Nothing);
        }

        /// <summary>The preview's own state changed, so the last edit's comparison no longer holds.</summary>
        private void Forget()
        {
            _poseChange.Clear();
            _edits.EndEdit();
        }

        private void SetGesture(int gesture)
        {
            _pose.gesture = gesture;
            _poser?.Reshape();
        }

        private void Begin()
        {
            if (!CanPreview) return;
            _pose.ClearTurns();
            _poser = new ParelLimitsPoser(_avatar, _pose);
            _version = Version();
            _live = Live();
            Names();
            _edits.Remember();
            _poseChange.Clear();
            _undo.Begin();
            _toolsWereHidden = UnityEditor.Tools.hidden;
            UnityEditor.Tools.hidden = true;
            SceneView.RepaintAll();
        }

        private void Stop()
        {
            if (_poser == null) return;
            _undo.End();
            _poser.Dispose();
            _poser = null;
            UnityEditor.Tools.hidden = _toolsWereHidden;
            SceneView.RepaintAll();
        }

        private void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode) Stop();
        }

        private void Names()
        {
            PVRBoneLimitSet limits = _poser.Limits;
            _bones = Enumerable.Range(0, limits?.Count ?? 0).Select(i => new GUIContent(ParelLimitsPreviewText.Name(limits.Frame(i).Human))).ToArray();
            _selected = Mathf.Clamp(_selected, 0, Mathf.Max(0, _bones.Length - 1));
        }

        /// <summary>Descriptor and slot edits start the preview again on a fresh copy.</summary>
        private int Version()
        {
            int version = EditorUtility.GetDirtyCount(_avatar);
            ParelAdvancedAvatarDescriptor advanced = ParelAdvancedAvatarDescriptor.Of(_avatar);
            return advanced == null ? version : version + EditorUtility.GetDirtyCount(advanced);
        }

        /// <summary>Rotation Limits and Hands edits apply to the running preview.</summary>
        private int Live() => EditorUtility.GetDirtyCount(ParelAdvancedAvatarDescriptor.For<ParelAvatarLimits>(_avatar))
            + EditorUtility.GetDirtyCount(ParelAdvancedAvatarDescriptor.For<ParelAvatarHands>(_avatar));

        /// <summary>The sections the poser reads, whose edits the window names.</summary>
        private IEnumerable<ParelAvatarSection> Sections()
        {
            yield return ParelAdvancedAvatarDescriptor.For<ParelAvatarLimits>(_avatar);
            yield return ParelAdvancedAvatarDescriptor.For<ParelAvatarHands>(_avatar);
        }

        private void Tick()
        {
            if (_poser == null) return;
            if (_poseChange.Fading) SceneView.RepaintAll();
            if (!CanPreview)
            {
                Stop();
                Repaint();
                return;
            }
            double now = EditorApplication.timeSinceStartup;
            if (now - _checked < CheckInterval) return;
            _checked = now;
            ParelSectionEdits.Found found = _edits.Check(this);
            if (Version() != _version) Restart();
            else if (found != ParelSectionEdits.Found.Nothing || Live() != _live) Refresh(found);
        }

        private void Restart()
        {
            Stop();
            Begin();
            Repaint();
        }

        /// <summary>Takes section edits into the running preview; for an edit the window can name, compares the pose before and after it.</summary>
        private void Refresh(ParelSectionEdits.Found found)
        {
            if (found == ParelSectionEdits.Found.First) _poseChange.Before(_poser.Animator, 0f);
            _live = Live();
            _poser.Rebuild();
            if (found != ParelSectionEdits.Found.Nothing) _poseChange.After(_poser.Animator);
            Names();
            SceneView.RepaintAll();
            Repaint();
        }

        private void DrawScene(SceneView view)
        {
            if (_poser == null) return;
            ParelPoseChangeDrawing.Scene(_poseChange, _poser.Animator);
            PVRBoneLimitSet limits = _poser.Limits;
            if (limits == null) return;
            for (int i = 0; i < limits.Count; i++)
            {
                if (Event.current.type == EventType.Repaint) ParelLimitsDrawing.Joint(_poser, i);
                if (i != _selected) PickButton(limits, i);
            }
            TurnSelected(limits);
        }

        private void PickButton(PVRBoneLimitSet limits, int joint)
        {
            Vector3 at = limits.Frame(joint).Bone.position;
            float size = HandleUtility.GetHandleSize(at) * 0.06f;
            Handles.color = limits.AtLimit(joint) ? ParelLimitsDrawing.Held : ParelLimitsDrawing.Free;
            if (!Handles.Button(at, Quaternion.identity, size, size, Handles.SphereHandleCap)) return;
            _selected = joint;
            Repaint();
        }

        private void TurnSelected(PVRBoneLimitSet limits)
        {
            if (_selected >= limits.Count) return;
            Vector3 at = limits.Frame(_selected).Bone.position;
            Handles.Label(at, _bones[_selected], EditorStyles.whiteMiniLabel);
            EditorGUI.BeginChangeCheck();
            Quaternion turned = Handles.RotationHandle(_poser.Asked(_selected), at);
            if (!EditorGUI.EndChangeCheck()) return;
            int joint = _selected;
            Changed("Turn " + _bones[joint].text, () => _poser.Ask(joint, turned));
            Repaint();
        }
    }
}
