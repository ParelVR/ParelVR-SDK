using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>Where the hands sit on the controllers, how the fingers move, the avatar's own hand shapes and gestures.</summary>
    [CreateAssetMenu(fileName = "Hands and Fingers", menuName = "ParelVR/Avatars/Advanced/Hands and Fingers", order = 16)]
    public sealed partial class ParelAvatarHands : ParelAvatarSection
    {
        public const int FirstCustomGesture = 8, MaxCustomGestures = 8;

        /// <summary>What a hand shape is for: one of the eight gestures made with a controller, or holding an item.</summary>
        public enum ShapeFor { Neutral = 0, Fist = 1, Open = 2, Point = 3, Victory = 4, RockNRoll = 5, Gun = 6, ThumbsUp = 7, Holding = 100 }

        public enum FingerIs { Any = 0, Open = 1, Curled = 2 }

        [Serializable]
        public struct FingerShape
        {
            [Range(0f, 1f), Tooltip("0 straight, 1 closed into the palm, in the rig's own range (finger ranges don't apply).")]
            public float curl;
            [Range(-1f, 1f), Tooltip("Below 0 closer to the next finger, above 0 fanned out.")]
            public float spread;
        }

        [Serializable]
        public struct HandShape
        {
            public ShapeFor shapeFor;
            public FingerShape thumb, index, middle, ring, little;

            public FingerShape Finger(int finger) => finger switch { 0 => thumb, 1 => index, 2 => middle, 3 => ring, _ => little };

            /// <summary>The hand driver's value for a finger: x 1 straight to -1 curled, y the spread.</summary>
            public Vector2 DriverValue(int finger)
            {
                FingerShape f = Finger(finger);
                return new Vector2(1f - 2f * Mathf.Clamp01(f.curl), Mathf.Clamp(f.spread, -1f, 1f));
            }
        }

        [Serializable]
        public struct CustomGesture
        {
            [Tooltip("Shown in the debug view.")]
            public string name;
            public FingerIs thumb, index, middle, ring, little;

            public FingerIs Finger(int finger) => finger switch { 0 => thumb, 1 => index, 2 => middle, 3 => ring, _ => little };
        }

        /// <summary>A hand's offset: metres along its own directions and degrees about them.</summary>
        public readonly struct HandOffset
        {
            public readonly float Fingers, Thumb, Back, FingersUp, FingersToThumb, ThumbUp;

            public HandOffset(float fingers, float thumb, float back, float fingersUp, float fingersToThumb, float thumbUp)
            {
                Fingers = fingers;
                Thumb = thumb;
                Back = back;
                FingersUp = fingersUp;
                FingersToThumb = fingersToThumb;
                ThumbUp = thumbUp;
            }

            public bool IsNone => Fingers == 0f && Thumb == 0f && Back == 0f && FingersUp == 0f && FingersToThumb == 0f && ThumbUp == 0f;
        }

        [Tooltip("The hand's shape for a gesture made with a controller, or while holding an item. Tracked fingers keep the player's own.")]
        public List<HandShape> handShapes = new List<HandShape>();

        [Tooltip("Extra gestures read from tracked fingers, numbered 8 and up in GestureLeft and GestureRight. Used when none of the eight standard gestures matches.")]
        public List<CustomGesture> customGestures = new List<CustomGesture>();

        public override string Title => "Hands and fingers";

        public override string Summary
        {
            get
            {
                string summary = base.Summary;
                if (handShapes.Count > 0) summary += ", " + handShapes.Count + (handShapes.Count == 1 ? " hand shape" : " hand shapes");
                if (customGestures.Count > 0) summary += ", " + customGestures.Count + (customGestures.Count == 1 ? " custom gesture" : " custom gestures");
                return summary;
            }
        }

        public override IReadOnlyList<ParelSettingSpec> Settings => All;

        public float FingerSpeed => FingerSpeedSpec.Of(fingerSpeed);
        public float CurledFrom => CurledFromSpec.Of(curledFrom);
        public float OpenBelow => OpenBelowSpec.Of(openBelow);
        public float ThumbDownFrom => ThumbDownFromSpec.Of(thumbDownFrom);

        public bool HasOffsets
        {
            get
            {
                foreach (ParelSettingSpec spec in OffsetSpecs)
                {
                    if (IsOn(spec)) return true;
                }
                return false;
            }
        }

        public HandOffset Offset(bool left) => left
            ? new HandOffset(LeftFingersSpec.Of(leftFingers) / 100f, LeftThumbSpec.Of(leftThumb) / 100f, LeftBackSpec.Of(leftBack) / 100f,
                LeftFingersUpSpec.Of(leftFingersUp), LeftFingersToThumbSpec.Of(leftFingersToThumb), LeftThumbUpSpec.Of(leftThumbUp))
            : new HandOffset(RightFingersSpec.Of(rightFingers) / 100f, RightThumbSpec.Of(rightThumb) / 100f, RightBackSpec.Of(rightBack) / 100f,
                RightFingersUpSpec.Of(rightFingersUp), RightFingersToThumbSpec.Of(rightFingersToThumb), RightThumbUpSpec.Of(rightThumbUp));

        /// <summary>
        /// The avatar's hand shape for a gesture a controller picked (-1 when the fingers are tracked), or for holding
        /// an item when <paramref name="holding"/>.
        /// </summary>
        public bool TryShape(int gesture, bool holding, out HandShape shape)
        {
            shape = default;
            if (gesture < 0 || (!holding && gesture >= FirstCustomGesture)) return false;
            ShapeFor wanted = holding ? ShapeFor.Holding : (ShapeFor)gesture;
            foreach (HandShape s in handShapes)
            {
                if (s.shapeFor != wanted) continue;
                shape = s;
                return true;
            }
            return false;
        }

        public bool HasHoldingShape => handShapes.Exists(s => s.shapeFor == ShapeFor.Holding);

        /// <summary>The first custom gesture the curls (0 straight, 1 curled; thumb first) match, or 0.</summary>
        public int CustomGestureFor(float thumb, float index, float middle, float ring, float little)
        {
            for (int g = 0; g < Mathf.Min(customGestures.Count, MaxCustomGestures); g++)
            {
                CustomGesture c = customGestures[g];
                if (Matches(c.thumb, thumb, ThumbDownFrom, ThumbDownFrom) && Matches(c.index, index, CurledFrom, OpenBelow) && Matches(c.middle, middle, CurledFrom, OpenBelow)
                    && Matches(c.ring, ring, CurledFrom, OpenBelow) && Matches(c.little, little, CurledFrom, OpenBelow))
                {
                    return FirstCustomGesture + g;
                }
            }
            return 0;
        }

        public string GestureName(int gesture)
        {
            int custom = gesture - FirstCustomGesture;
            if (custom < 0) return gesture >= 0 && gesture <= (int)ShapeFor.ThumbsUp ? ((ShapeFor)gesture).ToString() : "";
            if (custom >= customGestures.Count) return "Custom " + gesture;
            return string.IsNullOrEmpty(customGestures[custom].name) ? "Custom " + gesture : customGestures[custom].name;
        }

        private static bool Matches(FingerIs wanted, float curl, float curledFrom, float openBelow) => wanted switch
        {
            FingerIs.Open => curl < openBelow,
            FingerIs.Curled => curl > curledFrom,
            _ => true,
        };

        public override IEnumerable<string> Conflicts()
        {
            if (OpenBelow >= CurledFrom) yield return "A finger counts as open below a curl that is not under where it counts as curled.";
            var seen = new HashSet<ShapeFor>();
            foreach (HandShape s in handShapes)
            {
                if (!seen.Add(s.shapeFor)) yield return $"There is more than one hand shape for {s.shapeFor}; only the first is used.";
            }
            if (customGestures.Count > MaxCustomGestures) yield return $"Only the first {MaxCustomGestures} custom gestures are used.";
            var patterns = new HashSet<int>();
            for (int g = 0; g < customGestures.Count; g++)
            {
                CustomGesture c = customGestures[g];
                string label = string.IsNullOrEmpty(c.name) ? "#" + (g + 1) : c.name;
                int pattern = 0;
                for (int f = 0; f < 5; f++) pattern = pattern * 3 + (int)c.Finger(f);
                if (pattern == 0) yield return $"Custom gesture {label} matches any hand, so no later one is ever used.";
                else if (!patterns.Add(pattern)) yield return $"Custom gesture {label} has the same fingers as an earlier one, so it is never used.";
            }
        }
    }
}
