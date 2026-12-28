using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>How the voice moves the face (each sound's shapes and strength, mouth speed, jaw) and face tracking mapped straight to blend shapes.</summary>
    [CreateAssetMenu(fileName = "Lip Sync & Face", menuName = "ParelVR/Avatars/Advanced/Lip Sync & Face", order = 19)]
    public sealed partial class ParelAvatarLipSync : ParelAvatarSection
    {
        /// <summary>The sounds the lip sync analyser hears.</summary>
        public enum Sound { A, I, U, E, O, S }

        public const int SoundCount = 6;

        [Serializable]
        public struct SoundShape
        {
            public Sound sound;
            [Tooltip("Path from the avatar's root to the mesh. Empty: the face mesh lip sync uses.")]
            public string mesh;
            [Tooltip("The blend shape the sound moves.")]
            public string shape;
            [Tooltip("How far the shape goes when the sound is at its loudest, in percent.")]
            public float weight;
        }

        [Serializable]
        public struct TrackedShape
        {
            [Tooltip("The avatar parameter the face tracking app sets, such as v2/JawOpen or FT/v2/JawOpen. Add it to the avatar's Expression Parameters, synced, so everyone sees it.")]
            public string parameter;
            [Tooltip("Path from the avatar's root to the mesh. Empty: the face mesh lip sync uses.")]
            public string mesh;
            [Tooltip("The blend shape it moves. Empty: the shape named like the parameter's last part (JawOpen for v2/JawOpen), in any letter case.")]
            public string shape;
            [Tooltip("How far the shape goes at the parameter's full value, in percent. Negative takes the parameter's negative side, for parameters such as v2/JawX that go both ways.")]
            public float strength;
        }

        [Tooltip("Blend shapes a sound moves in place of its viseme. A sound without rows keeps its viseme. Needs a Lip Sync style other than None.")]
        public List<SoundShape> soundShapes = new List<SoundShape>();
        [Tooltip("Face tracking parameters and the blend shapes they move, on everyone's screen, without an FX layer.")]
        public List<TrackedShape> trackedShapes = new List<TrackedShape>();
        [Tooltip("While this parameter is on, face tracking has the mouth: lip sync and the jaw wait. VRCFaceTracking sets LipTrackingActive. Empty: they never wait.")]
        public string mouthTrackedParameter = "LipTrackingActive";

        private static readonly int[] Visemes = { 10, 12, 14, 11, 13, 7 };

        public override string Title => "Lip Sync & Face";

        public override IReadOnlyList<ParelSettingSpec> Settings => All;

        public override string Summary => $"{ChangedCount} changed, {soundShapes.Count} sound shapes, {trackedShapes.Count} tracked shapes";

        /// <summary>The quietest voice that moves the mouth, as log10 of the voice's level.</summary>
        public float QuietestVolume => QuietestSpec.Of(quietest) / 20f;
        public float LoudestVolume => LoudestSpec.Of(loudest) / 20f;
        public float OpeningTime => OpeningTimeSpec.Of(openingTime);
        public float ClosingTime => ClosingTimeSpec.Of(closingTime);
        public bool JawWithVisemes => JawWithVisemesSpec.Of(jawWithVisemes);
        public float JawResponse => JawResponseSpec.Of(jawResponse);
        public float Strength(Sound sound) => StrengthSpecs[(int)sound].Of(StrengthOf(sound)) / 100f;
        public float JawShare(Sound sound) => JawSpecs[(int)sound].Of(JawOf(sound)) / 100f;
        public bool HasFaceTracking => trackedShapes.Count > 0;

        /// <summary>The game writes the lip sync shapes itself (sound shapes, strengths, face tracking) instead of the analyser writing the visemes.</summary>
        public bool DrivesShapes
        {
            get
            {
                if (soundShapes.Count > 0 || HasFaceTracking) return true;
                for (int s = 0; s < SoundCount; s++)
                {
                    if (Strength((Sound)s) != 1f) return true;
                }
                return false;
            }
        }

        /// <summary>The standard viseme (0 to 14) a sound drives.</summary>
        public static int Viseme(Sound sound) => Visemes[(int)sound];

        public bool HasShapes(Sound sound)
        {
            foreach (SoundShape s in soundShapes)
            {
                if (s.sound == sound) return true;
            }
            return false;
        }

        /// <summary>The blend shape a face tracking row moves: its own, or the parameter's last part.</summary>
        public static string ShapeName(TrackedShape row) =>
            !string.IsNullOrEmpty(row.shape) || string.IsNullOrEmpty(row.parameter) ? row.shape : row.parameter.Substring(row.parameter.LastIndexOf('/') + 1);

        /// <summary>How far the jaw opens (0 to 1) for these sound levels, by sound.</summary>
        public float JawOpening(float[] levels)
        {
            float most = 0f;
            for (int s = 0; s < SoundCount; s++)
            {
                most = Mathf.Max(most, levels[s] * Strength((Sound)s) * JawShare((Sound)s));
            }
            return Mathf.Pow(Mathf.Clamp01(most), JawResponse);
        }

        public override IEnumerable<string> Conflicts()
        {
            if (LoudestVolume <= QuietestVolume) yield return "Loudest voice must be above quietest voice.";
            foreach (SoundShape s in soundShapes)
            {
                if (string.IsNullOrEmpty(s.shape)) yield return $"A sound shape row for {s.sound} has no blend shape.";
                else if (s.weight == 0f) yield return $"The sound shape {s.shape} has weight 0, so {s.sound} never moves it.";
            }
            foreach (TrackedShape t in trackedShapes)
            {
                if (string.IsNullOrEmpty(t.parameter)) yield return "A face tracking row has no parameter.";
                else if (t.strength == 0f) yield return $"The face tracking row for {t.parameter} has strength 0, so it never moves.";
            }
        }
    }
}
