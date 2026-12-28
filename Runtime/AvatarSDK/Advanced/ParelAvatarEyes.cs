using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>How the eyes wander, find faces and blink, and what eye tracking moves.</summary>
    [CreateAssetMenu(fileName = "Eyes & Blinking", menuName = "ParelVR/Avatars/Advanced/Eyes & Blinking", order = 20)]
    public sealed partial class ParelAvatarEyes : ParelAvatarSection
    {
        public enum TrackedLids
        {
            BlinkShapes = 0,
            EyelidBones = 1,
            Both = 2,
            Nothing = 3,
        }

        public override string Title => "Eyes & Blinking";

        public override IReadOnlyList<ParelSettingSpec> Settings => All;

        public float PoseSideways => GazeSidewaysSpec.Of(gazeSideways);
        public float PoseUpDown => GazeUpDownSpec.Of(gazeUpDown);
        public float FaceDistance => FaceDistanceSpec.Of(faceDistance);
        public float FaceAngle => FaceAngleSpec.Of(faceAngle);
        public float FaceChance(float confidence) => Mathf.Lerp(FaceChanceShySpec.Of(faceChanceShy), FaceChanceBoldSpec.Of(faceChanceBold), confidence) / 100f;
        public float FaceHold(float confidence) => Mathf.Lerp(FaceHoldShySpec.Of(faceHoldShy), FaceHoldBoldSpec.Of(faceHoldBold), confidence) / 100f;
        public float Hold(float excitement) => Mathf.Lerp(HoldCalmSpec.Of(holdCalm), HoldExcitedSpec.Of(holdExcited), excitement);
        public float Speed(float excitement) => Mathf.Lerp(SpeedCalmSpec.Of(speedCalm), SpeedExcitedSpec.Of(speedExcited), excitement);
        public float CentrePull => CentrePullSpec.Of(centrePull);
        public float Jitter => JitterSpec.Of(jitter);
        public bool Converge => ConvergeSpec.Of(converge);
        public float LidsFollow => LidsFollowSpec.Of(lidsFollow) / 100f;

        public float DoubleBlink => DoubleBlinkSpec.Of(doubleBlink) / 100f;
        public float BlinkShortest => BlinkShortestSpec.Of(blinkShortest);
        public float BlinkLongest => Mathf.Max(BlinkShortest, BlinkLongestSpec.Of(blinkLongest));
        public float BlinkClosing => BlinkClosingSpec.Of(blinkClosing);
        public float BlinkOpening => BlinkOpeningSpec.Of(blinkOpening);
        public float LidShortest => LidShortestSpec.Of(lidShortest);
        public float LidLongest => Mathf.Max(LidShortest, LidLongestSpec.Of(lidLongest));
        public float LidClosing => LidClosingSpec.Of(lidClosing);
        public float LidOpening => LidOpeningSpec.Of(lidOpening);

        public float TrackedSideways => TrackedSidewaysSpec.Of(trackedSideways);
        public float TrackedUpDown => TrackedUpDownSpec.Of(trackedUpDown);
        public float TrackedSmoothing => TrackedSmoothingSpec.Of(trackedSmoothing);
        public TrackedLids TrackedLidsMove => (TrackedLids)TrackedLidsSpec.Of(trackedLids);
        public bool TrackedLidsOnShapes => TrackedLidsMove == TrackedLids.BlinkShapes || TrackedLidsMove == TrackedLids.Both;
        public bool TrackedLidsOnBones => TrackedLidsMove == TrackedLids.EyelidBones || TrackedLidsMove == TrackedLids.Both;

        /// <summary>An eye tracker's gaze, degrees right and up, held to the tracked limits.</summary>
        public Vector2 TrackedAim(Vector2 degrees) => new Vector2(Mathf.Clamp(degrees.x, -TrackedSideways, TrackedSideways), Mathf.Clamp(degrees.y, -TrackedUpDown, TrackedUpDown));

        /// <summary>How far tracked eyes move toward a new reading over <paramref name="deltaTime"/> seconds of smoothing.</summary>
        public float TrackedEase(float deltaTime) => TrackedSmoothing <= 0f ? 1f : 1f - Mathf.Exp(-deltaTime / TrackedSmoothing);

        public override IEnumerable<string> Conflicts()
        {
            if (BlinkLongestSpec.Of(blinkLongest) < BlinkShortest) yield return "Blink shapes: the longest gap between blinks is shorter than the shortest.";
            if (LidLongestSpec.Of(lidLongest) < LidShortest) yield return "Eyelid bones: the longest gap between blinks is shorter than the shortest.";
        }
    }
}
