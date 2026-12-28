namespace ParelVR.AvatarSDK
{
    public sealed partial class ParelAvatarHands
    {
        private const string LeftHand = "Left hand on the controller";
        private const string RightHand = "Right hand on the controller";
        private const string Fingers = "Fingers";
        private const string Reading = "Gestures from tracked fingers";

        public static readonly ParelFloatSpec LeftFingersSpec = Move(nameof(leftFingers), LeftHand, "Left hand moves toward the fingers");
        public static readonly ParelFloatSpec LeftThumbSpec = Move(nameof(leftThumb), LeftHand, "Left hand moves toward the thumb");
        public static readonly ParelFloatSpec LeftBackSpec = Move(nameof(leftBack), LeftHand, "Left hand moves toward its back");
        public static readonly ParelFloatSpec LeftFingersUpSpec = Turn(nameof(leftFingersUp), LeftHand, "Left fingers tip up");
        public static readonly ParelFloatSpec LeftFingersToThumbSpec = Turn(nameof(leftFingersToThumb), LeftHand, "Left fingers swing toward the thumb");
        public static readonly ParelFloatSpec LeftThumbUpSpec = Turn(nameof(leftThumbUp), LeftHand, "Left thumb rolls up");
        public static readonly ParelFloatSpec RightFingersSpec = Move(nameof(rightFingers), RightHand, "Right hand moves toward the fingers");
        public static readonly ParelFloatSpec RightThumbSpec = Move(nameof(rightThumb), RightHand, "Right hand moves toward the thumb");
        public static readonly ParelFloatSpec RightBackSpec = Move(nameof(rightBack), RightHand, "Right hand moves toward its back");
        public static readonly ParelFloatSpec RightFingersUpSpec = Turn(nameof(rightFingersUp), RightHand, "Right fingers tip up");
        public static readonly ParelFloatSpec RightFingersToThumbSpec = Turn(nameof(rightFingersToThumb), RightHand, "Right fingers swing toward the thumb");
        public static readonly ParelFloatSpec RightThumbUpSpec = Turn(nameof(rightThumbUp), RightHand, "Right thumb rolls up");

        public static readonly ParelFloatSpec FingerSpeedSpec = new ParelFloatSpec(nameof(fingerSpeed), Fingers, "Finger speed", 22f, 1f, 60f, "/s",
            "How fast the fingers move to a new pose. Lower is smoother and slower.");

        public static readonly ParelFloatSpec CurledFromSpec = new ParelFloatSpec(nameof(curledFrom), Reading, "A finger is curled from", 0.65f, 0f, 1f, "",
            "How far a tracked finger closes (0 straight, 1 closed) before it counts as curled.");
        public static readonly ParelFloatSpec OpenBelowSpec = new ParelFloatSpec(nameof(openBelow), Reading, "A finger is open below", 0.35f, 0f, 1f, "",
            "How straight a tracked finger is (0 straight, 1 closed) to count as open.");
        public static readonly ParelFloatSpec ThumbDownFromSpec = new ParelFloatSpec(nameof(thumbDownFrom), Reading, "The thumb is down from", 0.5f, 0f, 1f, "",
            "How far the tracked thumb closes before it counts as down (a fist rather than a thumbs up).");

        private static readonly ParelSettingSpec[] OffsetSpecs =
        {
            LeftFingersSpec, LeftThumbSpec, LeftBackSpec, LeftFingersUpSpec, LeftFingersToThumbSpec, LeftThumbUpSpec,
            RightFingersSpec, RightThumbSpec, RightBackSpec, RightFingersUpSpec, RightFingersToThumbSpec, RightThumbUpSpec,
        };

        private static readonly ParelSettingSpec[] All =
        {
            LeftFingersSpec, LeftThumbSpec, LeftBackSpec, LeftFingersUpSpec, LeftFingersToThumbSpec, LeftThumbUpSpec,
            RightFingersSpec, RightThumbSpec, RightBackSpec, RightFingersUpSpec, RightFingersToThumbSpec, RightThumbUpSpec,
            FingerSpeedSpec, CurledFromSpec, OpenBelowSpec, ThumbDownFromSpec,
        };

        public ParelFloatSetting leftFingers, leftThumb, leftBack, leftFingersUp, leftFingersToThumb, leftThumbUp;
        public ParelFloatSetting rightFingers, rightThumb, rightBack, rightFingersUp, rightFingersToThumb, rightThumbUp;
        public ParelFloatSetting fingerSpeed;
        public ParelFloatSetting curledFrom, openBelow, thumbDownFrom;

        private static ParelFloatSpec Move(string field, string group, string label) => new ParelFloatSpec(field, group, label, 0f, -10f, 10f, "cm",
            "Moves the avatar's hand from where the controller puts it, at the avatar's uploaded size.");

        private static ParelFloatSpec Turn(string field, string group, string label) => new ParelFloatSpec(field, group, label, 0f, -90f, 90f, "°",
            "Turns the avatar's hand from how the controller holds it.");
    }
}
