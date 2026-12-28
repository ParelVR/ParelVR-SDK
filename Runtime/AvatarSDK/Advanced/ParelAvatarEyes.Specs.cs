namespace ParelVR.AvatarSDK
{
    public sealed partial class ParelAvatarEyes
    {
        private const string Gaze = "Where the eyes look (Eye Look)";
        private const string Faces = "Looking at faces (Eye Look)";
        private const string Wander = "Wandering (Eye Look)";
        private const string Blinking = "Blinking";
        private const string Shapes = "Blink shapes";
        private const string LidBones = "Eyelid bones (Eye Look)";
        private const string Tracking = "Eye tracking";

        public static readonly ParelFloatSpec GazeSidewaysSpec = new ParelFloatSpec(nameof(gazeSideways), Gaze, "Left and Right poses turn by", 30f, 5f, 60f, "°",
            "How far your Eye Look Left and Right poses turn the eyes, so the eyes land on the faces they look at.");
        public static readonly ParelFloatSpec GazeUpDownSpec = new ParelFloatSpec(nameof(gazeUpDown), Gaze, "Up and Down poses turn by", 25f, 5f, 60f, "°",
            "How far your Eye Look Up and Down poses turn the eyes.");

        public static readonly ParelFloatSpec FaceDistanceSpec = new ParelFloatSpec(nameof(faceDistance), Faces, "Notice faces within", 6f, 0f, 30f, "m",
            "How near another player's face must be for the eyes to look at it. 0 never looks at faces.");
        public static readonly ParelFloatSpec FaceAngleSpec = new ParelFloatSpec(nameof(faceAngle), Faces, "Notice faces up to", 60f, 5f, 180f, "°",
            "How far from straight ahead a face may be.");
        public static readonly ParelFloatSpec FaceChanceShySpec = new ParelFloatSpec(nameof(faceChanceShy), Faces, "Chance to pick a face at no Confidence", 25f, 0f, 100f, "%",
            "Each time the eyes move, the chance they pick a nearby face. Eye Look's Confidence blends between the two chances.");
        public static readonly ParelFloatSpec FaceChanceBoldSpec = new ParelFloatSpec(nameof(faceChanceBold), Faces, "Chance to pick a face at full Confidence", 70f, 0f, 100f, "%",
            "The chance at full Confidence.");
        public static readonly ParelFloatSpec FaceHoldShySpec = new ParelFloatSpec(nameof(faceHoldShy), Faces, "Stay on a face at no Confidence", 60f, 10f, 500f, "%",
            "How long the eyes stay on a face, against how long they hold any other look.");
        public static readonly ParelFloatSpec FaceHoldBoldSpec = new ParelFloatSpec(nameof(faceHoldBold), Faces, "Stay on a face at full Confidence", 200f, 10f, 500f, "%",
            "How long the eyes stay on a face at full Confidence.");

        public static readonly ParelFloatSpec HoldCalmSpec = new ParelFloatSpec(nameof(holdCalm), Wander, "Hold a look at no Excitement", 3.5f, 0.2f, 20f, "s",
            "About how long the eyes hold each look, give or take 40%. Eye Look's Excitement blends between the two.");
        public static readonly ParelFloatSpec HoldExcitedSpec = new ParelFloatSpec(nameof(holdExcited), Wander, "Hold a look at full Excitement", 0.8f, 0.1f, 20f, "s",
            "How long each look lasts at full Excitement.");
        public static readonly ParelFloatSpec SpeedCalmSpec = new ParelFloatSpec(nameof(speedCalm), Wander, "Eye speed at no Excitement", 12f, 1f, 60f, "/s",
            "How quickly the eyes move to a new look; higher is snappier.");
        public static readonly ParelFloatSpec SpeedExcitedSpec = new ParelFloatSpec(nameof(speedExcited), Wander, "Eye speed at full Excitement", 22f, 1f, 60f, "/s",
            "How quickly the eyes move at full Excitement.");
        public static readonly ParelFloatSpec CentrePullSpec = new ParelFloatSpec(nameof(centrePull), Wander, "Pull toward the middle", 1f, 0f, 4f, "",
            "How close wandering looks stay to straight ahead: 0 spreads them evenly, higher keeps them nearer the middle.");
        public static readonly ParelFloatSpec JitterSpec = new ParelFloatSpec(nameof(jitter), Wander, "Each eye strays by", 0f, 0f, 3f, "°",
            "A small random difference between the two eyes, new with each look.");
        public static readonly ParelBoolSpec ConvergeSpec = new ParelBoolSpec(nameof(converge), Wander, "Eyes turn in toward near faces", false,
            "Aims each eye at a face from its own eye point, so the eyes turn in more the nearer the face is. Off: both eyes turn the same way.");
        public static readonly ParelFloatSpec LidsFollowSpec = new ParelFloatSpec(nameof(lidsFollow), Wander, "Eyelids follow the eyes by", 100f, 0f, 100f, "%",
            "How far Eye Look's eyelid bones, or its Looking Up and Looking Down shapes, follow the eyes up and down.");

        public static readonly ParelFloatSpec DoubleBlinkSpec = new ParelFloatSpec(nameof(doubleBlink), Blinking, "Blink twice in a row", 0f, 0f, 100f, "%",
            "The chance that a blink is followed straight away by a second one.");

        public static readonly ParelFloatSpec BlinkShortestSpec = new ParelFloatSpec(nameof(blinkShortest), Shapes, "Shortest gap between blinks", 5f, 0.5f, 60f, "s",
            "The Avatar Descriptor's Blink shapes blink after a random gap between the shortest and the longest.");
        public static readonly ParelFloatSpec BlinkLongestSpec = new ParelFloatSpec(nameof(blinkLongest), Shapes, "Longest gap between blinks", 25f, 0.5f, 120f, "s",
            "The longest gap between two blinks.");
        public static readonly ParelFloatSpec BlinkClosingSpec = new ParelFloatSpec(nameof(blinkClosing), Shapes, "Closing takes", 0.2f, 0.02f, 1f, "s",
            "How long the eyes take to close.");
        public static readonly ParelFloatSpec BlinkOpeningSpec = new ParelFloatSpec(nameof(blinkOpening), Shapes, "Opening takes", 0f, 0f, 1f, "s",
            "How long the eyes take to open again. The game opens them at once.");

        public static readonly ParelFloatSpec LidShortestSpec = new ParelFloatSpec(nameof(lidShortest), LidBones, "Shortest gap, eyelid bones", 2f, 0.5f, 60f, "s",
            "Eye Look's eyelid bones blink after a random gap between the shortest and the longest.");
        public static readonly ParelFloatSpec LidLongestSpec = new ParelFloatSpec(nameof(lidLongest), LidBones, "Longest gap, eyelid bones", 6f, 0.5f, 120f, "s",
            "The longest gap between two blinks of the eyelid bones.");
        public static readonly ParelFloatSpec LidClosingSpec = new ParelFloatSpec(nameof(lidClosing), LidBones, "Closing takes, eyelid bones", 0.07f, 0.02f, 1f, "s",
            "How long the eyelid bones take to close.");
        public static readonly ParelFloatSpec LidOpeningSpec = new ParelFloatSpec(nameof(lidOpening), LidBones, "Opening takes, eyelid bones", 0.07f, 0.02f, 1f, "s",
            "How long the eyelid bones take to open again.");

        public static readonly ParelFloatSpec TrackedSidewaysSpec = new ParelFloatSpec(nameof(trackedSideways), Tracking, "Tracked eyes turn left and right up to", 40f, 5f, 60f, "°",
            "The furthest the eyes follow an eye tracker sideways (apps sending /tracking/eye over RSP, such as VRCFaceTracking).");
        public static readonly ParelFloatSpec TrackedUpDownSpec = new ParelFloatSpec(nameof(trackedUpDown), Tracking, "Tracked eyes turn up and down up to", 35f, 5f, 60f, "°",
            "The furthest the eyes follow an eye tracker up and down.");
        public static readonly ParelFloatSpec TrackedSmoothingSpec = new ParelFloatSpec(nameof(trackedSmoothing), Tracking, "Smooth tracked eyes over", 0f, 0f, 0.5f, "s",
            "Eases the tracked eyes toward each new reading, which hides a jittery tracker. 0 follows every reading at once.");
        public static readonly ParelChoiceSpec TrackedLidsSpec = new ParelChoiceSpec(nameof(trackedLids), Tracking, "Tracked eyelids move", 0,
            new[] { "Blink shapes", "Eyelid bones", "Both", "Nothing" },
            "What the tracker's eyelid openness closes. Eyelid bones need Eye Look; whatever it does not move keeps blinking on its own.");

        private static readonly ParelSettingSpec[] All =
        {
            GazeSidewaysSpec, GazeUpDownSpec,
            FaceDistanceSpec, FaceAngleSpec, FaceChanceShySpec, FaceChanceBoldSpec, FaceHoldShySpec, FaceHoldBoldSpec,
            HoldCalmSpec, HoldExcitedSpec, SpeedCalmSpec, SpeedExcitedSpec, CentrePullSpec, JitterSpec, ConvergeSpec, LidsFollowSpec,
            DoubleBlinkSpec,
            BlinkShortestSpec, BlinkLongestSpec, BlinkClosingSpec, BlinkOpeningSpec,
            LidShortestSpec, LidLongestSpec, LidClosingSpec, LidOpeningSpec,
            TrackedSidewaysSpec, TrackedUpDownSpec, TrackedSmoothingSpec, TrackedLidsSpec,
        };

        public ParelFloatSetting gazeSideways, gazeUpDown, faceDistance, faceAngle, faceChanceShy, faceChanceBold, faceHoldShy, faceHoldBold;
        public ParelFloatSetting holdCalm, holdExcited, speedCalm, speedExcited, centrePull, jitter, lidsFollow;
        public ParelBoolSetting converge;
        public ParelFloatSetting doubleBlink, blinkShortest, blinkLongest, blinkClosing, blinkOpening;
        public ParelFloatSetting lidShortest, lidLongest, lidClosing, lidOpening;
        public ParelFloatSetting trackedSideways, trackedUpDown, trackedSmoothing;
        public ParelChoiceSetting trackedLids;
    }
}
