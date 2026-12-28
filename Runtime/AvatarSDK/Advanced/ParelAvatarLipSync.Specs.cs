using System;
using System.Linq;

namespace ParelVR.AvatarSDK
{
    public sealed partial class ParelAvatarLipSync
    {
        private const string Level = "Voice level";
        private const string Speed = "Mouth speed";
        private const string Strengths = "Strength of each sound";
        private const string Jaw = "Jaw";

        private static readonly string[] VisemeNames = { "aa", "ih", "ou", "E", "oh", "SS" };

        public static readonly ParelFloatSpec QuietestSpec = new ParelFloatSpec(nameof(quietest), Level, "Quietest voice", -50f, -80f, -20f, "dB",
            "The voice level where the mouth starts to move. Lower lets quieter speech move it.");
        public static readonly ParelFloatSpec LoudestSpec = new ParelFloatSpec(nameof(loudest), Level, "Loudest voice", -30f, -60f, 0f, "dB",
            "The voice level where the mouth opens fully. Lower opens it fully with quieter speech.");
        public static readonly ParelFloatSpec OpeningTimeSpec = new ParelFloatSpec(nameof(openingTime), Speed, "Opening time", 0.05f, 0.01f, 0.5f, "s",
            "How long the mouth takes to follow as it opens or a sound comes in.");
        public static readonly ParelFloatSpec ClosingTimeSpec = new ParelFloatSpec(nameof(closingTime), Speed, "Closing time", 0.05f, 0.01f, 0.5f, "s",
            "How long the mouth takes to follow as it closes or a sound fades.");

        public static readonly ParelFloatSpec[] StrengthSpecs = Each(s => new ParelFloatSpec("strength" + s, Strengths, $"{s} ({VisemeNames[(int)s]})", 100f, 0f, 200f, "%",
            $"How far {s} moves its shapes (the {VisemeNames[(int)s]} viseme, unless {s} has sound shapes) and the jaw."));

        public static readonly ParelBoolSpec JawWithVisemesSpec = new ParelBoolSpec(nameof(jawWithVisemes), Jaw, "Jaw bone with visemes", false,
            "Opens the Avatar Descriptor's jaw bone with your voice too, while the viseme blend shapes move the face. Needs the descriptor's Jaw Bone with its closed and open rotations.");
        public static readonly ParelFloatSpec JawResponseSpec = new ParelFloatSpec(nameof(jawResponse), Jaw, "Jaw response", 1f, 0.25f, 4f, "",
            "1 opens the jaw in step with the voice. Below 1 opens it wide with quieter speech; above 1 keeps it nearly closed until you speak up. For the jaw bone and the Jaw Flap blend shape.");
        public static readonly ParelFloatSpec[] JawSpecs = Each(s => new ParelFloatSpec("jaw" + s, Jaw, "Jaw on " + s, 100f, 0f, 200f, "%",
            $"How far {s} opens the jaw at its loudest."));

        private static readonly ParelSettingSpec[] All = new ParelSettingSpec[] { QuietestSpec, LoudestSpec, OpeningTimeSpec, ClosingTimeSpec }
            .Concat(StrengthSpecs)
            .Concat(new ParelSettingSpec[] { JawWithVisemesSpec, JawResponseSpec })
            .Concat(JawSpecs)
            .ToArray();

        public ParelFloatSetting quietest, loudest, openingTime, closingTime, jawResponse;
        public ParelBoolSetting jawWithVisemes;
        public ParelFloatSetting strengthA, strengthI, strengthU, strengthE, strengthO, strengthS;
        public ParelFloatSetting jawA, jawI, jawU, jawE, jawO, jawS;

        private static ParelFloatSpec[] Each(Func<Sound, ParelFloatSpec> make)
        {
            var specs = new ParelFloatSpec[SoundCount];
            for (int s = 0; s < SoundCount; s++) specs[s] = make((Sound)s);
            return specs;
        }

        private ParelFloatSetting StrengthOf(Sound s) => s switch
        {
            Sound.A => strengthA, Sound.I => strengthI, Sound.U => strengthU, Sound.E => strengthE, Sound.O => strengthO, _ => strengthS,
        };

        private ParelFloatSetting JawOf(Sound s) => s switch
        {
            Sound.A => jawA, Sound.I => jawI, Sound.U => jawU, Sound.E => jawE, Sound.O => jawO, _ => jawS,
        };
    }
}
