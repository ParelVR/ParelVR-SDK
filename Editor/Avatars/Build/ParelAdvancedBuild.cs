using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ParelVR.AvatarSDK;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ParelVR.SDK.Avatars.Build
{
    /// <summary>
    /// The Advanced Descriptor's build steps on the avatar's build copy: sections set to Keep From Upload go in as copies
    /// with every setting still on the game's value switched on at that value, so later changes to the game's values leave
    /// this upload as it is; Walking clips made for another speed go in retimed; Quest sections take their slots in the
    /// Meta / Standalone VR version only.
    /// </summary>
    public static class ParelAdvancedBuild
    {
        public static void PrepareSections(GameObject buildCopy, string generatedFolder, List<string> notes)
        {
            ParelAdvancedAvatarDescriptor advanced = buildCopy.GetComponent<ParelAdvancedAvatarDescriptor>();
            if (advanced == null) return;

            var serialized = new SerializedObject(advanced);
            SerializedProperty slot = serialized.GetIterator();
            slot.NextVisible(true);
            while (slot.NextVisible(false))
            {
                if (slot.propertyType != SerializedPropertyType.ObjectReference) continue;
                if (slot.objectReferenceValue is ParelAvatarSection section) slot.objectReferenceValue = Prepared(section, generatedFolder, notes);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Takes the Quest sections off the build copy, so the PC bundle carries none. An Android build puts them in
        /// their slots at once; a PC build hands them back for <see cref="UseQuestSections"/>.
        /// </summary>
        public static List<ParelAvatarSection> TakeQuestSections(GameObject buildCopy, bool android, List<string> notes)
        {
            ParelAdvancedAvatarDescriptor advanced = buildCopy.GetComponent<ParelAdvancedAvatarDescriptor>();
            if (advanced == null) return null;
            List<ParelAvatarSection> quest = advanced.questSections.Where(s => s != null).ToList();
            advanced.questSections.Clear();
            if (quest.Count == 0) return null;
            if (!android) return quest;
            PutInSlots(advanced, quest, null, notes);
            return null;
        }

        /// <summary>Puts the Quest sections in their slots on the saved build copy the Meta / Standalone VR version is made from.</summary>
        public static void UseQuestSections(string prefabPath, List<ParelAvatarSection> quest, string generatedFolder, List<string> notes)
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                ParelAdvancedAvatarDescriptor advanced = contents.GetComponent<ParelAdvancedAvatarDescriptor>();
                if (advanced == null) return;
                PutInSlots(advanced, quest, generatedFolder, notes);
                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        /// <summary>The descriptor's slot for a kind of section.</summary>
        public static FieldInfo SlotFor(Type sectionType) =>
            typeof(ParelAdvancedAvatarDescriptor).GetFields(BindingFlags.Public | BindingFlags.Instance).FirstOrDefault(f => f.FieldType == sectionType);

        private static void PutInSlots(ParelAdvancedAvatarDescriptor advanced, List<ParelAvatarSection> quest, string pinFolder, List<string> notes)
        {
            var placed = new HashSet<Type>();
            foreach (ParelAvatarSection section in quest)
            {
                FieldInfo slot = SlotFor(section.GetType());
                if (slot == null || !placed.Add(section.GetType())) continue;
                slot.SetValue(advanced, pinFolder != null ? Prepared(section, pinFolder, notes) : section);
                notes.Add($"Advanced Descriptor: the Meta / Standalone VR version uses {section.name} for {section.Title}.");
            }
        }

        /// <summary>The section as the upload carries it: the build's own copy when its game values are kept or its clips retimed.</summary>
        private static ParelAvatarSection Prepared(ParelAvatarSection section, string generatedFolder, List<string> notes)
        {
            bool keep = section.gameValues == ParelAvatarSection.GameValueMode.KeepFromUpload;
            bool retime = ParelClipRetiming.Needed(section);
            if (!keep && !retime) return section;

            ParelAvatarSection copy = Object.Instantiate(section);
            EnsureFolder(generatedFolder);
            if (keep)
            {
                copy.KeepGameValues();
                notes.Add($"Advanced Descriptor: {section.Title} keeps today's game values in this upload.");
            }
            if (retime) ParelClipRetiming.Retime((ParelAvatarWalking)copy, generatedFolder, notes);
            AssetDatabase.CreateAsset(copy, AssetDatabase.GenerateUniqueAssetPath(generatedFolder + "/" + section.Title + ".asset"));
            return copy;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
