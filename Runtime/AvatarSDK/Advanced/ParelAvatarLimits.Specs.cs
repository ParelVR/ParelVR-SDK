namespace ParelVR.AvatarSDK
{
    public sealed partial class ParelAvatarLimits
    {
        private const string Wrists = "VR body: wrists and forearms";
        private const string Fingers = "Fingers";

        public static readonly ParelFloatSpec WristFreeThumbSpec = new ParelFloatSpec(nameof(wristFreeThumb), Wrists, "Wrist bends freely toward the thumb", 18f, 0f, 60f, "°",
            "How far the wrist bends toward the thumb before the elbow turns round to ease it.");
        public static readonly ParelFloatSpec WristFreeLittleSpec = new ParelFloatSpec(nameof(wristFreeLittle), Wrists, "Wrist bends freely toward the little finger", 8f, 0f, 60f, "°",
            "How far the wrist bends toward the little finger before the elbow turns round to ease it.");
        public static readonly ParelFloatSpec WristFreeFlexSpec = new ParelFloatSpec(nameof(wristFreeFlex), Wrists, "Wrist bends freely up and down", 20f, 0f, 90f, "°",
            "How far the wrist bends toward the palm or the back of the hand before the elbow turns round to ease it.");
        public static readonly ParelFloatSpec WristSideTurnSpec = new ParelFloatSpec(nameof(wristSideTurn), Wrists, "Elbow turns for a side bend of", 25f, 1f, 90f, "°",
            "Past the free bend, how much more sideways wrist bend turns the elbow fully round. Smaller turns it sooner.");
        public static readonly ParelFloatSpec WristFlexTurnSpec = new ParelFloatSpec(nameof(wristFlexTurn), Wrists, "Elbow turns for an up-down bend of", 60f, 1f, 180f, "°",
            "Past the free bend, how much more up or down wrist bend turns the elbow fully round. Smaller turns it sooner.");
        public static readonly ParelFloatSpec ForearmUpSpec = new ParelFloatSpec(nameof(forearmUp), Wrists, "Forearm follows toward palm up", 230f, 90f, 360f, "°",
            "How far the hand's turn toward palm up is followed (thumb up is 0, palm up about 110) before the forearm stops turning with it.");
        public static readonly ParelFloatSpec ForearmDownSpec = new ParelFloatSpec(nameof(forearmDown), Wrists, "Forearm follows toward palm down", 200f, 60f, 360f, "°",
            "How far the hand's turn toward palm down is followed (palm down is about 60) before the forearm stops turning with it.");

        public static readonly string[] FingerNames = { "thumb", "index finger", "middle finger", "ring finger", "little finger" };

        public static readonly ParelFloatSpec ThumbOpenSpec = Open(nameof(thumbOpen), "Thumb");
        public static readonly ParelFloatSpec ThumbClosedSpec = Closed(nameof(thumbClosed), "Thumb");
        public static readonly ParelFloatSpec ThumbSpreadSpec = Spread(nameof(thumbSpread), "Thumb");
        public static readonly ParelFloatSpec IndexOpenSpec = Open(nameof(indexOpen), "Index finger");
        public static readonly ParelFloatSpec IndexClosedSpec = Closed(nameof(indexClosed), "Index finger");
        public static readonly ParelFloatSpec IndexSpreadSpec = Spread(nameof(indexSpread), "Index finger");
        public static readonly ParelFloatSpec MiddleOpenSpec = Open(nameof(middleOpen), "Middle finger");
        public static readonly ParelFloatSpec MiddleClosedSpec = Closed(nameof(middleClosed), "Middle finger");
        public static readonly ParelFloatSpec MiddleSpreadSpec = Spread(nameof(middleSpread), "Middle finger");
        public static readonly ParelFloatSpec RingOpenSpec = Open(nameof(ringOpen), "Ring finger");
        public static readonly ParelFloatSpec RingClosedSpec = Closed(nameof(ringClosed), "Ring finger");
        public static readonly ParelFloatSpec RingSpreadSpec = Spread(nameof(ringSpread), "Ring finger");
        public static readonly ParelFloatSpec LittleOpenSpec = Open(nameof(littleOpen), "Little finger");
        public static readonly ParelFloatSpec LittleClosedSpec = Closed(nameof(littleClosed), "Little finger");
        public static readonly ParelFloatSpec LittleSpreadSpec = Spread(nameof(littleSpread), "Little finger");

        private static readonly ParelFloatSpec[] OpenSpecs = { ThumbOpenSpec, IndexOpenSpec, MiddleOpenSpec, RingOpenSpec, LittleOpenSpec };
        private static readonly ParelFloatSpec[] ClosedSpecs = { ThumbClosedSpec, IndexClosedSpec, MiddleClosedSpec, RingClosedSpec, LittleClosedSpec };
        private static readonly ParelFloatSpec[] SpreadSpecs = { ThumbSpreadSpec, IndexSpreadSpec, MiddleSpreadSpec, RingSpreadSpec, LittleSpreadSpec };

        private static ParelFloatSpec Open(string field, string finger) => new ParelFloatSpec(field, Fingers, finger + " opens to", 0f, 0f, 1f, "",
            "The least curl it takes: 0 straight, 1 closed into the palm.");
        private static ParelFloatSpec Closed(string field, string finger) => new ParelFloatSpec(field, Fingers, finger + " closes to", 1f, 0f, 1f, "",
            "The most curl it takes: 0 straight, 1 closed into the palm.");
        private static ParelFloatSpec Spread(string field, string finger) => new ParelFloatSpec(field, Fingers, finger + " spread", 1f, 0f, 1f, "",
            "How far it spreads from its neighbours, from not at all to as far as the rig allows.");

        private static readonly ParelSettingSpec[] All =
        {
            WristFreeThumbSpec, WristFreeLittleSpec, WristFreeFlexSpec, WristSideTurnSpec, WristFlexTurnSpec, ForearmUpSpec, ForearmDownSpec,
            ThumbOpenSpec, ThumbClosedSpec, ThumbSpreadSpec, IndexOpenSpec, IndexClosedSpec, IndexSpreadSpec,
            MiddleOpenSpec, MiddleClosedSpec, MiddleSpreadSpec, RingOpenSpec, RingClosedSpec, RingSpreadSpec,
            LittleOpenSpec, LittleClosedSpec, LittleSpreadSpec,
        };

        public ParelFloatSetting wristFreeThumb, wristFreeLittle, wristFreeFlex, wristSideTurn, wristFlexTurn, forearmUp, forearmDown;
        public ParelFloatSetting thumbOpen, thumbClosed, thumbSpread, indexOpen, indexClosed, indexSpread;
        public ParelFloatSetting middleOpen, middleClosed, middleSpread, ringOpen, ringClosed, ringSpread;
        public ParelFloatSetting littleOpen, littleClosed, littleSpread;

        private ParelFloatSetting OpenSetting(int finger) => finger switch { 0 => thumbOpen, 1 => indexOpen, 2 => middleOpen, 3 => ringOpen, _ => littleOpen };
        private ParelFloatSetting ClosedSetting(int finger) => finger switch { 0 => thumbClosed, 1 => indexClosed, 2 => middleClosed, 3 => ringClosed, _ => littleClosed };
        private ParelFloatSetting SpreadSetting(int finger) => finger switch { 0 => thumbSpread, 1 => indexSpread, 2 => middleSpread, 3 => ringSpread, _ => littleSpread };
    }
}
