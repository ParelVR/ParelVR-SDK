using ParelVR.WorldSDK;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>What the 3D Audio Rooms debugger shows, kept between sessions, and the rooms it shows them for.</summary>
    internal static class AudioRoomsDebugSettings
    {
        private const string Prefix = "ParelVR.AudioRooms.Debug.";

        internal static bool Visible { get => Get("Visible", true); set => Set("Visible", value); }
        internal static bool ShowShapes { get => Get("Shapes", true); set => Set("Shapes", value); }
        internal static bool ShowBounds { get => Get("Bounds", true); set => Set("Bounds", value); }
        internal static bool ShowOpenings { get => Get("Openings", true); set => Set("Openings", value); }
        internal static bool ShowWalls { get => Get("Walls", false); set => Set("Walls", value); }
        internal static bool ShowProbes { get => Get("Probes", false); set => Set("Probes", value); }
        internal static bool ShowSounds { get => Get("Sounds", true); set => Set("Sounds", value); }
        internal static bool HearFromSceneView { get => Get("HearFromSceneView", false); set => Set("HearFromSceneView", value); }

        internal static ParelAudioRoomsColourBy ColourBy
        {
            get => (ParelAudioRoomsColourBy)EditorPrefs.GetInt(Prefix + "ColourBy", 0);
            set => EditorPrefs.SetInt(Prefix + "ColourBy", (int)value);
        }

        /// <summary>The one room shown on its own, or -1 for all of them.</summary>
        internal static int Selected = -1;

        internal static ParelAudioRoomsBake CurrentBake { get; private set; }

        internal static ParelAudioRoomsData Current()
        {
            if (CurrentBake == null || !CurrentBake.gameObject.activeInHierarchy)
                CurrentBake = Object.FindAnyObjectByType<ParelAudioRoomsBake>();
            ParelAudioRoomsData data = CurrentBake != null ? CurrentBake.data : null;
            if (data != null && Selected >= data.zones.Length) Selected = -1;
            return data;
        }

        private static bool Get(string key, bool fallback) => EditorPrefs.GetBool(Prefix + key, fallback);

        private static void Set(string key, bool value)
        {
            EditorPrefs.SetBool(Prefix + key, value);
            SceneView.RepaintAll();
        }
    }
}
