using System;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    [Serializable]
    public struct ParelFloatSetting
    {
        public bool on;
        public float value;
    }

    [Serializable]
    public struct ParelBoolSetting
    {
        public bool on;
        public bool value;
    }

    [Serializable]
    public struct ParelChoiceSetting
    {
        public bool on;
        public int value;
    }

    /// <summary>One setting of an Advanced Descriptor section: the game's value, the allowed range and the inspector text.</summary>
    public abstract class ParelSettingSpec
    {
        public readonly string Field;
        public readonly string Group;
        public readonly string Label;
        public readonly string Help;

        protected ParelSettingSpec(string field, string group, string label, string help)
        {
            Field = field;
            Group = group;
            Label = label;
            Help = help;
        }

        public abstract string GameText { get; }
    }

    public sealed class ParelFloatSpec : ParelSettingSpec
    {
        public readonly float Game;
        public readonly float Min;
        public readonly float Max;
        public readonly string Unit;

        public ParelFloatSpec(string field, string group, string label, float game, float min, float max, string unit, string help)
            : base(field, group, label, help)
        {
            Game = game;
            Min = min;
            Max = max;
            Unit = unit;
        }

        public float Of(ParelFloatSetting setting) => setting.on ? Clamp(setting.value) : Game;

        public float Clamp(float value) => float.IsNaN(value) ? Game : Mathf.Clamp(value, Min, Max);

        public override string GameText => Format(Game);

        public string Format(float value) => value.ToString(Math.Abs(value) >= 10f ? "0.#" : "0.###") + (string.IsNullOrEmpty(Unit) ? "" : " " + Unit);
    }

    public sealed class ParelBoolSpec : ParelSettingSpec
    {
        public readonly bool Game;

        public ParelBoolSpec(string field, string group, string label, bool game, string help) : base(field, group, label, help)
        {
            Game = game;
        }

        public bool Of(ParelBoolSetting setting) => setting.on ? setting.value : Game;

        public override string GameText => Game ? "On" : "Off";
    }

    public sealed class ParelChoiceSpec : ParelSettingSpec
    {
        public readonly int Game;
        public readonly string[] Choices;

        public ParelChoiceSpec(string field, string group, string label, int game, string[] choices, string help) : base(field, group, label, help)
        {
            Game = game;
            Choices = choices;
        }

        public int Of(ParelChoiceSetting setting) => setting.on && setting.value >= 0 && setting.value < Choices.Length ? setting.value : Game;

        public override string GameText => Choices[Game];
    }
}
