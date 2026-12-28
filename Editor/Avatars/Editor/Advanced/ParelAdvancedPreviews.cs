using System.Collections.Generic;
using ParelVR.AvatarSDK;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>The previews a section's slot offers in the descriptor inspector: the walk, Body IK, lip sync, eyes and rotation limits previews, and who sees which part.</summary>
    internal static class ParelAdvancedPreviews
    {
        private static readonly GUIContent[] Views =
        {
            new GUIContent("Everything"), new GUIContent("Your own view"), new GUIContent("Others' view"), new GUIContent("Your mirrors and photos"),
        };
        private static readonly GUIContent ViewLabel = new GUIContent("Scene view shows", "Hides, in the Scene view only, the parts that view doesn't draw. In your own view Head Chop hides the head as well.");
        private static readonly Dictionary<Renderer, ParelAvatarAppearance.Part> Parts = new Dictionary<Renderer, ParelAvatarAppearance.Part>();
        private static int _view, _viewAvatar;

        public static void Draw(ParelAvatarSection section, ParelAvatarDescriptor avatar)
        {
            if (avatar == null) return;
            if (section is ParelAvatarWalking walking
                && GUILayout.Button(new GUIContent("Walk preview", "Play a clip in the Scene view over a floor moving at the game's speed."), EditorStyles.miniButton))
            {
                ParelWalkPreview.Open(avatar, walking);
            }
            if (OpensBodyIK(section, avatar)
                && GUILayout.Button(new GUIContent("Body IK preview", "Pose the avatar in the Scene view with the game's full-body solver: drag tracker targets, or look around as on desktop."), EditorStyles.miniButton))
            {
                ParelBodyIKPreview.Open(avatar);
            }
            if (section is ParelAvatarLipSync
                && GUILayout.Button(new GUIContent("Lip sync preview", "Move the avatar's mouth in the Scene view with a clip or your microphone, as the game moves it."), EditorStyles.miniButton))
            {
                ParelLipSyncPreview.Open(avatar);
            }
            if (section is ParelAvatarEyes
                && GUILayout.Button(new GUIContent("Eyes preview", "Move the avatar's eyes in the Scene view toward a target you drag, with Eye Look or an eye tracker, as the game moves them, and watch the eyelids blink."), EditorStyles.miniButton))
            {
                ParelEyesPreview.Open(avatar);
            }
            if (section is ParelAvatarLimits
                && GUILayout.Button(new GUIContent("Rotation limits preview", "Turn the avatar's limited bones in the Scene view to see where the game's limits stop them, with its hands in a controller gesture through the finger ranges."), EditorStyles.miniButton))
            {
                ParelLimitsPreview.Open(avatar);
            }
            if (!(section is ParelAvatarAppearance appearance)) return;
            int shown = _viewAvatar == avatar.GetHashCode() ? _view : 0;
            int view = EditorGUILayout.Popup(ViewLabel, shown, Views);
            if (view == shown) return;
            _view = view;
            _viewAvatar = avatar.GetHashCode();
            Show(appearance, ParelAdvancedAutoSetup.AnimatorOf(avatar), view);
        }

        private static void Show(ParelAvatarAppearance appearance, Animator animator, int view)
        {
            if (animator == null) return;
            appearance.Resolve(animator, Parts);
            foreach (KeyValuePair<Renderer, ParelAvatarAppearance.Part> part in Parts)
            {
                if (Hidden(part.Value, view)) SceneVisibilityManager.instance.Hide(part.Key.gameObject, false);
                else SceneVisibilityManager.instance.Show(part.Key.gameObject, false);
            }
            Parts.Clear();
        }

        private static bool Hidden(ParelAvatarAppearance.Part part, int view) => view switch
        {
            1 => part.seenBy == ParelAvatarAppearance.SeenBy.OnlyOthers || part.hideInFirstPerson,
            2 => part.seenBy == ParelAvatarAppearance.SeenBy.OnlyMe,
            3 => part.seenBy == ParelAvatarAppearance.SeenBy.OnlyOthers || part.hideInMirrorsAndPhotos,
            _ => false,
        };

        private static bool OpensBodyIK(ParelAvatarSection section, ParelAvatarDescriptor avatar)
        {
            if (section is ParelAvatarBodyIK) return true;
            ParelAdvancedAvatarDescriptor advanced = ParelAdvancedAvatarDescriptor.Of(avatar);
            return section is ParelAvatarHeadNeck && (advanced == null || advanced.bodyIK == null);
        }
    }
}
