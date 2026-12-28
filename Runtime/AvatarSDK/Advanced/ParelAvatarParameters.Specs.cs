namespace ParelVR.AvatarSDK
{
    public sealed partial class ParelAvatarParameters
    {
        public const string HeadPitch = "HeadPitch", HeadYaw = "HeadYaw";
        public const string HandLeftToHead = "HandLeftToHead", HandRightToHead = "HandRightToHead", HandToHand = "HandToHand";
        public const string LookingAtPlayer = "LookingAtPlayer", TouchCount = "TouchCount", CrouchAmount = "CrouchAmount", EyeOpenness = "EyeOpenness";
        /// <summary>One per lip sync sound, in ParelAvatarLipSync.Sound order.</summary>
        public static readonly string[] SoundNames = { "SoundA", "SoundI", "SoundU", "SoundE", "SoundO", "SoundS" };

        private const string Extras = "Extra built-ins";
        private static readonly string[] AccessChoices = { "Every parameter", "Listed only", "None" };

        public static readonly ParelFloatSpec RemoteSmoothingSpec = new ParelFloatSpec(nameof(remoteSmoothing), "Sync", "Smoothing on others' screens", 12f, 0f, 60f, "/s",
            "How fast a synced float eases to each new value on other players' screens; new values arrive up to 10 times a second. 0: it jumps to each one.");

        public static readonly ParelBoolSpec HeadAnglesSpec = new ParelBoolSpec(nameof(sendHeadAngles), Extras, "Head angles", false,
            "HeadPitch and HeadYaw (Float): where your view points against the way your avatar faces, -1 to 1. HeadPitch 1 is straight up; HeadYaw 1 is turned all the way round to the right.");
        public static readonly ParelBoolSpec HandDistancesSpec = new ParelBoolSpec(nameof(sendHandDistances), Extras, "Hand distances", false,
            "HandLeftToHead, HandRightToHead and HandToHand (Float): metres between the hands and the head at the avatar's uploaded size; 1 for a metre or more.");
        public static readonly ParelBoolSpec LookingAtPlayerSpec = new ParelBoolSpec(nameof(sendLookingAtPlayer), Extras, "Looking at a player", false,
            "LookingAtPlayer (Bool): on while the middle of your view is on another player's face, within 10 m.");
        public static readonly ParelBoolSpec TouchCountSpec = new ParelBoolSpec(nameof(sendTouchCount), Extras, "Touch count", false,
            "TouchCount (Int): how many other players' avatars are touching your Contact Receivers right now.");
        public static readonly ParelBoolSpec CrouchAmountSpec = new ParelBoolSpec(nameof(sendCrouchAmount), Extras, "Crouch amount", false,
            "CrouchAmount (Float): 0 standing to 1 fully crouched.");
        public static readonly ParelBoolSpec EyeOpennessSpec = new ParelBoolSpec(nameof(sendEyeOpenness), Extras, "Eye openness", false,
            "EyeOpenness (Float): 1 open to 0 closed, from blinking, eyelid bones or eye tracking.");
        public static readonly ParelBoolSpec SoundLevelsSpec = new ParelBoolSpec(nameof(sendSoundLevels), Extras, "Lip sync sounds", false,
            "SoundA, SoundI, SoundU, SoundE, SoundO and SoundS (Float): how strongly lip sync hears each sound, 0 to 1.");

        public static readonly ParelChoiceSpec WorldsReadSpec = new ParelChoiceSpec(nameof(worldsRead), "World scripts", "World scripts may read", 0, AccessChoices,
            "Which of your avatar's parameters, built-ins included, a world's scripts may read (VoltPlayer.GetAvatarParameter); the rest read as 0.");
        public static readonly ParelChoiceSpec WorldsSetSpec = new ParelChoiceSpec(nameof(worldsSet), "World scripts", "World scripts may set", 0, AccessChoices,
            "Which of your avatar's parameters a world's scripts may set (VoltPlayer.SetAvatarParameter, on your own avatar only).");
        public static readonly ParelChoiceSpec AppsSetSpec = new ParelChoiceSpec(nameof(appsSet), "External apps", "Apps may set", 0, AccessChoices,
            "Which parameters apps that talk to the game over RSP (face tracking, a heart-rate app, an OSC tool) may set.");
        public static readonly ParelBoolSpec AppsResizeSpec = new ParelBoolSpec(nameof(appsResize), "External apps", "Apps may resize the avatar", true,
            "Whether an app may change your avatar's size (/avatar/scale).");

        /// <summary>Each extra built-in switch and the parameters it writes. Add the ones you use to the Expression Parameters, synced, for others to see them.</summary>
        public static readonly (ParelBoolSpec Spec, string[] Names)[] ExtraBuiltins =
        {
            (HeadAnglesSpec, new[] { HeadPitch, HeadYaw }),
            (HandDistancesSpec, new[] { HandLeftToHead, HandRightToHead, HandToHand }),
            (LookingAtPlayerSpec, new[] { LookingAtPlayer }),
            (TouchCountSpec, new[] { TouchCount }),
            (CrouchAmountSpec, new[] { CrouchAmount }),
            (EyeOpennessSpec, new[] { EyeOpenness }),
            (SoundLevelsSpec, SoundNames),
        };

        private static readonly ParelSettingSpec[] All =
        {
            RemoteSmoothingSpec,
            HeadAnglesSpec, HandDistancesSpec, LookingAtPlayerSpec, TouchCountSpec, CrouchAmountSpec, EyeOpennessSpec, SoundLevelsSpec,
            WorldsReadSpec, WorldsSetSpec, AppsSetSpec, AppsResizeSpec,
        };

        public ParelFloatSetting remoteSmoothing;
        public ParelBoolSetting sendHeadAngles, sendHandDistances, sendLookingAtPlayer, sendTouchCount, sendCrouchAmount, sendEyeOpenness, sendSoundLevels;
        public ParelChoiceSetting worldsRead, worldsSet, appsSet;
        public ParelBoolSetting appsResize;

        /// <summary>Whether one of the ExtraBuiltins switches is on.</summary>
        public bool Sends(ParelBoolSpec extra) =>
            extra == HeadAnglesSpec ? extra.Of(sendHeadAngles)
            : extra == HandDistancesSpec ? extra.Of(sendHandDistances)
            : extra == LookingAtPlayerSpec ? extra.Of(sendLookingAtPlayer)
            : extra == TouchCountSpec ? extra.Of(sendTouchCount)
            : extra == CrouchAmountSpec ? extra.Of(sendCrouchAmount)
            : extra == EyeOpennessSpec ? extra.Of(sendEyeOpenness)
            : extra == SoundLevelsSpec && extra.Of(sendSoundLevels);
    }
}
