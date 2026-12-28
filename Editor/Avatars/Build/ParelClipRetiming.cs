using System.Collections.Generic;
using System.Linq;
using ParelVR.AvatarSDK;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ParelVR.SDK.Avatars.Build
{
    /// <summary>
    /// Walking clips made for another speed than the game's for their slot go in as retimed copies, so the feet keep pace
    /// with the ground: the game's blend trees can't be changed per avatar, the clips can.
    /// </summary>
    public static class ParelClipRetiming
    {
        public static bool Needed(ParelAvatarSection section) =>
            section is ParelAvatarWalking walking && walking.clips.Any(o => ParelAvatarWalking.Retiming(o) != 1f);

        /// <summary>Swaps each clip that needs it for a retimed copy in the folder, on a section that is the build's own copy.</summary>
        public static void Retime(ParelAvatarWalking walking, string folder, List<string> notes)
        {
            for (int i = 0; i < walking.clips.Count; i++)
            {
                ParelAvatarWalking.ClipOverride o = walking.clips[i];
                float factor = ParelAvatarWalking.Retiming(o);
                if (factor == 1f) continue;
                o.clip = Retimed(o.clip, factor, folder);
                o.madeFor = 0f;
                walking.clips[i] = o;
                notes.Add($"Advanced Descriptor: the {o.slot} clip plays {factor:0.##}x as fast, for the game's {ParelAvatarWalking.GameSpeed(o.slot):0.##} m/s.");
            }
        }

        private static AnimationClip Retimed(AnimationClip clip, float factor, string folder)
        {
            AnimationClip copy = Object.Instantiate(clip);
            copy.hideFlags = HideFlags.None;

            EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(clip);
            AnimationCurve[] curves = bindings.Select(b => Faster(AnimationUtility.GetEditorCurve(clip, b), factor)).ToArray();
            AnimationUtility.SetEditorCurves(copy, bindings, curves);
            foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
            {
                ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                for (int k = 0; k < keys.Length; k++) keys[k].time /= factor;
                AnimationUtility.SetObjectReferenceCurve(copy, binding, keys);
            }

            AnimationEvent[] events = AnimationUtility.GetAnimationEvents(clip);
            foreach (AnimationEvent e in events) e.time /= factor;
            AnimationUtility.SetAnimationEvents(copy, events);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.startTime /= factor;
            settings.stopTime /= factor;
            settings.additiveReferencePoseTime /= factor;
            AnimationUtility.SetAnimationClipSettings(copy, settings);

            AssetDatabase.CreateAsset(copy, AssetDatabase.GenerateUniqueAssetPath($"{folder}/{ParelAssetNames.Safe(clip.name, "Clip")} ({factor:0.##}x).anim"));
            return copy;
        }

        private static AnimationCurve Faster(AnimationCurve curve, float factor)
        {
            Keyframe[] keys = curve.keys;
            for (int k = 0; k < keys.Length; k++)
            {
                keys[k].time /= factor;
                keys[k].inTangent *= factor;
                keys[k].outTangent *= factor;
            }
            return new AnimationCurve(keys) { preWrapMode = curve.preWrapMode, postWrapMode = curve.postWrapMode };
        }
    }
}
