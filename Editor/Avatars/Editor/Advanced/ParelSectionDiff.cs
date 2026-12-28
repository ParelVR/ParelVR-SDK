using System.Collections.Generic;
using ParelVR.AvatarSDK;
using UnityEditor;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// Names what differs between two copies of a section for the previews' "Picked up" line: a setting by its own label
    /// and values, anything else by the path to the first value that differs. A row is named by its first field when that
    /// is a bone, slot or name.
    /// </summary>
    internal static class ParelSectionDiff
    {
        public readonly struct Change
        {
            public readonly string Text;

            /// <summary>The changed setting; null for changes other than settings.</summary>
            public readonly ParelSettingSpec Setting;

            public Change(string text, ParelSettingSpec setting)
            {
                Text = text;
                Setting = setting;
            }
        }

        public static void Add(ParelAvatarSection before, ParelAvatarSection after, List<Change> changes)
        {
            var settings = new HashSet<string>();
            foreach (ParelSettingSpec spec in after.Settings)
            {
                settings.Add(spec.Field);
                string was = Text(before, spec), now = Text(after, spec);
                if (was != now) changes.Add(new Change($"{spec.Label}: {was} → {now}", spec));
            }
            using var olderObject = new SerializedObject(before);
            using var newerObject = new SerializedObject(after);
            SerializedProperty older = olderObject.GetIterator(), newer = newerObject.GetIterator();
            for (bool more = older.NextVisible(true) && newer.NextVisible(true); more; more = older.NextVisible(false) && newer.NextVisible(false))
            {
                if (older.name == "m_Script" || settings.Contains(older.name) || SerializedProperty.DataEquals(older, newer)) continue;
                changes.Add(new Change(Describe(older.Copy(), newer.Copy(), new List<string> { older.displayName }), null));
            }
        }

        private static string Text(ParelAvatarSection section, ParelSettingSpec spec) =>
            section.IsOn(spec) ? section.ValueText(spec) : section.ValueText(spec) + " (game)";

        /// <summary>The path to the first value that differs under two matching properties, with both values.</summary>
        private static string Describe(SerializedProperty older, SerializedProperty newer, List<string> path)
        {
            if (Value(older) == null && Inside(ref older, ref newer, path)) return Describe(older, newer, path);
            string named = string.Join(", ", path);
            if (IsList(older) && older.arraySize != newer.arraySize) return $"{named}: {Rows(older.arraySize)} → {Rows(newer.arraySize)}";
            string from = Value(older);
            return from == null ? named + " changed" : $"{named}: {from} → {Value(newer)}";
        }

        /// <summary>Steps into the first row or field that differs; false at a value, or when rows were added or removed.</summary>
        private static bool Inside(ref SerializedProperty older, ref SerializedProperty newer, List<string> path)
        {
            if (IsList(older)) return older.arraySize == newer.arraySize && IntoRow(ref older, ref newer, path);
            if (!older.hasVisibleChildren) return false;
            SerializedProperty end = older.GetEndProperty(), olderPart = older.Copy(), newerPart = newer.Copy();
            for (bool more = olderPart.NextVisible(true) && newerPart.NextVisible(true); more && !SerializedProperty.EqualContents(olderPart, end);
                 more = olderPart.NextVisible(false) && newerPart.NextVisible(false))
            {
                if (SerializedProperty.DataEquals(olderPart, newerPart)) continue;
                path.Add(olderPart.displayName);
                older = olderPart;
                newer = newerPart;
                return true;
            }
            return false;
        }

        private static bool IntoRow(ref SerializedProperty older, ref SerializedProperty newer, List<string> path)
        {
            for (int i = 0; i < older.arraySize; i++)
            {
                SerializedProperty olderRow = older.GetArrayElementAtIndex(i), newerRow = newer.GetArrayElementAtIndex(i);
                if (SerializedProperty.DataEquals(olderRow, newerRow)) continue;
                path.Add(RowName(newerRow, i));
                older = olderRow;
                newer = newerRow;
                return true;
            }
            return false;
        }

        private static string RowName(SerializedProperty row, int index)
        {
            SerializedProperty first = row.Copy();
            if (row.hasVisibleChildren && first.NextVisible(true))
            {
                if (first.propertyType == SerializedPropertyType.Enum) return Value(first);
                if (first.propertyType == SerializedPropertyType.String && first.stringValue.Length > 0) return first.stringValue;
            }
            return "row " + (index + 1);
        }

        private static bool IsList(SerializedProperty property) => property.isArray && property.propertyType != SerializedPropertyType.String;

        private static string Rows(int count) => count == 1 ? "1 row" : count + " rows";

        private static string Value(SerializedProperty property) => property.propertyType switch
        {
            SerializedPropertyType.Float => property.floatValue.ToString("0.###"),
            SerializedPropertyType.Integer => property.intValue.ToString(),
            SerializedPropertyType.Boolean => property.boolValue ? "On" : "Off",
            SerializedPropertyType.Enum => property.enumValueIndex >= 0 && property.enumValueIndex < property.enumDisplayNames.Length
                ? property.enumDisplayNames[property.enumValueIndex]
                : property.intValue.ToString(),
            SerializedPropertyType.String => "\"" + property.stringValue + "\"",
            SerializedPropertyType.ObjectReference => property.objectReferenceValue != null ? property.objectReferenceValue.name : "None",
            SerializedPropertyType.Vector2 => $"({property.vector2Value.x:0.###}, {property.vector2Value.y:0.###})",
            SerializedPropertyType.Vector3 => $"({property.vector3Value.x:0.###}, {property.vector3Value.y:0.###}, {property.vector3Value.z:0.###})",
            _ => null,
        };
    }
}
