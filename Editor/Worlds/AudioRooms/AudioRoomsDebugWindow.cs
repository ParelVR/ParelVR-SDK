using ParelVR.WorldSDK;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// 3D Audio Rooms debugger: finds the rooms, picks what the Scene view shows and how it is coloured, shows the
    /// legend, and lists the rooms (pick one to see it on its own).
    /// </summary>
    internal sealed class AudioRoomsDebugWindow : EditorWindow
    {
        private const float Edge = 12f;
        private Vector2 _scroll;

        [MenuItem("ParelVR SDK/3D Audio Rooms/Debugger")]
        private static void Open() => GetWindow<AudioRoomsDebugWindow>("3D Audio Rooms").Show();

        private void OnInspectorUpdate()
        {
            if (EditorApplication.isPlaying) Repaint();
        }

        private void OnGUI()
        {
            GUILayout.Space(Edge);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(Edge);
                using (new EditorGUILayout.VerticalScope()) Body();
                GUILayout.Space(Edge);
            }
        }

        private void Body()
        {
            ParelAudioRoomsData data = AudioRoomsDebugSettings.Current();
            Summary(data);
            GUILayout.Space(Edge);
            Layers();
            GUILayout.Space(Edge);
            Legend();
            GUILayout.Space(Edge);
            if (data != null) RoomList(data);
        }

        private static void Summary(ParelAudioRoomsData data)
        {
            string text = data == null
                ? "No rooms found yet. Set a 3D Audio component's Hearing to Rooms, then find them."
                : $"{data.zones.Length} rooms, {data.openings.Length} openings, {data.walls.Length} shared walls, {data.probes.Length} listening points";
            EditorGUILayout.LabelField(text, EditorStyles.wordWrappedLabel);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
            {
                if (!GUILayout.Button(data == null ? "Find Rooms" : "Find Rooms Again", GUILayout.Height(28f))) return;
                Debug.Log(AudioRoomsBaker.BakeOpenScenes());
                AudioRoomsDebugView.Invalidate();
                SceneView.RepaintAll();
            }
        }

        private static void Layers()
        {
            EditorGUILayout.LabelField("Scene view", EditorStyles.boldLabel);
            AudioRoomsDebugSettings.Visible = EditorGUILayout.ToggleLeft("Show the rooms", AudioRoomsDebugSettings.Visible);
            using (new EditorGUI.DisabledScope(!AudioRoomsDebugSettings.Visible))
            {
                EditorGUI.indentLevel++;
                AudioRoomsDebugSettings.ShowShapes = EditorGUILayout.ToggleLeft("Room shapes", AudioRoomsDebugSettings.ShowShapes);
                AudioRoomsDebugSettings.ShowBounds = EditorGUILayout.ToggleLeft("Room bounds and values", AudioRoomsDebugSettings.ShowBounds);
                AudioRoomsDebugSettings.ShowOpenings = EditorGUILayout.ToggleLeft("Openings and doors", AudioRoomsDebugSettings.ShowOpenings);
                AudioRoomsDebugSettings.ShowWalls = EditorGUILayout.ToggleLeft("Shared walls", AudioRoomsDebugSettings.ShowWalls);
                AudioRoomsDebugSettings.ShowProbes = EditorGUILayout.ToggleLeft("Listening points", AudioRoomsDebugSettings.ShowProbes);
                AudioRoomsDebugSettings.ShowSounds = EditorGUILayout.ToggleLeft("Sounds while playing", AudioRoomsDebugSettings.ShowSounds);
                EditorGUI.indentLevel--;
                var by = (ParelAudioRoomsColourBy)EditorGUILayout.EnumPopup("Colour by", AudioRoomsDebugSettings.ColourBy);
                if (by != AudioRoomsDebugSettings.ColourBy)
                {
                    AudioRoomsDebugSettings.ColourBy = by;
                    SceneView.RepaintAll();
                }
            }

            AudioRoomsDebugSettings.HearFromSceneView = EditorGUILayout.ToggleLeft(
                new GUIContent("Hear from the Scene view camera", "Play mode in a test scene without a player: the listener follows the Scene view camera."),
                AudioRoomsDebugSettings.HearFromSceneView);
        }

        private static void Legend()
        {
            EditorGUILayout.LabelField("Legend", EditorStyles.boldLabel);
            ParelAudioRoomsColourBy by = AudioRoomsDebugSettings.ColourBy;
            string[] ends = ParelAudioRoomsColours.RampEnds(by);
            if (ends == null)
            {
                Swatch(ParelAudioRoomsColours.Room, "Room");
                Swatch(ParelAudioRoomsColours.Outdoors, "Outdoors");
                Swatch(ParelAudioRoomsColours.Opening, "Opening");
                Swatch(ParelAudioRoomsColours.Door, "Door or window");
                Swatch(ParelAudioRoomsColours.Wall, "Shared wall");
                return;
            }

            Rect bar = GUILayoutUtility.GetRect(10f, 14f, GUILayout.ExpandWidth(true));
            for (int i = 0; i < 32; i++)
                EditorGUI.DrawRect(new Rect(bar.x + bar.width * i / 32f, bar.y, bar.width / 32f + 1f, bar.height), ParelAudioRoomsColours.Ramp(i / 31f));
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(ends[0], EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
                GUILayout.Label(ends[1], EditorStyles.miniLabel);
            }

            Swatch(ParelAudioRoomsColours.Outdoors, "Outdoors (no echo)");
        }

        private static void Swatch(Color colour, string label)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                Rect r = GUILayoutUtility.GetRect(14f, 14f, GUILayout.Width(14f));
                EditorGUI.DrawRect(r, colour);
                GUILayout.Space(6f);
                GUILayout.Label(label, EditorStyles.miniLabel);
            }
        }

        private void RoomList(ParelAudioRoomsData data)
        {
            EditorGUILayout.LabelField("Rooms", EditorStyles.boldLabel);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            if (AudioRoomsDebugSettings.Selected >= 0 && GUILayout.Button("Show every room")) Pick(data, -1);
            for (int i = 0; i < data.zones.Length; i++)
            {
                bool picked = AudioRoomsDebugSettings.Selected == i;
                string text = (picked ? "> " : "") + ParelAudioDebug.RoomLabel(i, data.zones[i]);
                if (GUILayout.Button(text, EditorStyles.label)) Pick(data, picked ? -1 : i);
            }

            EditorGUILayout.EndScrollView();
        }

        private static void Pick(ParelAudioRoomsData data, int zone)
        {
            AudioRoomsDebugSettings.Selected = zone;
            if (zone >= 0 && SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.Frame(data.zones[zone].bounds, false);
            SceneView.RepaintAll();
        }
    }
}
