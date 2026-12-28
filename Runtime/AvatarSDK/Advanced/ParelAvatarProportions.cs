using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>The avatar's size when it goes on, and how its arms follow the controllers.</summary>
    [CreateAssetMenu(fileName = "Proportions", menuName = "ParelVR/Avatars/Advanced/Proportions", order = 11)]
    public sealed class ParelAvatarProportions : ParelAvatarSection
    {
        public enum Size { AsUploaded = 0, PlayersHeight = 1, SetEyeHeight = 2 }

        private const string Group = "Size and proportions";

        public static readonly ParelChoiceSpec StartingSizeSpec = new ParelChoiceSpec(nameof(startingSize), Group, "Starting size", 0,
            new[] { "As uploaded", "The player's height", "Set eye height" },
            "The avatar's size when it goes on. The player's height matches their eye height or arm span, whichever they measure by. A size the player picks in their own settings still wins.");
        public static readonly ParelFloatSpec StartingEyeHeightSpec = new ParelFloatSpec(nameof(startingEyeHeight), Group, "Set eye height", 1.61f, 0.5f, 5f, "m",
            "The eye height the avatar starts at when Starting size is Set eye height.");
        public static readonly ParelChoiceSpec ArmMotionSpec = new ParelChoiceSpec(nameof(armMotion), Group, "Arms", 0,
            new[] { "Hands on the controllers", "In proportion" },
            "In proportion: the hands move around the shoulders by the avatar's arm span against the player's, so short or long arms reach as far as the player's do. Pointers stay on the controllers.");

        private static readonly ParelSettingSpec[] All = { StartingSizeSpec, StartingEyeHeightSpec, ArmMotionSpec };

        public ParelChoiceSetting startingSize;
        public ParelFloatSetting startingEyeHeight;
        public ParelChoiceSetting armMotion;

        public override string Title => "Size and proportions";

        public override IReadOnlyList<ParelSettingSpec> Settings => All;

        public override IEnumerable<string> Conflicts()
        {
            if (IsOn(StartingEyeHeightSpec) && StartingSize != Size.SetEyeHeight) yield return "Set eye height is on but Starting size is not Set eye height, so it does nothing.";
        }

        public Size StartingSize => (Size)StartingSizeSpec.Of(startingSize);
        public float StartingEyeHeight => StartingEyeHeightSpec.Of(startingEyeHeight);
        public bool ArmsInProportion => ArmMotionSpec.Of(armMotion) == 1;
    }
}
