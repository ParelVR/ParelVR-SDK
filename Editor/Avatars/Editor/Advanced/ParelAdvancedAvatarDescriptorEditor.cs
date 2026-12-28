using System;
using System.Collections.Generic;
using System.Linq;
using ParelVR.AvatarSDK;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// Inspector for the Advanced Avatar Descriptor: one slot per section asset, each edited in place. A section can
    /// be shared by several avatars; the slot says which other avatars in the open scenes use it.
    /// </summary>
    [CustomEditor(typeof(ParelAdvancedAvatarDescriptor))]
    public sealed class ParelAdvancedAvatarDescriptorEditor : Editor
    {
        private const float ButtonWidth = 60f;

        private static readonly GUIContent SectionLabel = new GUIContent("Section", "The section asset this avatar uses. Empty: the game's own behaviour.");
        private static readonly GUIContent QuestLabel = new GUIContent("On Quest", "Used in place of the section in the Meta / Standalone VR version. Empty: the same as on PC.");

        private readonly Dictionary<string, Editor> _sectionEditors = new Dictionary<string, Editor>();
        private readonly Dictionary<Object, string> _sharedWith = new Dictionary<Object, string>();
        private readonly Dictionary<string, string> _filled = new Dictionary<string, string>();

        private void OnEnable() => EditorApplication.hierarchyChanged += ForgetSharing;

        private void OnDisable()
        {
            EditorApplication.hierarchyChanged -= ForgetSharing;
            foreach (Editor editor in _sectionEditors.Values) DestroyImmediate(editor);
            _sectionEditors.Clear();
        }

        private void ForgetSharing() => _sharedWith.Clear();

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.LabelField("Each section is an asset several avatars can share. An empty slot keeps the game's own behaviour.", EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(4);

            SerializedProperty slot = serializedObject.GetIterator();
            slot.NextVisible(true);
            while (slot.NextVisible(false))
            {
                Type type = SectionType(slot);
                if (type != null) DrawSlot(slot.Copy(), type);
            }
            serializedObject.ApplyModifiedProperties();
        }

        private void DrawSlot(SerializedProperty slot, Type type)
        {
            var section = slot.objectReferenceValue as ParelAvatarSection;
            string title = ObjectNames.NicifyVariableName(slot.name);
            string state = (section == null ? "game values" : section.Summary)
                + (QuestIndex(serializedObject.FindProperty(nameof(ParelAdvancedAvatarDescriptor.questSections)), type) >= 0 ? "; own Quest section" : string.Empty);
            if (!ParelAvatarDescriptorEditor.Foldout("Advanced." + slot.name, $"{title} ({state})", false)) return;

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                Object picked = EditorGUILayout.ObjectField(SectionLabel, section, type, false);
                if (EditorGUI.EndChangeCheck())
                {
                    slot.objectReferenceValue = picked;
                    ForgetSharing();
                }
                if (section == null && GUILayout.Button("New", EditorStyles.miniButton, GUILayout.Width(ButtonWidth))) slot.objectReferenceValue = Create(type, title);
                if (section != null && GUILayout.Button(new GUIContent("Copy", "Make this avatar its own copy of the section."), EditorStyles.miniButton, GUILayout.Width(ButtonWidth)))
                {
                    slot.objectReferenceValue = Copy(section, title);
                }
            }
            DrawQuest(type, title, section);
            if (section == null) return;

            DrawFill(slot.name, type, section);
            ParelAdvancedPreviews.Draw(section, Avatar);
            EditorGUILayout.LabelField(SharedWith(section), EditorStyles.wordWrappedMiniLabel);
            if (!_sectionEditors.TryGetValue(slot.name, out Editor editor)) editor = null;
            CreateCachedEditor(section, typeof(ParelAvatarSectionEditor), ref editor);
            _sectionEditors[slot.name] = editor;
            EditorGUI.indentLevel++;
            editor.OnInspectorGUI();
            EditorGUI.indentLevel--;
            EditorGUILayout.Space(6);
        }

        private ParelAvatarDescriptor Avatar => ((ParelAdvancedAvatarDescriptor)target).GetComponent<ParelAvatarDescriptor>();

        private void DrawFill(string slotName, Type type, ParelAvatarSection section)
        {
            string what = ParelAdvancedAutoSetup.What(type);
            if (what == null) return;
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(_filled.TryGetValue(slotName, out string done) ? done : what, EditorStyles.wordWrappedMiniLabel);
                if (GUILayout.Button(new GUIContent("Fill from the rig", what + " Rows already there stay as they are."), EditorStyles.miniButton, GUILayout.Width(ButtonWidth * 2f)))
                {
                    _filled[slotName] = ParelAdvancedAutoSetup.Fill(section, Avatar);
                }
            }
        }

        private void DrawQuest(Type type, string title, ParelAvatarSection pc)
        {
            SerializedProperty list = serializedObject.FindProperty(nameof(ParelAdvancedAvatarDescriptor.questSections));
            int index = QuestIndex(list, type);
            Object quest = index >= 0 ? list.GetArrayElementAtIndex(index).objectReferenceValue : null;
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                Object picked = EditorGUILayout.ObjectField(QuestLabel, quest, type, false);
                if (EditorGUI.EndChangeCheck()) SetQuest(list, index, picked);
                if (quest != null) GUILayout.Space(ButtonWidth + 4f);
                else if (GUILayout.Button(new GUIContent(pc != null ? "Copy" : "New", "Start a Quest section, from this avatar's section when it has one."), EditorStyles.miniButton, GUILayout.Width(ButtonWidth)))
                {
                    SetQuest(list, index, pc != null ? Copy(pc, title + " (Quest)") : Create(type, title + " (Quest)"));
                }
            }
        }

        private static int QuestIndex(SerializedProperty list, Type type)
        {
            for (int i = 0; i < list.arraySize; i++)
            {
                Object entry = list.GetArrayElementAtIndex(i).objectReferenceValue;
                if (entry != null && entry.GetType() == type) return i;
            }
            return -1;
        }

        private static void SetQuest(SerializedProperty list, int index, Object section)
        {
            if (section == null)
            {
                if (index < 0) return;
                list.GetArrayElementAtIndex(index).objectReferenceValue = null;
                list.DeleteArrayElementAtIndex(index);
                return;
            }
            if (index < 0)
            {
                index = list.arraySize;
                list.InsertArrayElementAtIndex(index);
            }
            list.GetArrayElementAtIndex(index).objectReferenceValue = section;
        }

        private static Type SectionType(SerializedProperty slot)
        {
            if (slot.propertyType != SerializedPropertyType.ObjectReference) return null;
            string name = slot.type.StartsWith("PPtr<$") ? slot.type.Substring(6, slot.type.Length - 7) : null;
            return name == null ? null : TypeCache.GetTypesDerivedFrom<ParelAvatarSection>().FirstOrDefault(t => t.Name == name);
        }

        private string SharedWith(ParelAvatarSection section)
        {
            if (_sharedWith.TryGetValue(section, out string text)) return text;
            var own = (ParelAdvancedAvatarDescriptor)target;
            string[] others = FindObjectsByType<ParelAdvancedAvatarDescriptor>(FindObjectsInactive.Include)
                .Where(d => d != own && d.Sections.Contains(section))
                .Select(d => d.gameObject.name)
                .OrderBy(n => n)
                .ToArray();
            text = others.Length == 0
                ? "Only this avatar uses this section in the open scenes."
                : "Shared: changes here also change " + string.Join(", ", others) + ".";
            _sharedWith[section] = text;
            return text;
        }

        private ParelAvatarSection Create(Type type, string title)
        {
            var made = (ParelAvatarSection)CreateInstance(type);
            AssetDatabase.CreateAsset(made, AssetPath(title));
            ForgetSharing();
            return made;
        }

        private ParelAvatarSection Copy(ParelAvatarSection section, string title)
        {
            string path = AssetPath(title);
            if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(section), path)) return section;
            ForgetSharing();
            return AssetDatabase.LoadAssetAtPath<ParelAvatarSection>(path);
        }

        private string AssetPath(string title)
        {
            var descriptor = ((ParelAdvancedAvatarDescriptor)target).GetComponent<ParelAvatarDescriptor>();
            return ParelAvatarDescriptorEditor.UniqueAssetPath(descriptor, title + ".asset");
        }
    }
}
