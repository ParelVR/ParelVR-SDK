using System;
using System.Collections.Generic;
using System.Linq;
using ParelVR.AvatarSDK;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// Shows a section edit's effect: in the Scene view the pose from before it as a faint ghost and the bones it turned
    /// lit on the live pose, the most turned thickest and named; in the preview window the "Picked up" and "Moved" lines.
    /// </summary>
    internal static class ParelPoseChangeDrawing
    {
        private const float GhostWidth = 2f, LitWidth = 3f, LitExtra = 3f, JointSize = 0.05f;
        private static readonly Color Ghost = new Color(1f, 1f, 1f, 0.45f);
        private static readonly Color Lit = new Color32(255, 196, 64, 255);
        private static readonly GUIContent RunsLabel = new GUIContent("Settings it runs",
            "The section settings this preview runs. The game applies the others in its own drivers, which the SDK doesn't have, so only the game shows them.");
        private static readonly GUIContent MovedLabel = new GUIContent("Moved",
            "What the last section edit moved in this pose, compared at the same moment. For a few seconds the Scene view shows the pose from before it as a ghost and lights the bones it turned.");

        public static void Scene(ParelPoseChange change, Animator animator)
        {
            float strength = change.Strength;
            if (strength <= 0f || animator == null || Event.current.type != EventType.Repaint) return;
            CompareFunction zTest = Handles.zTest;
            Handles.zTest = CompareFunction.Always;
            DrawGhost(change, strength);
            DrawMoved(change, animator, strength);
            Handles.zTest = zTest;
        }

        /// <summary>The window's lines; <paramref name="runs"/> tells the settings the preview runs from those only the game runs.</summary>
        public static void Window(ParelPoseChange change, ParelSectionEdits edits, Func<ParelSettingSpec, bool> runs)
        {
            edits.Draw();
            if (edits.Text == null || !change.Known) return;
            ParelSettingSpec setting = edits.Setting;
            bool gameOnly = setting != null && !runs(setting);
            string moved = gameOnly ? $"Nothing: the preview doesn't run {setting.Label}, only the game does" : change.Text;
            EditorGUILayout.LabelField(MovedLabel, new GUIContent(moved), EditorStyles.wordWrappedLabel);
            if (gameOnly || setting == null || change.MovedBones.Count > 0) return;
            EditorGUILayout.LabelField($"{setting.Label}: {setting.Help}", EditorStyles.wordWrappedMiniLabel);
        }

        /// <summary>A folded list of the section settings the preview runs; returns whether it is open.</summary>
        public static bool RunSettings(bool open, IEnumerable<ParelSettingSpec> runs)
        {
            open = EditorGUILayout.Foldout(open, RunsLabel, true);
            if (open) EditorGUILayout.LabelField(string.Join(", ", runs.Select(setting => setting.Label)) + ".", EditorStyles.wordWrappedMiniLabel);
            return open;
        }

        private static void DrawGhost(ParelPoseChange change, float strength)
        {
            Handles.color = Faded(Ghost, strength);
            for (int bone = 0; bone < ParelPoseChange.BoneCount; bone++)
            {
                int parent = change.Parent(bone);
                if (parent >= 0) Handles.DrawAAPolyLine(GhostWidth, change.PlaceBefore(parent), change.PlaceBefore(bone));
            }
        }

        private static void DrawMoved(ParelPoseChange change, Animator animator, float strength)
        {
            IReadOnlyList<ParelPoseChange.Moved> moved = change.MovedBones;
            if (moved.Count == 0) return;
            float most = Mathf.Max(moved[0].Size, 1e-3f);
            Handles.color = Faded(Lit, strength);
            foreach (ParelPoseChange.Moved bone in moved) DrawBone(change, animator, bone.Bone, LitWidth + LitExtra * bone.Size / most);
            Transform top = animator.GetBoneTransform(moved[0].Bone);
            if (top != null) Handles.Label(top.position, $"{ParelLimitsPreviewText.Name(moved[0].Bone)} {moved[0].Amount}", EditorStyles.whiteMiniLabel);
        }

        /// <summary>A lit bone: its joint, and a line to each human bone it carries.</summary>
        private static void DrawBone(ParelPoseChange change, Animator animator, HumanBodyBones bone, float width)
        {
            Transform joint = animator.GetBoneTransform(bone);
            if (joint == null) return;
            Vector3 at = joint.position;
            Handles.SphereHandleCap(0, at, Quaternion.identity, HandleUtility.GetHandleSize(at) * JointSize, EventType.Repaint);
            for (int child = 0; child < ParelPoseChange.BoneCount; child++)
            {
                Transform end = change.Parent(child) == (int)bone ? animator.GetBoneTransform((HumanBodyBones)child) : null;
                if (end != null) Handles.DrawAAPolyLine(width, at, end.position);
            }
        }

        private static Color Faded(Color colour, float strength) => new Color(colour.r, colour.g, colour.b, colour.a * strength);
    }
}
