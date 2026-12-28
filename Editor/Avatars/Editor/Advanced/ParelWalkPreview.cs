using System;
using System.Collections.Generic;
using System.Linq;
using ParelVR.AvatarSDK;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// Plays a Walking clip on the avatar in the Scene view over a floor moving at the game's speed for its slot, retimed
    /// as the upload plays it, so sliding feet show; and reads the speed a clip was made for off its feet.
    /// </summary>
    internal sealed class ParelWalkPreview : EditorWindow
    {
        private const float LineSpacing = 0.25f, FloorHalf = 1.5f;
        private static readonly HumanBodyBones[] Soles = { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes };

        private Animator _animator;
        private ParelAvatarWalking _walking;
        private int _row, _measuredRow = -1;
        private bool _playing, _asMade, _ownsMode;
        private double _started;
        private Vector3 _travel;
        private ParelSectionEdits _edits;

        public static void Open(ParelAvatarDescriptor avatar, ParelAvatarWalking walking)
        {
            var window = GetWindow<ParelWalkPreview>(true, "Walk preview");
            window.Stop();
            window._animator = ParelAdvancedAutoSetup.AnimatorOf(avatar);
            window._walking = walking;
            window._measuredRow = -1;
        }

        private void OnEnable()
        {
            _edits = new ParelSectionEdits(Sections);
            SceneView.duringSceneGui += DrawFloor;
            EditorApplication.update += Tick;
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= DrawFloor;
            EditorApplication.update -= Tick;
            Stop();
            _edits.Dispose();
        }

        private void OnGUI()
        {
            int[] rows = _animator == null || _walking == null ? Array.Empty<int>() : Enumerable.Range(0, _walking.clips.Count).Where(Moving).ToArray();
            if (rows.Length == 0)
            {
                EditorGUILayout.HelpBox("Open it from an avatar's Walking section that has clips for moving slots.", MessageType.Info);
                return;
            }
            int pick = EditorGUILayout.Popup("Clip", Mathf.Max(0, Array.IndexOf(rows, _row)), rows.Select(i => $"{_walking.clips[i].slot}: {_walking.clips[i].clip.name}").ToArray());
            _row = rows[pick];
            if (_measuredRow != _row) Measure();

            ParelAvatarWalking.ClipOverride row = _walking.clips[_row];
            EditorGUILayout.LabelField("Game speed", $"{ParelAvatarWalking.GameSpeed(row.slot):0.##} m/s");
            EditorGUILayout.LabelField("Made for", row.madeFor > 0f ? $"{row.madeFor:0.##} m/s: the upload plays it {ParelAvatarWalking.Retiming(row):0.##}x as fast" : "not set: played as it is");
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Its feet move at", $"{_travel.magnitude:0.##} m/s");
                if (GUILayout.Button(new GUIContent("Use", "Set Made for to the speed its feet move at."), GUILayout.Width(60f))) UseMeasured(row);
            }
            _asMade = EditorGUILayout.Toggle(new GUIContent("Play as made", "Off: retimed, as the upload plays it."), _asMade);
            if (GUILayout.Button(_playing ? "Stop" : "Play in the Scene view"))
            {
                if (_playing) Stop();
                else Play();
            }
            if (_playing) _edits.Draw();
        }

        private bool Moving(int row) => _walking.clips[row].clip != null && ParelAvatarWalking.GameSpeed(_walking.clips[row].slot) > 0f;

        private void UseMeasured(ParelAvatarWalking.ClipOverride row)
        {
            Undo.RecordObject(_walking, "Walking clip speed");
            row.madeFor = (float)Math.Round(_travel.magnitude, 2);
            _walking.clips[_row] = row;
            EditorUtility.SetDirty(_walking);
        }

        private void Play()
        {
            _ownsMode = !AnimationMode.InAnimationMode();
            if (_ownsMode) AnimationMode.StartAnimationMode();
            _started = EditorApplication.timeSinceStartup;
            _playing = true;
            _edits.Remember();
        }

        private void Stop()
        {
            if (_playing && _ownsMode && AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
            _playing = _ownsMode = false;
            SceneView.RepaintAll();
        }

        private IEnumerable<ParelAvatarSection> Sections()
        {
            yield return _walking;
        }

        private float Elapsed => (float)(EditorApplication.timeSinceStartup - _started);

        private void Tick()
        {
            if (!_playing) return;
            if (_animator == null || _walking == null || _row >= _walking.clips.Count || !Moving(_row) || !AnimationMode.InAnimationMode())
            {
                Stop();
                Repaint();
                return;
            }
            _edits.Check(this);
            ParelAvatarWalking.ClipOverride row = _walking.clips[_row];
            float rate = (_asMade ? 1f : ParelAvatarWalking.Retiming(row)) * _walking.MovePlayback;
            Sample(_animator.gameObject, row.clip, Elapsed * rate % row.clip.length);
            SceneView.RepaintAll();
        }

        private static void Sample(GameObject target, AnimationClip clip, float time)
        {
            AnimationMode.BeginSampling();
            AnimationMode.SampleAnimationClip(target, clip, time);
            AnimationMode.EndSampling();
        }

        private void DrawFloor(SceneView view)
        {
            if (!_playing || _animator == null || _travel.sqrMagnitude < 1e-6f) return;
            Transform root = _animator.transform;
            Vector3 along = root.TransformDirection(_travel.normalized);
            Vector3 across = Vector3.Cross(Vector3.up, along).normalized * FloorHalf;
            float shift = Elapsed * ParelAvatarWalking.GameSpeed(_walking.clips[_row].slot) % LineSpacing;
            Handles.color = new Color(1f, 1f, 1f, 0.6f);
            for (float d = -FloorHalf - shift; d < FloorHalf; d += LineSpacing)
            {
                if (d < -FloorHalf) continue;
                Vector3 line = root.position + along * d;
                Handles.DrawLine(line - across, line + across);
            }
        }

        private void Measure()
        {
            _measuredRow = _row;
            _travel = FeetVelocity(_animator, _walking.clips[_row].clip);
        }

        /// <summary>
        /// The body's ground velocity in the avatar's space, read off the planted heel or ball as it slides back under the
        /// hips over one cycle: right for clips walking in place and for clips that move the body.
        /// </summary>
        internal static Vector3 FeetVelocity(Animator animator, AnimationClip clip)
        {
            if (animator == null || !animator.isHuman || clip == null || clip.length <= 0f) return Vector3.zero;
            Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            Transform[] soles = Soles.Select(animator.GetBoneTransform).Where(t => t != null).ToArray();
            if (hips == null || soles.Length < 2) return Vector3.zero;

            bool started = !AnimationMode.InAnimationMode();
            if (started) AnimationMode.StartAnimationMode();
            try
            {
                int steps = Mathf.Clamp(Mathf.CeilToInt(clip.length * 60f), 30, 600);
                var at = new Vector3[soles.Length, steps + 1];
                for (int i = 0; i <= steps; i++)
                {
                    Sample(animator.gameObject, clip, clip.length * i / steps);
                    for (int p = 0; p < soles.Length; p++) at[p, i] = soles[p].position - hips.position;
                }
                Vector3 back = Vector3.zero, slid = Vector3.zero;
                for (int i = 0; i < steps; i++) back += Moved(at, Lowest(at, i), i);
                back.Normalize();
                for (int i = 0; i < steps; i++) slid += Moved(at, Planted(at, back, i), i);
                return animator.transform.InverseTransformDirection(-slid / clip.length);
            }
            finally
            {
                if (started) AnimationMode.StopAnimationMode();
            }
        }

        private static Vector3 Moved(Vector3[,] at, int sole, int step) => Vector3.ProjectOnPlane(at[sole, step + 1] - at[sole, step], Vector3.up);

        private static int Lowest(Vector3[,] at, int step)
        {
            int lowest = 0;
            for (int p = 1; p < at.GetLength(0); p++)
            {
                if (at[p, step].y < at[lowest, step].y) lowest = p;
            }
            return lowest;
        }

        /// <summary>The sole sliding back fastest: the one on the ground, heel or ball.</summary>
        private static int Planted(Vector3[,] at, Vector3 back, int step)
        {
            int planted = 0;
            for (int p = 1; p < at.GetLength(0); p++)
            {
                if (Vector3.Dot(Moved(at, p, step), back) > Vector3.Dot(Moved(at, planted, step), back)) planted = p;
            }
            return planted;
        }
    }
}
