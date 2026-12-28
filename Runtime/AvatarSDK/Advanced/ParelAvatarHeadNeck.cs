using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>Which bones turn with the head, how far the head looks past the body, and extra neck bones.</summary>
    [CreateAssetMenu(fileName = "Head and Neck", menuName = "ParelVR/Avatars/Advanced/Head and Neck", order = 13)]
    public sealed class ParelAvatarHeadNeck : ParelAvatarSection
    {
        public const int MaxNeckBones = 8;

        private const string VrTurn = "VR body: head turn";
        private const string DesktopLook = "Desktop: looking around";

        public static readonly ParelFloatSpec ChestWithHeadSpec = new ParelFloatSpec(nameof(chestWithHead), VrTurn, "Chest turns with the head", 0.2f, 0f, 1f, "",
            "Share of the head's turn the chest follows.");
        public static readonly ParelFloatSpec BodyWithHeadSpec = new ParelFloatSpec(nameof(bodyWithHead), VrTurn, "Body turns with the head", 0.1f, 0f, 1f, "",
            "Share of the head's turn the hips and spine follow.");
        public static readonly ParelFloatSpec TurnPastSpec = new ParelFloatSpec(nameof(turnPast), VrTurn, "Head turns past the feet", 25f, 0f, 180f, "°",
            "How far the head may turn from the way the feet face before the whole body turns with it.");
        public static readonly ParelFloatSpec TurnHoldSpec = new ParelFloatSpec(nameof(turnHold), VrTurn, "Body comes round after", 0.6f, 0f, 5f, "s",
            "How long a look to one side is held, standing still, before the body turns to face it.");
        public static readonly ParelFloatSpec TurnSpeedSpec = new ParelFloatSpec(nameof(turnSpeed), VrTurn, "Body turn speed", 40f, 5f, 360f, "°/s",
            "How fast the body comes round under a held look.");
        public static readonly ParelFloatSpec TurnStepSpec = new ParelFloatSpec(nameof(turnStep), VrTurn, "Feet step round past", 12f, 0f, 90f, "°",
            "How far the body comes round before the feet step to face the same way.");
        public static readonly ParelFloatSpec LowestHeadSpec = new ParelFloatSpec(nameof(lowestHead), VrTurn, "Lowest head height", 0.45f, 0f, 2f, "m",
            "How low above the feet the head can take the body down. Below it the body stays and only the view goes lower.");

        public static readonly ParelFloatSpec DesktopChestSpec = new ParelFloatSpec(nameof(desktopChest), DesktopLook, "Chest turns with the look", 0.25f, 0f, 1f, "",
            "Share of the mouse look the chest takes (none while lying down).");
        public static readonly ParelFloatSpec DesktopNeckSpec = new ParelFloatSpec(nameof(desktopNeck), DesktopLook, "Neck turns with the look", 0.35f, 0f, 1f, "",
            "Share of the rest of the look the neck takes; the head takes what is left.");

        private static readonly ParelSettingSpec[] All =
        {
            ChestWithHeadSpec, BodyWithHeadSpec, TurnPastSpec, TurnHoldSpec, TurnSpeedSpec, TurnStepSpec, LowestHeadSpec,
            DesktopChestSpec, DesktopNeckSpec,
        };

        [Serializable]
        public struct NeckBone
        {
            [Tooltip("A bone between the humanoid neck and head (or chest and head).")]
            public ParelBoneRef bone;
            [Range(0f, 1f), Tooltip("Share of the head's turn this bone takes. The head keeps the rest.")]
            public float share;
        }

        public ParelFloatSetting chestWithHead, bodyWithHead, turnPast, turnHold, turnSpeed, turnStep, lowestHead;
        public ParelFloatSetting desktopChest, desktopNeck;

        [Tooltip("Extra neck bones (long necks, snakes): each takes a share of the head's turn so the neck curves with the look, on every player's screen.")]
        public List<NeckBone> neckBones = new List<NeckBone>();

        public override string Title => "Head and neck";

        public override string Summary => neckBones.Count == 0 ? base.Summary : base.Summary + ", " + neckBones.Count + (neckBones.Count == 1 ? " neck bone" : " neck bones");

        public override IReadOnlyList<ParelSettingSpec> Settings => All;

        public override IEnumerable<string> Conflicts()
        {
            if (neckBones.Count > MaxNeckBones) yield return $"Only the first {MaxNeckBones} neck bones are used.";
            float shares = 0f;
            for (int i = 0; i < neckBones.Count; i++)
            {
                ParelBoneRef bone = neckBones[i].bone;
                if (!bone.IsSet) yield return $"Neck bone {i + 1} has no bone.";
                else if (bone.kind == ParelBoneRef.Kind.Humanoid) yield return $"Neck bone {i + 1} is a humanoid bone. Extra neck bones are the ones between the humanoid neck and head.";
                shares += neckBones[i].share;
            }
            if (shares > 1.001f) yield return $"The neck bones' shares add up to {shares:0.##}, more than the whole head turn.";
        }

        public float ChestWithHead => ChestWithHeadSpec.Of(chestWithHead);
        public float BodyWithHead => BodyWithHeadSpec.Of(bodyWithHead);
        public float TurnPast => TurnPastSpec.Of(turnPast);
        public float TurnHold => TurnHoldSpec.Of(turnHold);
        public float TurnSpeed => TurnSpeedSpec.Of(turnSpeed);
        public float TurnStep => TurnStepSpec.Of(turnStep);
        public float LowestHead => LowestHeadSpec.Of(lowestHead);
        public float DesktopChest => DesktopChestSpec.Of(desktopChest);
        public float DesktopNeck => DesktopNeckSpec.Of(desktopNeck);
    }
}
