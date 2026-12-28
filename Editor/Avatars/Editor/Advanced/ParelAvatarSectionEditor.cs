using System.Collections.Generic;
using ParelVR.AvatarSDK;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// Inspector for every Advanced Descriptor section: one row per setting with its override switch. Off, the row
    /// shows the game's value greyed; switched on, it starts from the game's value.
    /// </summary>
    [CustomEditor(typeof(ParelAvatarSection), true)]
    public class ParelAvatarSectionEditor : Editor
    {
        private const float SwitchWidth = 18f;
        private const float UnitWidth = 44f;

        private static readonly GUIContent[] ModeNames =
        {
            new GUIContent("Follow the game", "Settings left on the game's value change with the game's own later improvements."),
            new GUIContent("Keep from upload", "Settings left on the game's value keep the values the game had when the avatar was uploaded."),
        };

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var section = (ParelAvatarSection)target;

            if (section.Settings.Count > 0) DrawModeAndSummary(section);
            string conflicts = string.Join("\n", section.Conflicts());
            if (conflicts.Length > 0) EditorGUILayout.HelpBox(conflicts, MessageType.Warning);
            var drawn = new HashSet<string> { "m_Script", nameof(ParelAvatarSection.gameValues) };
            string group = null;
            bool open = true;
            foreach (ParelSettingSpec spec in section.Settings)
            {
                drawn.Add(spec.Field);
                if (spec.Group != group)
                {
                    group = spec.Group;
                    open = ParelAvatarDescriptorEditor.SubFoldout("Advanced." + section.GetType().Name + "." + group, group);
                    if (open) ParelSettingViews.Draw(section, group);
                }
                if (open) DrawRow(spec);
            }
            DrawOtherFields(drawn);

            serializedObject.ApplyModifiedProperties();
        }

        protected virtual void DrawOtherFields(HashSet<string> drawn)
        {
            SerializedProperty property = serializedObject.GetIterator();
            property.NextVisible(true);
            while (property.NextVisible(false))
            {
                if (!drawn.Contains(property.name)) EditorGUILayout.PropertyField(property, true);
            }
        }

        private void DrawModeAndSummary(ParelAvatarSection section)
        {
            SerializedProperty mode = serializedObject.FindProperty(nameof(ParelAvatarSection.gameValues));
            EditorGUI.BeginChangeCheck();
            int picked = EditorGUILayout.Popup(new GUIContent("Game values", mode.tooltip), mode.enumValueIndex, ModeNames);
            if (EditorGUI.EndChangeCheck()) mode.enumValueIndex = picked;
            using (new EditorGUILayout.HorizontalScope())
            {
                int changed = section.ChangedCount;
                EditorGUILayout.LabelField(changed == 0 ? "Every setting is on the game's value." : $"{changed} of {section.Settings.Count} settings changed.", EditorStyles.miniLabel);
                using (new EditorGUI.DisabledScope(changed == 0))
                {
                    if (GUILayout.Button("All back to the game's values", EditorStyles.miniButton, GUILayout.ExpandWidth(false))) AllOff(section);
                }
            }
            EditorGUILayout.Space(2);
        }

        private void AllOff(ParelAvatarSection section)
        {
            foreach (ParelSettingSpec spec in section.Settings)
            {
                serializedObject.FindProperty(spec.Field).FindPropertyRelative("on").boolValue = false;
            }
        }

        private void DrawRow(ParelSettingSpec spec)
        {
            SerializedProperty setting = serializedObject.FindProperty(spec.Field);
            SerializedProperty on = setting.FindPropertyRelative("on");
            SerializedProperty value = setting.FindPropertyRelative("value");
            var label = new GUIContent(spec.Label, spec.Help + "\nGame: " + spec.GameText);

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                bool switched = EditorGUILayout.Toggle(GUIContent.none, on.boolValue, GUILayout.Width(SwitchWidth));
                if (EditorGUI.EndChangeCheck())
                {
                    on.boolValue = switched;
                    if (switched) SetToGame(spec, value);
                }

                using (new EditorGUI.DisabledScope(!on.boolValue))
                {
                    DrawValue(spec, label, value, on.boolValue);
                }
            }
        }

        private static void DrawValue(ParelSettingSpec spec, GUIContent label, SerializedProperty value, bool on)
        {
            switch (spec)
            {
                case ParelFloatSpec f:
                    float shown = EditorGUILayout.Slider(label, on ? value.floatValue : f.Game, f.Min, f.Max);
                    if (on) value.floatValue = shown;
                    GUILayout.Label(f.Unit, EditorStyles.miniLabel, GUILayout.Width(UnitWidth));
                    break;
                case ParelBoolSpec b:
                    bool ticked = EditorGUILayout.Toggle(label, on ? value.boolValue : b.Game);
                    if (on) value.boolValue = ticked;
                    GUILayout.Space(UnitWidth + 4f);
                    break;
                case ParelChoiceSpec c:
                    int picked = EditorGUILayout.Popup(label, on ? Mathf.Clamp(value.intValue, 0, c.Choices.Length - 1) : c.Game, c.Choices);
                    if (on) value.intValue = picked;
                    GUILayout.Space(UnitWidth + 4f);
                    break;
            }
        }

        private static void SetToGame(ParelSettingSpec spec, SerializedProperty value)
        {
            switch (spec)
            {
                case ParelFloatSpec f:
                    value.floatValue = f.Game;
                    break;
                case ParelBoolSpec b:
                    value.boolValue = b.Game;
                    break;
                case ParelChoiceSpec c:
                    value.intValue = c.Game;
                    break;
            }
        }
    }
}
