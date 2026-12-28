namespace ParelVR.AvatarSDK
{
    public sealed partial class ParelAvatarWalking
    {
        private const string Animation = "Walking animation";
        private const string Crouch = "Crouching in VR";
        private const string Turning = "Turning on the spot on desktop";
        private const string Seats = "Seats";
        private const string Footsteps = "Footstep sounds";
        private const string Ground = "Feet on uneven ground";

        public static readonly ParelFloatSpec WalkFollowSpec = new ParelFloatSpec(nameof(walkFollow), Animation, "Walk blend follows the stick at", 12f, 1f, 60f, "/s",
            "How fast the walk and run blend catches up with how you move. Lower is smoother and slower.");
        public static readonly ParelFloatSpec TurnEaseSpec = new ParelFloatSpec(nameof(turnEase), Animation, "Turning speed eases at", 0f, 0f, 60f, "/s",
            "How fast the turning speed your animator gets catches up. 0 passes it straight through.");
        public static readonly ParelFloatSpec MovePlaybackSpec = new ParelFloatSpec(nameof(movePlayback), Animation, "Moving clips play at", 1f, 0.25f, 3f, "x",
            "Playback speed of the walk, run, crouch and crawl clips while moving. Match it to your clips to stop the feet sliding.");
        public static readonly ParelFloatSpec FallDelaySpec = new ParelFloatSpec(nameof(fallDelay), Animation, "Falling pose after", 0.1f, 0.1f, 1f, "s",
            "How long you are in the air before the falling pose starts.");
        public static readonly ParelFloatSpec LeanKeptSpec = new ParelFloatSpec(nameof(leanKept), Animation, "Walk lean kept in VR", 0.35f, 0f, 1f, "",
            "Share of the walk clips' forward lean the body keeps under your headset.");

        public static readonly ParelFloatSpec CrouchStandingSpec = new ParelFloatSpec(nameof(crouchStanding), Crouch, "Standing upright from", 0.9f, 0.3f, 1f, "",
            "Your head's height, as a share of the avatar's standing head height, at or above which the avatar stands fully upright.");
        public static readonly ParelFloatSpec CrouchFullSpec = new ParelFloatSpec(nameof(crouchFull), Crouch, "Fully crouched at", 0.5f, 0f, 0.9f, "",
            "Your head's height, as a share of the avatar's standing head height, at or below which the avatar is fully crouched.");
        public static readonly ParelFloatSpec CrouchStateSpec = new ParelFloatSpec(nameof(crouchState), Crouch, "Crouching state below", 0.35f, 0f, 1f, "",
            "Crouch blend (1 standing, 0 fully crouched) below which your animator's crouching state is on.");

        public static readonly ParelFloatSpec TurnStepTimeSpec = new ParelFloatSpec(nameof(turnStepTime), Turning, "Step takes", 0.25f, 0.05f, 2f, "s",
            "How long one foot's step takes when the body turns on the spot.");
        public static readonly ParelFloatSpec TurnStepAngleSpec = new ParelFloatSpec(nameof(turnStepAngle), Turning, "Foot steps once twisted", 30f, 5f, 180f, "°",
            "How far a planted foot twists from where the pose wants it before it steps.");
        public static readonly ParelFloatSpec TurnStepDistanceSpec = new ParelFloatSpec(nameof(turnStepDistance), Turning, "...or once off by", 0.18f, 0.02f, 1f, "",
            "How far a planted foot is from where the pose wants it, as a share of the leg's length, before it steps.");
        public static readonly ParelFloatSpec TurnStepLiftSpec = new ParelFloatSpec(nameof(turnStepLift), Turning, "Foot lifts", 0.08f, 0f, 0.5f, "",
            "How high a stepping foot lifts at the middle of its step, as a share of the leg's length.");

        public static readonly ParelFloatSpec SeatUpSpec = new ParelFloatSpec(nameof(seatUp), Seats, "Hips sit higher by", 0f, -30f, 30f, "cm",
            "Moves the hips up from where a seat puts them (below 0 down), at the avatar's uploaded size, so thick or thin legs sit on the seat.");
        public static readonly ParelFloatSpec SeatForwardSpec = new ParelFloatSpec(nameof(seatForward), Seats, "Hips sit forward by", 0f, -30f, 30f, "cm",
            "Moves the hips forward from where a seat puts them (below 0 back), at the avatar's uploaded size.");

        public static readonly ParelFloatSpec FootstepVolumeSpec = new ParelFloatSpec(nameof(footstepVolume), Footsteps, "Footstep volume", 0.6f, 0f, 1f, "",
            "Volume of the step, run, jump and landing sounds.");
        public static readonly ParelFloatSpec FootstepFarSpec = new ParelFloatSpec(nameof(footstepFar), Footsteps, "Footsteps heard up to", 10f, 1f, ParelSpatialAudioSource.MaxFar, "m",
            "How far away other players hear your footsteps. They fade out on the way there.");
        public static readonly ParelFloatSpec RunSoundsFromSpec = new ParelFloatSpec(nameof(runSoundsFrom), Footsteps, "Run sounds from", 2.5f, 0.5f, 10f, "m/s",
            "Moving at least this fast plays the run sounds instead of the step sounds.");
        public static readonly ParelFloatSpec PitchVariesSpec = new ParelFloatSpec(nameof(pitchVaries), Footsteps, "Pitch varies by", 5f, 0f, 30f, "%",
            "How far each sound's pitch may move up or down at random, so steps don't sound the same.");

        public static readonly ParelBoolSpec GroundFeetSpec = new ParelBoolSpec(nameof(groundFeet), Ground, "Feet follow uneven ground", false,
            "Moves each foot up or down to the ground under it and tilts it with the ground, on steps, slopes and rocks. On desktop the hips come down for a foot on lower ground; in VR the hips are your headset's, so a leg reaches as far as it can. Feet on trackers are left alone.");
        public static readonly ParelFloatSpec SoleRaiseSpec = new ParelFloatSpec(nameof(soleRaise), Ground, "Planted feet sit higher by", 0f, -5f, 15f, "cm",
            "With feet following the ground: raises planted feet (below 0 lowers them), for heels or thick soles that sink into the floor.");
        public static readonly ParelFloatSpec FootTiltSpec = new ParelFloatSpec(nameof(footTilt), Ground, "Feet tilt with the ground up to", 35f, 0f, 60f, "°",
            "With feet following the ground: how far a planted foot tilts to lie on a slope.");

        private static readonly ParelSettingSpec[] All =
        {
            WalkFollowSpec, TurnEaseSpec, MovePlaybackSpec, FallDelaySpec, LeanKeptSpec,
            CrouchStandingSpec, CrouchFullSpec, CrouchStateSpec,
            TurnStepTimeSpec, TurnStepAngleSpec, TurnStepDistanceSpec, TurnStepLiftSpec,
            SeatUpSpec, SeatForwardSpec,
            FootstepVolumeSpec, FootstepFarSpec, RunSoundsFromSpec, PitchVariesSpec,
            GroundFeetSpec, SoleRaiseSpec, FootTiltSpec,
        };

        public ParelFloatSetting walkFollow, turnEase, movePlayback, fallDelay, leanKept;
        public ParelFloatSetting crouchStanding, crouchFull, crouchState;
        public ParelFloatSetting turnStepTime, turnStepAngle, turnStepDistance, turnStepLift;
        public ParelFloatSetting seatUp, seatForward;
        public ParelFloatSetting footstepVolume, footstepFar, runSoundsFrom, pitchVaries;
        public ParelBoolSetting groundFeet;
        public ParelFloatSetting soleRaise, footTilt;
    }
}
