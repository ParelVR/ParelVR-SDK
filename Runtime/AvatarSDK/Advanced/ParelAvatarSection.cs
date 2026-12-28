using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>
    /// One section of the Advanced Avatar Descriptor, saved as its own asset so several avatars can share it. Every
    /// setting is off (the game's value) until the creator switches it on.
    /// </summary>
    public abstract class ParelAvatarSection : ScriptableObject
    {
        public enum GameValueMode
        {
            Follow = 0,
            KeepFromUpload = 1,
        }

        [Tooltip("Settings left on the game's value: Follow changes them with the game's own later improvements; Keep From Upload keeps the values the game had when the avatar was uploaded.")]
        public GameValueMode gameValues;

        public abstract string Title { get; }

        public abstract IReadOnlyList<ParelSettingSpec> Settings { get; }

        /// <summary>Settings that work against each other, in words for the creator.</summary>
        public virtual IEnumerable<string> Conflicts()
        {
            yield break;
        }

        private static readonly Dictionary<Type, ParelAvatarSection> GameSections = new Dictionary<Type, ParelAvatarSection>();
        private static readonly Dictionary<(Type, string), FieldInfo> Fields = new Dictionary<(Type, string), FieldInfo>();

        /// <summary>A section with every setting on the game's value, for avatars that have none.</summary>
        public static T Game<T>() where T : ParelAvatarSection
        {
            if (GameSections.TryGetValue(typeof(T), out ParelAvatarSection found) && found != null) return (T)found;
            var made = CreateInstance<T>();
            made.name = "Game values";
            made.hideFlags = HideFlags.HideAndDontSave;
            GameSections[typeof(T)] = made;
            return made;
        }

        public static T Or<T>(T section) where T : ParelAvatarSection => section != null ? section : Game<T>();

        public bool IsOn(ParelSettingSpec spec) => Raw(spec) switch
        {
            ParelFloatSetting f => f.on,
            ParelBoolSetting b => b.on,
            ParelChoiceSetting c => c.on,
            _ => false,
        };

        public string ValueText(ParelSettingSpec spec) => (spec, Raw(spec)) switch
        {
            (ParelFloatSpec f, ParelFloatSetting s) => f.Format(f.Of(s)),
            (ParelBoolSpec b, ParelBoolSetting s) => b.Of(s) ? "On" : "Off",
            (ParelChoiceSpec c, ParelChoiceSetting s) => c.Choices[c.Of(s)],
            _ => string.Empty,
        };

        /// <summary>One line for the descriptor's slot: what this asset changes.</summary>
        public virtual string Summary => ChangedCount + " changed";

        public int ChangedCount
        {
            get
            {
                int count = 0;
                foreach (ParelSettingSpec spec in Settings)
                {
                    if (IsOn(spec)) count++;
                }
                return count;
            }
        }

        /// <summary>Switches every setting still on the game's value on, at that value: what Keep From Upload does to the build copy.</summary>
        public void KeepGameValues()
        {
            foreach (ParelSettingSpec spec in Settings)
            {
                FieldInfo field = FieldOf(spec);
                object kept = (spec, field.GetValue(this)) switch
                {
                    (ParelFloatSpec f, ParelFloatSetting { on: false }) => new ParelFloatSetting { on = true, value = f.Game },
                    (ParelBoolSpec b, ParelBoolSetting { on: false }) => new ParelBoolSetting { on = true, value = b.Game },
                    (ParelChoiceSpec c, ParelChoiceSetting { on: false }) => new ParelChoiceSetting { on = true, value = c.Game },
                    _ => null,
                };
                if (kept != null) field.SetValue(this, kept);
            }
        }

        private object Raw(ParelSettingSpec spec) => FieldOf(spec).GetValue(this);

        private FieldInfo FieldOf(ParelSettingSpec spec)
        {
            (Type, string) key = (GetType(), spec.Field);
            if (Fields.TryGetValue(key, out FieldInfo field)) return field;
            field = GetType().GetField(spec.Field, BindingFlags.Instance | BindingFlags.Public);
            if (field == null) throw new MissingFieldException(GetType().Name, spec.Field);
            Fields[key] = field;
            return field;
        }
    }
}
