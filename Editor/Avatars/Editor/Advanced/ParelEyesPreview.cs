using System.Collections.Generic;
using ParelVR.AvatarSDK;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// Moves the avatar's eyes in the Scene view the way the game does, toward a target you drag: Eye Look looking around
    /// and at it as at another player's face, or an eye tracker aiming them at it; both kinds of eyelids blink.
    /// </summary>
    internal sealed class ParelEyesPreview : EditorWindow
    {
        private const double StepInterval = 1.0 / 60.0, PaintInterval = 1.0 / 30.0;
        private const float TargetDistance = 1f;
        private static readonly Color TargetColor = new Color(0.35f, 0.8f, 1f);
        private static readonly Color AwayColor = new Color(0.6f, 0.6f, 0.6f);
        private static readonly Color ReachColor = new Color(1f, 1f, 1f, 0.25f);
        private static readonly GUIContent FollowLabel = new GUIContent("Eyes follow",
            "Eye Look: the eyes look around and, by chance, at the target as at another player's face. Eye tracker: the target is where you look, as an eye tracking app reports it.");
        private static readonly GUIContent[] Follows = { new GUIContent("Eye Look"), new GUIContent("Eye tracker") };
        private static readonly GUIContent ClosedLabel = new GUIContent("Tracked eyelids closed", "How closed the tracker says your eyelids are. The section's Tracked eyelids move picks what it closes.");
        private static readonly GUIContent UseLabel = new GUIContent("Use", "Set the section's Left and Right and Up and Down turns to how far your poses turn the eyes.");

        private readonly Looked _looked = new Looked();
        private ParelPreviewUndo _undo;
        private ParelSectionEdits _edits;
        private ParelAvatarDescriptor _avatar;
        private ParelPreviewEyes _eyes;
        private int _version;
        private bool _toolsWereHidden;
        private double _started, _stepped, _painted;

        public static void Open(ParelAvatarDescriptor avatar)
        {
            var window = GetWindow<ParelEyesPreview>(true, "Eyes preview");
            window.Stop();
            window._avatar = avatar;
            window._looked.follow = avatar.CustomEyeLook ? 0 : 1;
            window.Begin();
        }

        private bool Tracked => _looked.follow == 1;
        private float Now => (float)(EditorApplication.timeSinceStartup - _started);

        private bool CanPreview => ParelPreviewAvatar.CanCopy(_avatar, true);

        private void OnEnable()
        {
            _undo = new ParelPreviewUndo(_looked, Restored);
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
                    ? "The eyes preview runs outside Play Mode."
                    : "Open it from the Eyes & Blinking section of a humanoid avatar in a scene.", MessageType.Info);
                return;
            }
            EditorGUI.BeginChangeCheck();
            int follow = EditorGUILayout.Popup(FollowLabel, _looked.follow, Follows);
            float closed = follow == 1 ? EditorGUILayout.Slider(ClosedLabel, _looked.trackedClosed, 0f, 1f) : _looked.trackedClosed;
            if (EditorGUI.EndChangeCheck()) _undo.Change("Eyes preview settings", () => Set(follow, closed));
            EditorGUILayout.LabelField("Drag the target in the Scene view.", EditorStyles.wordWrappedMiniLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(_eyes == null))
                {
                    if (GUILayout.Button("Reset target")) _undo.Change("Reset the eyes' target", ResetTarget);
                }
                if (GUILayout.Button(_eyes != null ? "Stop" : "Start in the Scene view"))
                {
                    if (_eyes != null) Stop();
                    else Begin();
                }
            }
            if (_eyes != null) ParelEyesPreviewText.Status(_eyes, _looked.target, Tracked, Now);
            if (_eyes != null) _edits.Draw();
            PoseTurns();
        }

        private void PoseTurns()
        {
            if (!ParelEyePoseTurns.Measure(_avatar, out Vector4 turns)) return;
            ParelAvatarEyes section = ParelAdvancedAvatarDescriptor.For<ParelAvatarEyes>(_avatar);
            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Poses turn the eyes", $"{turns.x:0}° left, {turns.y:0}° right, {turns.z:0}° up, {turns.w:0}° down");
                using (new EditorGUI.DisabledScope(section == ParelAvatarSection.Game<ParelAvatarEyes>() || !ParelEyePoseTurns.CanUse(turns)))
                {
                    if (GUILayout.Button(UseLabel, GUILayout.Width(60f))) ParelEyePoseTurns.Use(section, turns);
                }
            }
            EditorGUILayout.LabelField($"The section turns them {section.PoseSideways:0.#}° sideways and {section.PoseUpDown:0.#}° up and down.", EditorStyles.wordWrappedMiniLabel);
        }

        private void Begin()
        {
            if (!CanPreview) return;
            _started = _stepped = EditorApplication.timeSinceStartup;
            _eyes = new ParelPreviewEyes(_avatar, 0f);
            _version = Version();
            ResetTarget();
            _toolsWereHidden = UnityEditor.Tools.hidden;
            UnityEditor.Tools.hidden = true;
            _edits.Remember();
            _undo.Begin();
        }

        private void Stop()
        {
            if (_eyes == null) return;
            _undo.End();
            _eyes.Dispose();
            _eyes = null;
            UnityEditor.Tools.hidden = _toolsWereHidden;
            SceneView.RepaintAll();
        }

        private void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode) Stop();
        }

        private void Set(int follow, float closed)
        {
            _looked.follow = follow;
            _looked.trackedClosed = closed;
        }

        private void Restored()
        {
            SceneView.RepaintAll();
            Repaint();
        }

        private void ResetTarget() => _looked.target = _eyes.EyesMiddle + _eyes.Facing * Vector3.forward * TargetDistance;

        /// <summary>Descriptor, slot and Points &amp; Anchors edits start the preview again on a fresh copy; other sections apply as they change.</summary>
        private int Version()
        {
            int version = EditorUtility.GetDirtyCount(_avatar);
            ParelAdvancedAvatarDescriptor advanced = ParelAdvancedAvatarDescriptor.Of(_avatar);
            if (advanced == null) return version;
            return version + EditorUtility.GetDirtyCount(advanced) + EditorUtility.GetDirtyCount(ParelAdvancedAvatarDescriptor.For<ParelAvatarPoints>(_avatar));
        }

        /// <summary>The sections the eyes read, whose edits the window names.</summary>
        private IEnumerable<ParelAvatarSection> Sections()
        {
            yield return ParelAdvancedAvatarDescriptor.For<ParelAvatarEyes>(_avatar);
            yield return ParelAdvancedAvatarDescriptor.For<ParelAvatarPoints>(_avatar);
        }

        private void Tick()
        {
            if (_eyes == null) return;
            if (!CanPreview)
            {
                Stop();
                Repaint();
                return;
            }
            double now = EditorApplication.timeSinceStartup;
            if (now - _stepped < StepInterval) return;
            float deltaTime = (float)(now - _stepped);
            _stepped = now;
            int version = Version();
            if (version != _version)
            {
                _version = version;
                _eyes.Dispose();
                _eyes = new ParelPreviewEyes(_avatar, Now);
            }
            _edits.Check(this);
            _eyes.Step(Now, deltaTime, _looked.target, Tracked, _looked.trackedClosed);
            SceneView.RepaintAll();
            if (now - _painted < PaintInterval) return;
            _painted = now;
            Repaint();
        }

        private void DrawScene(SceneView view)
        {
            if (_eyes == null) return;
            if (!Tracked && _eyes.UsesEyeLook) DrawReach();
            Handles.color = TargetColor;
            float length = Vector3.Distance(_eyes.EyesMiddle, _looked.target);
            for (int eye = 0; eye < 2; eye++)
            {
                if (_eyes.Gaze(eye, out Vector3 from, out Vector3 direction)) Handles.DrawLine(from, from + direction * length, 2f);
            }
            DrawTarget();
        }

        private void DrawReach()
        {
            ParelAvatarEyes section = _eyes.Section;
            if (_eyes.Head == null || section.FaceDistance <= 0f) return;
            Vector3 head = _eyes.Head.position, up = _eyes.Facing * Vector3.up, ahead = _eyes.Facing * Vector3.forward;
            float angle = Mathf.Min(section.FaceAngle, 180f);
            Vector3 edge = Quaternion.AngleAxis(-angle, up) * ahead;
            Handles.color = ReachColor;
            Handles.DrawWireArc(head, up, edge, angle * 2f, section.FaceDistance);
            if (angle >= 180f) return;
            Handles.DrawLine(head, head + edge * section.FaceDistance);
            Handles.DrawLine(head, head + Quaternion.AngleAxis(angle, up) * ahead * section.FaceDistance);
        }

        private void DrawTarget()
        {
            Handles.color = Tracked || _eyes.InReach(_looked.target) ? TargetColor : AwayColor;
            if (Event.current.type == EventType.Repaint)
            {
                float size = HandleUtility.GetHandleSize(_looked.target) * 0.08f;
                Handles.SphereHandleCap(0, _looked.target, Quaternion.identity, size, EventType.Repaint);
            }
            Handles.Label(_looked.target, Tracked ? "Gaze" : "Face", EditorStyles.whiteMiniLabel);
            EditorGUI.BeginChangeCheck();
            Vector3 moved = Handles.PositionHandle(_looked.target, UnityEditor.Tools.pivotRotation == PivotRotation.Local ? _eyes.Facing : Quaternion.identity);
            if (EditorGUI.EndChangeCheck()) _undo.Change("Move the eyes' target", () => _looked.target = moved);
        }

        /// <summary>Where and how the eyes look, kept serializable so that Ctrl+Z can take a change back.</summary>
        [System.Serializable]
        private sealed class Looked
        {
            public Vector3 target;
            public int follow;
            public float trackedClosed;
        }
    }
}
