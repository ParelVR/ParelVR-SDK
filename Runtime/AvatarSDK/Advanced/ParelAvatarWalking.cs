using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>How the avatar walks: its own clips for the game's locomotion, how the walk follows, crouching, turning on the spot, seats, footstep sounds, feet on uneven ground.</summary>
    [CreateAssetMenu(fileName = "Walking", menuName = "ParelVR/Avatars/Advanced/Walking", order = 17)]
    public sealed partial class ParelAvatarWalking : ParelAvatarSection
    {
        /// <summary>A clip of the game's locomotion. Sideways clips play mirrored for the other side.</summary>
        public enum LocomotionClip
        {
            Idle, Stand, WalkForward, WalkBackward, WalkSideways, WalkForwardSideways, WalkBackwardSideways,
            RunForward, RunBackward, RunSideways, RunForwardSideways, RunBackwardSideways,
            CrouchStill, CrouchForward, CrouchBackward, CrouchSideways, ProneStill, CrawlForward, CrawlSideways,
            Hop, LongFall, Land, HardLand,
        }

        private static readonly string[] OriginalNames =
        {
            "PVR_Idle", "PVR_Walk_Still", "PVR_Walk_Forward", "PVR_Walk_Backward", "PVR_Walk_Strafe", "PVR_Walk_StrafeForward", "PVR_Walk_StrafeBackward",
            "PVR_Run_Forward", "PVR_Run_Backward", "PVR_Run_Strafe", "PVR_Run_StrafeForward", "PVR_Run_StrafeBackward",
            "PVR_Crouch_Still", "PVR_Crouch_Forward", "PVR_Crouch_Backward", "PVR_Crouch_Strafe", "PVR_Crawl_Still", "PVR_Crawl_Forward", "PVR_Crawl_Right",
            "PVR_Air_Short", "PVR_Air_Long", "PVR_Land_Quick", "PVR_Land_Hard",
        };

        /// <summary>The ground speed each game clip is played for at 1x: its place in ParelLocomotion's blend tree over its time scale.</summary>
        private static readonly float[] GameSpeeds =
        {
            0f, 0f, 1.44f, 1.44f, 1.6f, 1.27f, 1.27f,
            3.6f, 3.6f, 3f, 3.56f, 3.56f,
            0f, 1.4f, 1.4f, 1.4f, 0f, 0.5f, 0.5f,
            0f, 0f, 0f, 0f,
        };

        [Serializable]
        public struct ClipOverride
        {
            public LocomotionClip slot;
            [Tooltip("A humanoid clip. Used only while the avatar has no Base layer of its own.")]
            public AnimationClip clip;

            [Tooltip("How fast the clip moves the avatar over the ground at normal speed, in metres per second at the avatar's uploaded size. The build retimes the clip to the game's speed for its slot, so the feet keep pace with the ground. 0: played as it is.")]
            [Min(0f)] public float madeFor;
        }

        [Tooltip("Your own clips for the game's locomotion, used while the avatar has no Base layer of its own.")]
        public List<ClipOverride> clips = new List<ClipOverride>();

        [Tooltip("Played when a foot comes down while walking. One is picked at random each step.")]
        public List<AudioClip> stepSounds = new List<AudioClip>();
        [Tooltip("Played when a foot comes down while running. Empty: the step sounds.")]
        public List<AudioClip> runSounds = new List<AudioClip>();
        [Tooltip("Played when the avatar jumps.")]
        public List<AudioClip> jumpSounds = new List<AudioClip>();
        [Tooltip("Played when the avatar lands after a jump or a fall.")]
        public List<AudioClip> landSounds = new List<AudioClip>();

        public override string Title => "Walking";

        public override string Summary
        {
            get
            {
                string summary = base.Summary;
                if (clips.Count > 0) summary += ", " + clips.Count + (clips.Count == 1 ? " clip" : " clips");
                int sounds = stepSounds.Count + runSounds.Count + jumpSounds.Count + landSounds.Count;
                if (sounds > 0) summary += ", " + sounds + (sounds == 1 ? " sound" : " sounds");
                return summary;
            }
        }

        public override IReadOnlyList<ParelSettingSpec> Settings => All;

        public float WalkFollow => WalkFollowSpec.Of(walkFollow);
        public float TurnEase => TurnEaseSpec.Of(turnEase);
        public float MovePlayback => MovePlaybackSpec.Of(movePlayback);
        public float FallDelay => FallDelaySpec.Of(fallDelay);
        public float LeanKept => LeanKeptSpec.Of(leanKept);
        public float CrouchStanding => CrouchStandingSpec.Of(crouchStanding);
        public float CrouchFull => CrouchFullSpec.Of(crouchFull);
        public float CrouchState => CrouchStateSpec.Of(crouchState);
        public float TurnStepTime => TurnStepTimeSpec.Of(turnStepTime);
        public float TurnStepAngle => TurnStepAngleSpec.Of(turnStepAngle);
        public float TurnStepDistance => TurnStepDistanceSpec.Of(turnStepDistance);
        public float TurnStepLift => TurnStepLiftSpec.Of(turnStepLift);
        public float SeatUp => SeatUpSpec.Of(seatUp) / 100f;
        public float SeatForward => SeatForwardSpec.Of(seatForward) / 100f;
        public float FootstepVolume => FootstepVolumeSpec.Of(footstepVolume);
        public float FootstepFar => FootstepFarSpec.Of(footstepFar);
        public float RunSoundsFrom => RunSoundsFromSpec.Of(runSoundsFrom);
        public float PitchVaries => PitchVariesSpec.Of(pitchVaries) / 100f;
        public bool GroundFeet => GroundFeetSpec.Of(groundFeet);
        public float SoleRaise => SoleRaiseSpec.Of(soleRaise) / 100f;
        public float FootTilt => FootTiltSpec.Of(footTilt);

        public bool HasFootsteps => stepSounds.Count + runSounds.Count + jumpSounds.Count + landSounds.Count > 0;

        /// <summary>The sounds for a foot coming down: the run sounds while running, each list standing in for the other when empty.</summary>
        public List<AudioClip> StepSounds(bool running) => (running && runSounds.Count > 0) || stepSounds.Count == 0 ? runSounds : stepSounds;

        /// <summary>The name of the game's clip a slot replaces.</summary>
        public static string OriginalName(LocomotionClip slot) => OriginalNames[(int)slot];

        /// <summary>The ground speed the game plays a slot's clip for at 1x, in metres per second; 0 for clips that stand still.</summary>
        public static float GameSpeed(LocomotionClip slot) => GameSpeeds[(int)slot];

        /// <summary>How much faster the build plays a clip so it keeps pace with the game's speed for its slot; 1 when it is played as it is.</summary>
        public static float Retiming(ClipOverride o)
        {
            float game = GameSpeed(o.slot);
            if (o.clip == null || o.madeFor <= 0f || game <= 0f) return 1f;
            float factor = game / o.madeFor;
            return Mathf.Abs(factor - 1f) < 0.01f ? 1f : factor;
        }

        /// <summary>The avatar's clip for the game's clip of this name, or null.</summary>
        public AnimationClip ClipFor(string originalName)
        {
            foreach (ClipOverride o in clips)
            {
                if (o.clip != null && OriginalNames[(int)o.slot] == originalName) return o.clip;
            }
            return null;
        }

        public override IEnumerable<string> Conflicts()
        {
            if (CrouchFull >= CrouchStanding) yield return "Fully crouched must be below standing upright.";
            if (!GroundFeet && (IsOn(SoleRaiseSpec) || IsOn(FootTiltSpec))) yield return "Planted feet sitting higher and feet tilting only work with Feet follow uneven ground on.";
            var seen = new HashSet<LocomotionClip>();
            foreach (ClipOverride o in clips)
            {
                if (o.clip == null) yield return $"The {o.slot} clip is empty, so the game's stays.";
                else if (o.clip.legacy) yield return $"The {o.slot} clip is a legacy clip; the Animator can't play it.";
                if (!seen.Add(o.slot)) yield return $"There is more than one {o.slot} clip; only the first is used.";
                if (o.madeFor > 0f && GameSpeed(o.slot) <= 0f) yield return $"The {o.slot} clip stands still in the game, so the speed it was made for is not used.";
                float factor = Retiming(o);
                if (factor > 4f || factor < 0.25f) yield return $"The {o.slot} clip, made for {o.madeFor:0.##} m/s, plays {factor:0.##}x as fast to keep pace with the game's {GameSpeed(o.slot):0.##} m/s.";
            }
            if (stepSounds.Contains(null)) yield return "A step sound is empty.";
            if (runSounds.Contains(null)) yield return "A run sound is empty.";
            if (jumpSounds.Contains(null)) yield return "A jump sound is empty.";
            if (landSounds.Contains(null)) yield return "A landing sound is empty.";
        }
    }
}
