using ParelVR.WorldSDK;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// The 3D Audio Rooms Settings asset in nine folding groups, each with a line on what it covers. A value that differs
    /// from its default gets a reset button, and so does a group with any such value.
    /// </summary>
    [CustomEditor(typeof(ParelAudioRoomsSettings))]
    internal sealed class AudioRoomsSettingsInspector : Editor
    {
        private const float ResetWidth = 22f;

        private static readonly (string Field, string Title, string About)[] Groups =
        {
            ("players", "Players and area", "Where players can be: the floors they reach and the air round them, which the rooms are made of."),
            ("detail", "Detail", "How fine the bake looks at the world. Finer finds thinner walls and narrower gaps, and takes longer."),
            ("covered", "Indoors or outdoors", "What is indoors and what is outdoors."),
            ("splitting", "Splitting into rooms", "How the air splits into rooms, and where the borders between rooms settle."),
            ("openings", "Openings", "How the openings between rooms are shaped."),
            ("walls", "Walls", "What counts as a wall, and how much sound walls let through."),
            ("rays", "Sound simulation", "The rays that tell rooms apart and measure each room's echo."),
            ("waves", "Bass waves", "The wave simulation of the bass, used when Bake Bass With Waves is on."),
            ("playing", "Hearing while playing", "How sound is heard in the game. Changes here take effect at once, with no new bake."),
        };

        private ParelAudioRoomsSettings _defaults;
        private SerializedObject _original;
        private GUIContent _resetIcon;

        private void OnEnable()
        {
            _defaults = CreateInstance<ParelAudioRoomsSettings>();
            _defaults.hideFlags = HideFlags.HideAndDontSave;
            _original = new SerializedObject(_defaults);
            _resetIcon = EditorGUIUtility.IconContent("Refresh");
        }

        private void OnDisable()
        {
            if (_defaults != null) DestroyImmediate(_defaults);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.HelpBox("Every value 3D Audio Rooms works with, from how high players jump to how sound blends at " +
                                    "doorways. Point the Rooms Settings of your 3D Audio components at this asset. The " +
                                    "defaults match real rooms; find rooms again after changing anything outside Hearing " +
                                    "While Playing.", MessageType.None);
            foreach ((string field, string title, string about) in Groups) Group(field, title, about);
            serializedObject.ApplyModifiedProperties();
        }

        private void Group(string field, string title, string about)
        {
            SerializedProperty group = serializedObject.FindProperty(field);
            SerializedProperty original = _original.FindProperty(field);
            EditorGUILayout.Space(4f);
            using (new EditorGUILayout.HorizontalScope())
            {
                group.isExpanded = EditorGUILayout.Foldout(group.isExpanded, title, true, EditorStyles.foldoutHeader);
                ResetButton(group, original, $"Every {title} value back to its default");
            }

            if (!group.isExpanded) return;
            EditorGUI.indentLevel++;
            EditorGUILayout.LabelField(about, EditorStyles.wordWrappedMiniLabel);
            SerializedProperty value = group.Copy();
            SerializedProperty end = group.GetEndProperty();
            for (bool more = value.NextVisible(true); more && !SerializedProperty.EqualContents(value, end); more = value.NextVisible(false))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.PropertyField(value);
                    SerializedProperty fallback = _original.FindProperty(value.propertyPath);
                    ResetButton(value, fallback, $"Back to the default, {Shown(fallback)}");
                }
            }

            EditorGUI.indentLevel--;
        }

        /// <summary>A reset button while the value differs from the original; the same room left empty while it does not.</summary>
        private void ResetButton(SerializedProperty value, SerializedProperty original, string tip)
        {
            if (value.hasMultipleDifferentValues || !SerializedProperty.DataEquals(value, original))
            {
                if (GUILayout.Button(new GUIContent(_resetIcon.image, tip), EditorStyles.iconButton, GUILayout.Width(ResetWidth)))
                    serializedObject.CopyFromSerializedProperty(original);
                return;
            }

            GUILayout.Space(ResetWidth + 4f);
        }

        private static string Shown(SerializedProperty p) => p.propertyType switch
        {
            SerializedPropertyType.Float => p.floatValue.ToString("0.####"),
            SerializedPropertyType.Integer => p.intValue.ToString(),
            SerializedPropertyType.Boolean => p.boolValue ? "on" : "off",
            _ => "as made"
        };
    }
}
