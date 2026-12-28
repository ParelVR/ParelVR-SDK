namespace ParelVR.AvatarSDK
{
    public sealed partial class ParelAvatarBodyIK
    {
        private const string VrSpine = "VR body: spine";
        private const string VrSteps = "VR body: steps";
        private const string VrFeet = "VR body: feet";
        private const string VrRoomWalk = "VR body: walking in the room";
        private const string VrArms = "VR body: arms and shoulders";
        private const string Trackers = "Full-body trackers";
        private const string Desktop = "Desktop";

        public static readonly ParelFloatSpec HipsBackWhenCrouchingSpec = new ParelFloatSpec(nameof(hipsBackWhenCrouching), VrSpine, "Hips back when crouching", 1f, 0f, 1f, "",
            "How far the hips move back behind the feet as the head goes down.");
        public static readonly ParelFloatSpec BowMaxSpec = new ParelFloatSpec(nameof(bowMax), VrSpine, "Most forward bow", 75f, 0f, 90f, "°",
            "How far the torso may bow forward at the hips when the head tips down.");
        public static readonly ParelFloatSpec SquatLeanLowSpec = new ParelFloatSpec(nameof(squatLeanLow), VrSpine, "Lean in a crouch", 0f, 0f, 60f, "°",
            "How far the chest leans forward in a shallow crouch.");
        public static readonly ParelFloatSpec SquatLeanDeepSpec = new ParelFloatSpec(nameof(squatLeanDeep), VrSpine, "Lean in a deep squat", 40f, 0f, 80f, "°",
            "How far the chest leans forward in a full-depth squat.");
        public static readonly ParelFloatSpec SpineGiveSpec = new ParelFloatSpec(nameof(spineGive), VrSpine, "Spine give", 0f, 0f, 0.1f, "m",
            "How much of a small drop in head height the spine takes before the knees bend, at the avatar's size.");

        public static readonly ParelFloatSpec StepDistanceSpec = new ParelFloatSpec(nameof(stepDistance), VrSteps, "Step after moving", 0.12f, 0.02f, 0.5f, "m",
            "How far the body moves off the feet before a foot steps, at the avatar's size.");
        public static readonly ParelFloatSpec StepAngleSpec = new ParelFloatSpec(nameof(stepAngle), VrSteps, "Step after turning", 60f, 10f, 120f, "°",
            "How far the body turns before the feet step round.");
        public static readonly ParelFloatSpec StepSpeedSpec = new ParelFloatSpec(nameof(stepSpeed), VrSteps, "Step speed", 3f, 1f, 10f, "",
            "How fast each step happens.");
        public static readonly ParelFloatSpec SpeedLeadSpec = new ParelFloatSpec(nameof(speedLead), VrSteps, "Steps lead the body", 0.4f, 0f, 1f, "",
            "How far ahead of a moving body the next step lands.");
        public static readonly ParelFloatSpec SpeedLeadMaxSpec = new ParelFloatSpec(nameof(speedLeadMax), VrSteps, "Most lead", 0.4f, 0f, 2f, "m",
            "The furthest ahead a step may land, at the avatar's size.");
        public static readonly ParelFloatSpec RootSpeedSpec = new ParelFloatSpec(nameof(rootSpeed), VrSteps, "Body follow speed", 20f, 1f, 60f, "",
            "How fast the avatar's root catches up with the body.");

        public static readonly ParelFloatSpec FootTurnSpeedSpec = new ParelFloatSpec(nameof(footTurnSpeed), VrFeet, "Foot turn speed", 120f, 10f, 720f, "°/s",
            "How fast a planted foot turns to follow the body round.");
        public static readonly ParelFloatSpec FootTurnAfterSpec = new ParelFloatSpec(nameof(footTurnAfter), VrFeet, "Foot turns after", 25f, 0f, 90f, "°",
            "How far the body turns before a planted foot starts turning with it.");
        public static readonly ParelFloatSpec KneesOutSpec = new ParelFloatSpec(nameof(kneesOut), VrFeet, "Knees out", 0.2f, 0f, 1f, "",
            "How far the knees point out to the sides.");
        public static readonly ParelFloatSpec MaxLegStretchSpec = new ParelFloatSpec(nameof(maxLegStretch), VrFeet, "Most leg stretch", 1.03f, 1f, 1.2f, "×",
            "How far a leg may reach past its own length before the foot steps.");
        public static readonly ParelFloatSpec FeetReturnAfterSpec = new ParelFloatSpec(nameof(feetReturnAfter), VrFeet, "Feet return after", 0.35f, 0f, 3f, "s",
            "How long the player stands still before feet left out to one side step back under the body.");

        public static readonly ParelFloatSpec RoomWalkStartSpec = new ParelFloatSpec(nameof(roomWalkStart), VrRoomWalk, "Walk starts above", 0.55f, 0.1f, 2f, "m/s",
            "How fast the head must move, walking in the room, for the walk animation to play.");
        public static readonly ParelFloatSpec RoomWalkStopSpec = new ParelFloatSpec(nameof(roomWalkStop), VrRoomWalk, "Walk stops below", 0.2f, 0.05f, 2f, "m/s",
            "How slow the head must get for the walk animation to stop. Never above Walk starts above.");
        public static readonly ParelFloatSpec RoomWalkDistanceSpec = new ParelFloatSpec(nameof(roomWalkDistance), VrRoomWalk, "Walk starts after", 0.22f, 0f, 1f, "m",
            "How far the head must travel one way before the walk starts, so dancing in place stays still.");

        public static readonly ParelFloatSpec ElbowsOutSpec = new ParelFloatSpec(nameof(elbowsOut), VrArms, "Elbows out", 0.2f, 0f, 1f, "",
            "How far the elbows point away from the body with the hands low. Up by the head they point out three times as far.");
        /// <summary>How many times further out the elbows point with the hands up by the head than with them low.</summary>
        public const float ElbowsOutHandsUp = 3f;
        public static readonly ParelFloatSpec ElbowsHangSpec = new ParelFloatSpec(nameof(elbowsHang), VrArms, "Elbows hang", 0.95f, 0f, 1f, "",
            "How much the elbows hang down under the arms.");
        public static readonly ParelFloatSpec ForearmTwistShareSpec = new ParelFloatSpec(nameof(forearmTwistShare), VrArms, "Forearm twist share", 0.5f, 0f, 1f, "",
            "How much of the hand's twist the forearm takes.");
        public static readonly ParelFloatSpec SoftReachFromSpec = new ParelFloatSpec(nameof(softReachFrom), VrArms, "Arm eases out from", 0.9f, 0.5f, 1f, "× arm",
            "Share of the arm's length where it starts straightening slowly instead of locking.");
        public static readonly ParelFloatSpec MostReachSpec = new ParelFloatSpec(nameof(mostReach), VrArms, "Most reach", 1.08f, 1f, 1.3f, "× arm",
            "Share of the arm's length the hand may reach before it stops short of the controller.");
        public static readonly ParelFloatSpec PalmsDownElbowsOutSpec = new ParelFloatSpec(nameof(palmsDownElbowsOut), VrArms, "Palms down: elbows out", 0.7f, 0f, 1f, "",
            "How far the elbows swing out when the palms face down.");
        public static readonly ParelFloatSpec PalmsDownElbowDropSpec = new ParelFloatSpec(nameof(palmsDownElbowDrop), VrArms, "Palms down: elbows drop", 0.35f, 0f, 1f, "",
            "How far the elbows drop as they swing out with the palms down.");
        public static readonly ParelFloatSpec ShoulderLiftMaxSpec = new ParelFloatSpec(nameof(shoulderLiftMax), VrArms, "Most shoulder lift", 25f, 0f, 60f, "°",
            "How far the collarbones lift when the hands go up.");
        public static readonly ParelFloatSpec ShoulderForwardMaxSpec = new ParelFloatSpec(nameof(shoulderForwardMax), VrArms, "Most shoulder reach", 18f, 0f, 45f, "°",
            "How far the collarbones come forward when the hands reach ahead.");

        public static readonly ParelFloatSpec ShouldersRaiseSpec = new ParelFloatSpec(nameof(shouldersRaise), Trackers, "Shoulders raise", 0.4f, 0f, 1f, "",
            "How much the shoulders lift with the hands.");
        public static readonly ParelFloatSpec ShouldersReachSpec = new ParelFloatSpec(nameof(shouldersReach), Trackers, "Shoulders reach", 0.3f, 0f, 1f, "",
            "How much the shoulders come forward with the hands.");
        public static readonly ParelFloatSpec ChestTurnMaxSpec = new ParelFloatSpec(nameof(chestTurnMax), Trackers, "Most chest turn", 90f, 0f, 180f, "°",
            "How far the chest may turn away from the hips.");
        public static readonly ParelFloatSpec HipTurnMaxSpec = new ParelFloatSpec(nameof(hipTurnMax), Trackers, "Most hip turn", 90f, 0f, 180f, "°",
            "How far the hips may turn away from the chest, when both are tracked.");
        public static readonly ParelBoolSpec HandsOffChestSpec = new ParelBoolSpec(nameof(handsOffChest), Trackers, "Keep hands out of the chest", true,
            "Stop the hands and forearms going inside the chest.");
        public static readonly ParelFloatSpec ChestSizeSpec = new ParelFloatSpec(nameof(chestSize), Trackers, "Chest size", 0.07f, 0f, 0.3f, "m",
            "Radius of the chest the hands are kept out of, at 1.6 m tall.");
        public static readonly ParelFloatSpec HandSizeSpec = new ParelFloatSpec(nameof(handSize), Trackers, "Hand size", 0.01f, 0f, 0.1f, "m",
            "Radius of each hand and forearm, at 1.6 m tall.");
        public static readonly ParelFloatSpec HandClearanceSpec = new ParelFloatSpec(nameof(handClearance), Trackers, "Hand clearance", 0.03f, 0f, 0.1f, "m",
            "Gap kept between the hands and the chest, at 1.6 m tall.");
        public static readonly ParelFloatSpec BodyClearanceSpec = new ParelFloatSpec(nameof(bodyClearance), Trackers, "Forearm clearance", 0.05f, 0f, 0.2f, "m",
            "Gap kept between the forearms and the chest, at 1.6 m tall.");
        public static readonly ParelBoolSpec ProtectElbowsSpec = new ParelBoolSpec(nameof(protectElbows), Trackers, "Protect elbows", true,
            "Keep the elbows from bending backwards.");
        public static readonly ParelFloatSpec KneesToToesSpec = new ParelFloatSpec(nameof(kneesToToes), Trackers, "Knees follow the toes", 0.85f, 0f, 1f, "",
            "How much the knees point where the toes point.");
        public static readonly ParelFloatSpec LegsToWalkTimeSpec = new ParelFloatSpec(nameof(legsToWalkTime), Trackers, "Legs to walk animation", 0.2f, 0f, 1f, "s",
            "How long tracked legs take to hand over to the walk animation when moving with the stick.");
        public static readonly ParelFloatSpec TrackerMatchDistanceSpec = new ParelFloatSpec(nameof(trackerMatchDistance), Trackers, "Tracker match distance", 1f, 0.5f, 2f, "×",
            "How far from a bone a tracker may be at calibration and still be matched to it.");

        public static readonly ParelFloatSpec JumpTakeOffTimeSpec = new ParelFloatSpec(nameof(jumpTakeOffTime), Desktop, "Jump take-off blend", 0.2f, 0.01f, 1f, "s",
            "How long the body takes to blend into the jump pose.");
        public static readonly ParelFloatSpec JumpLandingTimeSpec = new ParelFloatSpec(nameof(jumpLandingTime), Desktop, "Landing blend", 0.1f, 0.01f, 1f, "s",
            "How long the body takes to blend back after landing.");

        private static readonly ParelSettingSpec[] All =
        {
            HipsBackWhenCrouchingSpec, BowMaxSpec, SquatLeanLowSpec, SquatLeanDeepSpec, SpineGiveSpec,
            StepDistanceSpec, StepAngleSpec, StepSpeedSpec, SpeedLeadSpec, SpeedLeadMaxSpec, RootSpeedSpec,
            FootTurnSpeedSpec, FootTurnAfterSpec, KneesOutSpec, MaxLegStretchSpec, FeetReturnAfterSpec,
            RoomWalkStartSpec, RoomWalkStopSpec, RoomWalkDistanceSpec,
            ElbowsOutSpec, ElbowsHangSpec, ForearmTwistShareSpec, SoftReachFromSpec, MostReachSpec, PalmsDownElbowsOutSpec, PalmsDownElbowDropSpec,
            ShoulderLiftMaxSpec, ShoulderForwardMaxSpec,
            ShouldersRaiseSpec, ShouldersReachSpec, ChestTurnMaxSpec, HipTurnMaxSpec, HandsOffChestSpec, ChestSizeSpec, HandSizeSpec,
            HandClearanceSpec, BodyClearanceSpec, ProtectElbowsSpec, KneesToToesSpec, LegsToWalkTimeSpec, TrackerMatchDistanceSpec,
            JumpTakeOffTimeSpec, JumpLandingTimeSpec,
        };
    }
}
