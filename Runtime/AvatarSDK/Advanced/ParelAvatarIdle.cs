using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>Motion while the avatar stands still: breathing, which everyone sees, and shifting weight in VR.</summary>
    [CreateAssetMenu(fileName = "Idle Motion", menuName = "ParelVR/Avatars/Advanced/Idle Motion", order = 18)]
    public sealed partial class ParelAvatarIdle : ParelAvatarSection
    {
        [Tooltip("Path from the avatar's root to the mesh with the breathing blend shape. Empty: no blend shape.")]
        public string breathMesh = "";
        [Tooltip("The blend shape that goes from 0 to 100 with each breath in.")]
        public string breathShape = "";

        public override string Title => "Idle Motion";

        public override IReadOnlyList<ParelSettingSpec> Settings => All;

        public bool Breathe => BreatheSpec.Of(breathe);
        public float BreathsPerMinute => BreathsPerMinuteSpec.Of(breathsPerMinute);
        public float ChestRise => ChestRiseSpec.Of(chestRise);
        public float ShouldersRise => ShouldersRiseSpec.Of(shouldersRise);
        public bool SettlesWhileTalking => SettlesWhileTalkingSpec.Of(settlesWhileTalking);
        public bool HasBreathShape => !string.IsNullOrEmpty(breathMesh) && !string.IsNullOrEmpty(breathShape);
        public bool WeightShift => WeightShiftSpec.Of(weightShift);
        public float SwayBy => SwayBySpec.Of(swayBy) / 100f;
        public float SwayEvery => SwayEverySpec.Of(swayEvery);

        public override IEnumerable<string> Conflicts()
        {
            if (!Breathe && (HasBreathShape || IsOn(BreathsPerMinuteSpec) || IsOn(ChestRiseSpec) || IsOn(ShouldersRiseSpec) || IsOn(SettlesWhileTalkingSpec)))
                yield return "The breathing settings only work with Breathe on.";
            if (string.IsNullOrEmpty(breathMesh) != string.IsNullOrEmpty(breathShape))
                yield return "The breathing blend shape needs both its mesh and its name.";
            if (!WeightShift && (IsOn(SwayBySpec) || IsOn(SwayEverySpec)))
                yield return "Hips sway by and sway about every only work with Shift weight while standing still on.";
        }
    }
}
