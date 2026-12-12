using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Play mode in a test scene without a player: moves the scene's AudioListener with the Scene view camera, so the
    /// rooms can be heard while flying around them.
    /// </summary>
    [InitializeOnLoad]
    internal static class AudioRoomsDebugListener
    {
        private static AudioListener _listener;

        static AudioRoomsDebugListener() => EditorApplication.update += Follow;

        private static void Follow()
        {
            if (!EditorApplication.isPlaying || EditorApplication.isPaused || !AudioRoomsDebugSettings.HearFromSceneView) return;
            SceneView view = SceneView.lastActiveSceneView;
            if (view == null || view.camera == null) return;
            if (_listener == null || !_listener.isActiveAndEnabled) _listener = Enabled();
            if (_listener == null) return;
            Transform eye = view.camera.transform;
            _listener.transform.SetPositionAndRotation(eye.position, eye.rotation);
        }

        /// <summary>The listener Unity hears from; a player rig can leave other, disabled ones in the scene.</summary>
        private static AudioListener Enabled()
        {
#if UNITY_6000_4_OR_NEWER
            AudioListener[] all = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude);
#else
            AudioListener[] all = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#endif
            foreach (AudioListener l in all)
                if (l.isActiveAndEnabled) return l;
            return null;
        }
    }
}
