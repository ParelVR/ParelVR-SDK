using System;
using System.Collections.Generic;
using ParelVR.AvatarSDK;
using ParelVR.SDK.Core.Validation;
using UnityEditor;

namespace ParelVR.SDK.Avatars.Validation
{
    public static class ParelAdvancedValidator
    {
        public static void Check(ParelAvatarDescriptor descriptor, ValidationReport report)
        {
            ParelAdvancedAvatarDescriptor advanced = descriptor.GetComponent<ParelAdvancedAvatarDescriptor>();
            if (advanced == null) return;

            var serialized = new SerializedObject(advanced);
            SerializedProperty slot = serialized.GetIterator();
            slot.NextVisible(true);
            while (slot.NextVisible(false))
            {
                if (slot.propertyType != SerializedPropertyType.ObjectReference) continue;
                if (slot.objectReferenceValue == null && slot.objectReferenceEntityIdValue.IsValid())
                {
                    report.AddWarning($"Advanced Descriptor: the {ObjectNames.NicifyVariableName(slot.name)} slot points at a missing asset, so the game's values are used.", null, advanced);
                }
                if (!(slot.objectReferenceValue is ParelAvatarSection section)) continue;
                foreach (string conflict in section.Conflicts()) report.AddWarning($"Advanced Descriptor, {section.Title}: {conflict}", null, section);
                int changed = section.ChangedCount;
                if (changed > 0) report.AddInfo($"Advanced Descriptor: {section.Title} changes {changed} setting{(changed == 1 ? "" : "s")} from the game's values.", null, section);
            }

            var onQuest = new HashSet<Type>();
            foreach (ParelAvatarSection quest in advanced.questSections)
            {
                if (quest == null) continue;
                if (!onQuest.Add(quest.GetType())) report.AddWarning($"Advanced Descriptor: more than one Quest section for {quest.Title}; the first is used.", null, advanced);
                foreach (string conflict in quest.Conflicts()) report.AddWarning($"Advanced Descriptor, {quest.Title} on Quest: {conflict}", null, quest);
            }
        }
    }
}
