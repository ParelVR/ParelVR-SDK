using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>How the body follows the player: in VR with a headset and controllers, with full-body trackers, and on desktop.</summary>
    [CreateAssetMenu(fileName = "Body IK", menuName = "ParelVR/Avatars/Advanced/Body IK", order = 10)]
    public sealed partial class ParelAvatarBodyIK : ParelAvatarSection
    {
        public ParelFloatSetting hipsBackWhenCrouching, bowMax, squatLeanLow, squatLeanDeep, spineGive;
        public ParelFloatSetting stepDistance, stepAngle, stepSpeed, speedLead, speedLeadMax, rootSpeed;
        public ParelFloatSetting footTurnSpeed, footTurnAfter, kneesOut, maxLegStretch, feetReturnAfter;
        public ParelFloatSetting roomWalkStart, roomWalkStop, roomWalkDistance;
        public ParelFloatSetting elbowsOut, elbowsHang, forearmTwistShare, softReachFrom, mostReach, palmsDownElbowsOut, palmsDownElbowDrop;
        public ParelFloatSetting shoulderLiftMax, shoulderForwardMax;
        public ParelFloatSetting shouldersRaise, shouldersReach, chestTurnMax, hipTurnMax;
        public ParelBoolSetting handsOffChest, protectElbows;
        public ParelFloatSetting chestSize, handSize, handClearance, bodyClearance, kneesToToes, legsToWalkTime, trackerMatchDistance;
        public ParelFloatSetting jumpTakeOffTime, jumpLandingTime;

        public override string Title => "Body IK";

        public override IReadOnlyList<ParelSettingSpec> Settings => All;

        public override IEnumerable<string> Conflicts()
        {
            if (RoomWalkStopSpec.Of(roomWalkStop) > RoomWalkStart) yield return "Walk stops below is higher than Walk starts above, so the walk stops at the start speed.";
            if (SquatLeanLow > SquatLeanDeep) yield return "Lean in a crouch is more than Lean in a deep squat, so the chest straightens as the squat goes deeper.";
            if (SoftReachFrom >= MostReach) yield return "Arm eases out from is at or past Most reach, so the arm locks straight without easing.";
        }

        public float HipsBackWhenCrouching => HipsBackWhenCrouchingSpec.Of(hipsBackWhenCrouching);
        public float BowMax => BowMaxSpec.Of(bowMax);
        public float SquatLeanLow => SquatLeanLowSpec.Of(squatLeanLow);
        public float SquatLeanDeep => SquatLeanDeepSpec.Of(squatLeanDeep);
        public float SpineGive => SpineGiveSpec.Of(spineGive);

        public float StepDistance => StepDistanceSpec.Of(stepDistance);
        public float StepAngle => StepAngleSpec.Of(stepAngle);
        public float StepSpeed => StepSpeedSpec.Of(stepSpeed);
        public float SpeedLead => SpeedLeadSpec.Of(speedLead);
        public float SpeedLeadMax => SpeedLeadMaxSpec.Of(speedLeadMax);
        public float RootSpeed => RootSpeedSpec.Of(rootSpeed);

        public float FootTurnSpeed => FootTurnSpeedSpec.Of(footTurnSpeed);
        public float FootTurnAfter => FootTurnAfterSpec.Of(footTurnAfter);
        public float KneesOut => KneesOutSpec.Of(kneesOut);
        public float MaxLegStretch => MaxLegStretchSpec.Of(maxLegStretch);
        public float FeetReturnAfter => FeetReturnAfterSpec.Of(feetReturnAfter);

        public float RoomWalkStart => RoomWalkStartSpec.Of(roomWalkStart);
        public float RoomWalkStop => Mathf.Min(RoomWalkStopSpec.Of(roomWalkStop), RoomWalkStart);
        public float RoomWalkDistance => RoomWalkDistanceSpec.Of(roomWalkDistance);

        public float ElbowsOut => ElbowsOutSpec.Of(elbowsOut);
        public float ElbowsHang => ElbowsHangSpec.Of(elbowsHang);
        public float ForearmTwistShare => ForearmTwistShareSpec.Of(forearmTwistShare);
        public float SoftReachFrom => SoftReachFromSpec.Of(softReachFrom);
        public float MostReach => MostReachSpec.Of(mostReach);
        public float PalmsDownElbowsOut => PalmsDownElbowsOutSpec.Of(palmsDownElbowsOut);
        public float PalmsDownElbowDrop => PalmsDownElbowDropSpec.Of(palmsDownElbowDrop);
        public float ShoulderLiftMax => ShoulderLiftMaxSpec.Of(shoulderLiftMax);
        public float ShoulderForwardMax => ShoulderForwardMaxSpec.Of(shoulderForwardMax);

        public float ShouldersRaise => ShouldersRaiseSpec.Of(shouldersRaise);
        public float ShouldersReach => ShouldersReachSpec.Of(shouldersReach);
        public float ChestTurnMax => ChestTurnMaxSpec.Of(chestTurnMax);
        public float HipTurnMax => HipTurnMaxSpec.Of(hipTurnMax);
        public bool HandsOffChest => HandsOffChestSpec.Of(handsOffChest);
        public bool ProtectElbows => ProtectElbowsSpec.Of(protectElbows);
        public float ChestSize => ChestSizeSpec.Of(chestSize);
        public float HandSize => HandSizeSpec.Of(handSize);
        public float HandClearance => HandClearanceSpec.Of(handClearance);
        public float BodyClearance => BodyClearanceSpec.Of(bodyClearance);
        public float KneesToToes => KneesToToesSpec.Of(kneesToToes);
        public float LegsToWalkTime => LegsToWalkTimeSpec.Of(legsToWalkTime);
        public float TrackerMatchDistance => TrackerMatchDistanceSpec.Of(trackerMatchDistance);

        public float JumpTakeOffTime => JumpTakeOffTimeSpec.Of(jumpTakeOffTime);
        public float JumpLandingTime => JumpLandingTimeSpec.Of(jumpLandingTime);
    }
}
