using System;
using System.Linq;
using ParelVR.AvatarSDK;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ParelVR.SDK.Avatars.Inspectors
{
    internal sealed class ParelPreviewAvatar : IDisposable
    {
        public const HideFlags Flags = HideFlags.HideInHierarchy | HideFlags.DontSaveInEditor | HideFlags.NotEditable;

        private readonly GameObject _original;
        private readonly GameObject[] _hiddenBefore;
        private readonly Renderer[] _turnedOff;

        public ParelPreviewAvatar(ParelAvatarDescriptor avatar)
        {
            _original = avatar.gameObject;
            Transform source = _original.transform;
            Root = Object.Instantiate(_original, source.position, source.rotation);
            Root.name = _original.name + " (preview)";
            Root.transform.localScale = source.lossyScale;
            if (Root.scene != _original.scene) SceneManager.MoveGameObjectToScene(Root, _original.scene);
            foreach (Transform part in Root.GetComponentsInChildren<Transform>(true)) part.gameObject.hideFlags = Flags;
            foreach (MonoBehaviour behaviour in Root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour != null) behaviour.enabled = false;
            }
            Animator = ParelAdvancedAutoSetup.AnimatorOf(Root.GetComponent<ParelAvatarDescriptor>());

            SceneVisibilityManager visibility = SceneVisibilityManager.instance;
            _hiddenBefore = _original.GetComponentsInChildren<Transform>(true).Select(part => part.gameObject).Where(part => visibility.IsHidden(part)).ToArray();
            visibility.Hide(_original, true);
            // Hidden, a selected avatar still gets Unity's selection outline, drawn in its own unposed pose over the posed
            // copy. Turned off this way it gets none, and the flag is never saved with the scene.
            _turnedOff = _original.GetComponentsInChildren<Renderer>(true).Where(renderer => !renderer.forceRenderingOff).ToArray();
            foreach (Renderer renderer in _turnedOff) renderer.forceRenderingOff = true;
        }

        public GameObject Root { get; }
        public Animator Animator { get; }

        public void Dispose()
        {
            if (Root != null) Object.DestroyImmediate(Root);
            if (_original == null) return;
            foreach (Renderer renderer in _turnedOff)
            {
                if (renderer != null) renderer.forceRenderingOff = false;
            }
            SceneVisibilityManager.instance.Show(_original, true);
            foreach (GameObject part in _hiddenBefore)
            {
                if (part != null) SceneVisibilityManager.instance.Hide(part, false);
            }
        }

        /// <summary>True when the avatar can be copied for a preview: in a scene, with an animator (humanoid when asked), outside Play Mode.</summary>
        public static bool CanCopy(ParelAvatarDescriptor avatar, bool humanoid)
        {
            Animator animator = avatar != null ? ParelAdvancedAutoSetup.AnimatorOf(avatar) : null;
            return animator != null && (animator.isHuman || !humanoid) && avatar.gameObject.scene.IsValid() && !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        public static int SectionsVersion(ParelAvatarDescriptor avatar)
        {
            ParelAdvancedAvatarDescriptor advanced = ParelAdvancedAvatarDescriptor.Of(avatar);
            if (advanced == null) return 0;
            int version = EditorUtility.GetDirtyCount(advanced);
            foreach (ParelAvatarSection section in advanced.Sections)
            {
                if (section != null) version += EditorUtility.GetDirtyCount(section);
            }
            return version;
        }
    }
}
