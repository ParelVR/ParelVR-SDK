namespace ParelVR.AvatarSDK
{
    public sealed partial class ParelAvatarIdle
    {
        private const string Breathing = "Breathing";
        private const string Standing = "Standing still in VR";

        public static readonly ParelBoolSpec BreatheSpec = new ParelBoolSpec(nameof(breathe), Breathing, "Breathe", false,
            "Leans the chest back and lifts the shoulders a little with each breath in (and the breathing blend shape, if you name one), on everyone's screen. Hands stay where tracking or animation put them and the head keeps facing the same way.");
        public static readonly ParelFloatSpec BreathsPerMinuteSpec = new ParelFloatSpec(nameof(breathsPerMinute), Breathing, "Breaths per minute", 14f, 4f, 40f, "/min",
            "How often the avatar breathes.");
        public static readonly ParelFloatSpec ChestRiseSpec = new ParelFloatSpec(nameof(chestRise), Breathing, "Chest leans back by", 2f, 0f, 8f, "°",
            "How far the chest leans back at the top of a breath.");
        public static readonly ParelFloatSpec ShouldersRiseSpec = new ParelFloatSpec(nameof(shouldersRise), Breathing, "Shoulders lift by", 1.5f, 0f, 6f, "°",
            "How far the shoulders lift at the top of a breath.");
        public static readonly ParelBoolSpec SettlesWhileTalkingSpec = new ParelBoolSpec(nameof(settlesWhileTalking), Breathing, "Breathing settles while talking", true,
            "Eases the breathing out while the avatar's voice is heard, and back in after.");

        public static readonly ParelBoolSpec WeightShiftSpec = new ParelBoolSpec(nameof(weightShift), Standing, "Shift weight while standing still", false,
            "Every few seconds the hips sway a little toward one foot and stay, while you stand still in VR without body trackers. The head is your headset's, so your view never moves.");
        public static readonly ParelFloatSpec SwayBySpec = new ParelFloatSpec(nameof(swayBy), Standing, "Hips sway by", 3f, 0f, 8f, "cm",
            "How far the hips move toward a foot, at the avatar's uploaded size.");
        public static readonly ParelFloatSpec SwayEverySpec = new ParelFloatSpec(nameof(swayEvery), Standing, "Sway about every", 6f, 2f, 30f, "s",
            "How long the hips stay before moving again, give or take a third.");

        private static readonly ParelSettingSpec[] All =
        {
            BreatheSpec, BreathsPerMinuteSpec, ChestRiseSpec, ShouldersRiseSpec, SettlesWhileTalkingSpec,
            WeightShiftSpec, SwayBySpec, SwayEverySpec,
        };

        public ParelBoolSetting breathe, settlesWhileTalking, weightShift;
        public ParelFloatSetting breathsPerMinute, chestRise, shouldersRise, swayBy, swayEvery;
    }
}
