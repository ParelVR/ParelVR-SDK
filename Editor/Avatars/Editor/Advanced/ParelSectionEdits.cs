using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ParelVR.AvatarSDK;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// Notices edits to the sections a running preview uses and names the last one in its window ("Picked up Most
    /// shoulder reach: 18° (game) → 25°, just now"), so the creator can see the preview took it. A slider drag, or typing
    /// with short pauses, is one edit, named from the values before it began. It compares with hidden copies of the
    /// sections.
    /// </summary>
    internal sealed class ParelSectionEdits : IDisposable
    {
        private const double AgeRepaint = 1.0, TypingGap = 0.75;
        private static readonly GUIContent PickedLabel = new GUIContent("Picked up", "The last edit to a section this preview uses. Section edits apply to the preview as you make them.");

        /// <summary>
        /// What a check found: no edit, the first change of an edit (pose the old settings before taking it), or a later
        /// change of the same edit.
        /// </summary>
        public enum Found { Nothing, First, More }

        private enum Run { None, Dragged, Typed }

        private readonly Func<IEnumerable<ParelAvatarSection>> _sections;
        private readonly List<ParelSectionDiff.Change> _changes = new List<ParelSectionDiff.Change>();
        private Dictionary<Type, ParelAvatarSection> _before = new Dictionary<Type, ParelAvatarSection>();
        private Dictionary<Type, ParelAvatarSection> _latest = new Dictionary<Type, ParelAvatarSection>();
        private Run _run;
        private int _version;
        private double _at, _painted;

        public ParelSectionEdits(Func<IEnumerable<ParelAvatarSection>> sections) => _sections = sections;

        /// <summary>The last edit, or null when there is none to name.</summary>
        public string Text { get; private set; }

        /// <summary>The setting the last edit changed first; null for edits other than settings.</summary>
        public ParelSettingSpec Setting { get; private set; }

        /// <summary>Takes the sections as they are now as what later edits compare with, and forgets the last edit.</summary>
        public void Remember()
        {
            Text = null;
            Setting = null;
            _run = Run.None;
            _version = Version();
            foreach (ParelAvatarSection section in _sections()) Keep(section, _latest);
        }

        /// <summary>Ends the edit in progress, for when the preview's own state changed: the next change starts a new edit.</summary>
        public void EndEdit() => _run = Run.None;

        /// <summary>
        /// Looks for section changes since the last check. Repaints the window when the line changes, and each second
        /// while it shows how long ago that was.
        /// </summary>
        public Found Check(EditorWindow window)
        {
            double now = EditorApplication.timeSinceStartup;
            Found found = Picked(now);
            if (found == Found.Nothing && (Text == null || now - _painted < AgeRepaint)) return found;
            _painted = now;
            window.Repaint();
            return found;
        }

        /// <summary>The "Picked up" line, once there was an edit.</summary>
        public void Draw()
        {
            if (Text != null) EditorGUILayout.LabelField(PickedLabel, new GUIContent($"{Text}, {Age()}"), EditorStyles.wordWrappedLabel);
        }

        public void Dispose()
        {
            Destroy(_before);
            Destroy(_latest);
        }

        private Found Picked(double now)
        {
            bool held = GUIUtility.hotControl != 0;
            int version = Version();
            if (version == _version)
            {
                if (_run == Run.Dragged && !held) _run = Run.None;
                return Found.Nothing;
            }
            _version = version;
            bool continues = _run == Run.Dragged || (_run == Run.Typed && now - _at <= TypingGap);
            if (!continues) (_before, _latest) = (_latest, _before);
            Compare();
            if (_changes.Count == 0 && !continues) return Found.Nothing;
            // A change first seen once the mouse is up ends its drag; a change after it starts a new edit.
            _run = held ? Run.Dragged : continues && _run == Run.Dragged ? Run.None : Run.Typed;
            _at = now;
            Text = _changes.Count == 0 ? null : _changes[0].Text + (_changes.Count > 1 ? $", and {_changes.Count - 1} more" : "");
            Setting = _changes.Count == 0 ? null : _changes[0].Setting;
            return continues ? Found.More : Found.First;
        }

        /// <summary>Lists how the sections differ from before the edit, and keeps them as they are now.</summary>
        private void Compare()
        {
            _changes.Clear();
            foreach (ParelAvatarSection section in _sections())
            {
                if (section == null) continue;
                if (_before.TryGetValue(section.GetType(), out ParelAvatarSection before) && before != null) ParelSectionDiff.Add(before, section, _changes);
                Keep(section, _latest);
            }
        }

        private static void Keep(ParelAvatarSection section, Dictionary<Type, ParelAvatarSection> copies)
        {
            if (section == null) return;
            if (!copies.TryGetValue(section.GetType(), out ParelAvatarSection copy) || copy == null)
            {
                copy = (ParelAvatarSection)ScriptableObject.CreateInstance(section.GetType());
                copy.hideFlags = HideFlags.HideAndDontSave;
                copies[section.GetType()] = copy;
            }
            EditorUtility.CopySerialized(section, copy);
        }

        private static void Destroy(Dictionary<Type, ParelAvatarSection> copies)
        {
            foreach (ParelAvatarSection copy in copies.Values)
            {
                if (copy != null) Object.DestroyImmediate(copy);
            }
            copies.Clear();
        }

        /// <summary>Changes when a section is edited or another asset takes its slot.</summary>
        private int Version()
        {
            int version = 17;
            foreach (ParelAvatarSection section in _sections())
            {
                if (section != null) version = unchecked((version * 31 + RuntimeHelpers.GetHashCode(section)) * 31 + EditorUtility.GetDirtyCount(section));
            }
            return version;
        }

        private string Age()
        {
            double seconds = EditorApplication.timeSinceStartup - _at;
            if (seconds < 2.0) return "just now";
            return seconds < 60.0 ? $"{seconds:0} s ago" : $"{seconds / 60.0:0} min ago";
        }
    }
}
