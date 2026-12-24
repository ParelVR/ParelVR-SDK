using System.IO;
using ParelVR.WorldSDK;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// The 3D Audio Zone and Single Object as Unity draws them, with a Sound Preset under the script that sets the four
    /// values of how strong the effect is at once, and a New button beside an empty Rooms Settings.
    /// </summary>
    [CustomEditor(typeof(ParelRaycastAudio), true)]
    [CanEditMultipleObjects]
    internal sealed class ParelRaycastAudioInspector : Editor
    {
        private static readonly string[] Shaping = { "wallStrength", "quietestBehindWalls", "echoAmount", "roomLeak" };

        private static readonly (string Name, float[] Values)[] Presets =
        {
            ("Realistic", new[] { 1f, -36f, 1f, 1f }),
            ("Gentle", new[] { 0.6f, -24f, 0.7f, 1.3f }),
            ("Heavy", new[] { 1.5f, -48f, 1.3f, 0.7f }),
        };

        private static readonly GUIContent PresetLabel = new GUIContent("Sound Preset",
            "Realistic: like real life. Gentle: walls let more through, echoes are softer and sound carries further between " +
            "rooms. Heavy: walls block more and echoes are stronger. Sets Wall Strength, Quietest Behind Walls, Echo Amount " +
            "and Room Leak; changing any of them by hand shows Custom.");

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            SerializedProperty it = serializedObject.GetIterator();
            for (bool enter = true; it.NextVisible(enter); enter = false)
            {
                if (it.propertyPath == "m_Script")
                {
                    using (new EditorGUI.DisabledScope(true)) EditorGUILayout.PropertyField(it);
                    PresetRow();
                }
                else if (it.propertyPath == "roomsSettings") SettingsRow(it);
                else EditorGUILayout.PropertyField(it, true);
            }

            if (!serializedObject.ApplyModifiedProperties()) return;
            foreach (Object t in targets) AudioRoomsBaker.LinkSettings(((Component)t).gameObject.scene);
        }

        private void PresetRow()
        {
            string[] names = { Presets[0].Name, Presets[1].Name, Presets[2].Name, "Custom" };
            int current = Matching();
            int picked = EditorGUILayout.Popup(PresetLabel, current, System.Array.ConvertAll(names, n => new GUIContent(n)));
            if (picked == current || picked >= Presets.Length) return;
            for (int i = 0; i < Shaping.Length; i++) serializedObject.FindProperty(Shaping[i]).floatValue = Presets[picked].Values[i];
        }

        /// <summary>The preset every selected object matches, or the Custom entry.</summary>
        private int Matching()
        {
            for (int p = 0; p < Presets.Length; p++)
            {
                bool all = true;
                for (int i = 0; i < Shaping.Length && all; i++)
                {
                    SerializedProperty value = serializedObject.FindProperty(Shaping[i]);
                    all = !value.hasMultipleDifferentValues && Mathf.Approximately(value.floatValue, Presets[p].Values[i]);
                }

                if (all) return p;
            }

            return Presets.Length;
        }

        private void SettingsRow(SerializedProperty settings)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(settings);
                if (settings.objectReferenceValue != null || settings.hasMultipleDifferentValues) return;
                if (!GUILayout.Button(new GUIContent("New", "Make a 3D Audio Rooms Settings asset next to the scene and use it."),
                        EditorStyles.miniButton, GUILayout.Width(44f))) return;
                settings.objectReferenceValue = MakeSettings();
            }
        }

        private ParelAudioRoomsSettings MakeSettings()
        {
            string scenePath = ((Component)target).gameObject.scene.path;
            string folder = string.IsNullOrEmpty(scenePath) ? "Assets" : Path.GetDirectoryName(scenePath)?.Replace('\\', '/') ?? "Assets";
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/3D Audio Rooms Settings.asset");
            var asset = CreateInstance<ParelAudioRoomsSettings>();
            AssetDatabase.CreateAsset(asset, path);
            EditorGUIUtility.PingObject(asset);
            return asset;
        }
    }
}
