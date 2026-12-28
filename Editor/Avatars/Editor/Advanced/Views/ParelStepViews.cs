using ParelVR.AvatarSDK;
using UnityEngine;
using static ParelVR.SDK.Avatars.Inspectors.ParelViewCanvas;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// The VR body's steps, feet and room walking groups, from above with forward up, in metres: when the feet step,
    /// where the knees point, and the speeds that start and stop a walk.
    /// </summary>
    internal static class ParelStepViews
    {
        private const float FootLength = 0.25f, FeetApart = 0.2f;

        public static ParelSettingViews.Panel[] Steps(ParelAvatarBodyIK body) => new[]
        {
            new ParelSettingViews.Panel("Step after moving", c => Moving(c, body.StepDistance, ParelAvatarBodyIK.StepDistanceSpec.Game)),
            new ParelSettingViews.Panel("Step after turning", c => Turning(c, body.StepAngle, ParelAvatarBodyIK.StepAngleSpec.Game)),
        };

        public static ParelSettingViews.Panel[] Feet(ParelAvatarBodyIK body) => new[]
        {
            new ParelSettingViews.Panel("Knees out", c => KneesOut(c, body.KneesOut, ParelAvatarBodyIK.KneesOutSpec.Game)),
            new ParelSettingViews.Panel("Foot turns after", c => FootTurn(c, body.FootTurnAfter, ParelAvatarBodyIK.FootTurnAfterSpec.Game)),
        };

        public static ParelSettingViews.Panel[] RoomWalk(ParelAvatarBodyIK body) => new[]
        {
            new ParelSettingViews.Panel("Head speed", c => Speeds(c, body.RoomWalkStart, body.RoomWalkStop, body.RoomWalkDistance)),
        };

        private static void Moving(ParelViewCanvas c, float distance, float game)
        {
            float reach = Mathf.Max(0.26f, Mathf.Max(distance, game) + 0.03f);
            c.Fit(new Rect(-reach, -reach, 2f * reach, 2f * reach));
            Feet(c);
            if (!Mathf.Approximately(distance, game)) c.Ring(Game, 1.5f, Vector2.zero, game, true);
            c.Ring(Value, 2f, Vector2.zero, distance, true);
            c.Label(new Vector2(0f, -distance), $"{distance:0.##} m", TextAnchor.UpperCenter, Value);
        }

        private static void Turning(ParelViewCanvas c, float angle, float game)
        {
            c.Fit(new Rect(-0.36f, -0.22f, 0.72f, 0.58f));
            Feet(c);
            c.Within(Vector2.zero, 0.3f, 0f, angle, game);
            c.Label(Dir(angle) * 0.32f, $"{angle:0}°", TextAnchor.LowerLeft, Value);
        }

        private static void KneesOut(ParelViewCanvas c, float share, float game)
        {
            // The knee aims at forward plus this share of sideways.
            float angle = Mathf.Atan(share) * Mathf.Rad2Deg, gameAngle = Mathf.Atan(game) * Mathf.Rad2Deg;
            c.Fit(new Rect(-0.4f, -0.14f, 0.8f, 0.48f));
            c.Line(Body, 2f, new Vector2(-FeetApart * 0.6f, 0f), new Vector2(FeetApart * 0.6f, 0f));
            foreach (float side in Sides) c.Turn(new Vector2(FeetApart * 0.5f * side, 0f), 0.3f, 0f, angle * side, gameAngle * side);
            c.Label(new Vector2(0f, -0.03f), $"{angle:0}° out", TextAnchor.UpperCenter, Value);
        }

        private static void FootTurn(ParelViewCanvas c, float angle, float game)
        {
            c.Fit(new Rect(-0.36f, -0.22f, 0.72f, 0.58f));
            c.Foot(Body, Vector2.zero, 0f, FootLength);
            c.Within(Vector2.zero, 0.3f, 0f, angle, game);
            c.Label(Dir(angle) * 0.32f, $"{angle:0}°", TextAnchor.LowerLeft, Value);
        }

        private static void Feet(ParelViewCanvas c)
        {
            foreach (float side in Sides) c.Foot(Body, new Vector2(FeetApart * 0.5f * side, 0f), 0f, FootLength);
        }

        /// <summary>
        /// Head speed from standing still, left, to fast, right: under the stop speed the body stands, over the start speed
        /// (once the head has moved far enough) it walks, and between the two it keeps doing what it was doing.
        /// </summary>
        private static void Speeds(ParelViewCanvas c, float start, float stop, float distance)
        {
            float top = Mathf.Max(2f, start * 1.2f, stop * 1.2f), low = Mathf.Min(start, stop), high = Mathf.Max(start, stop);
            c.Fit(new Rect(-0.05f, -0.5f, top + 0.1f, 1f));
            c.Box(Faint(Body, 0.3f), new Vector2(0f, -0.07f), new Vector2(low, 0.07f));
            c.Box(Faint(Value, 0.3f), new Vector2(low, -0.07f), new Vector2(high, 0.07f));
            c.Box(Faint(Value, 0.75f), new Vector2(high, -0.07f), new Vector2(top, 0.07f));
            c.Line(Value, 2f, new Vector2(start, -0.12f), new Vector2(start, 0.12f));
            c.Line(Body, 2f, new Vector2(stop, -0.12f), new Vector2(stop, 0.12f));
            c.Label(new Vector2(start, 0.14f), $"walk above {start:0.##} m/s", TextAnchor.LowerCenter, Value);
            c.Label(new Vector2(start, 0.42f), $"after moving {distance:0.##} m", TextAnchor.LowerCenter, Value);
            c.Label(new Vector2(stop, -0.14f), $"stop below {stop:0.##} m/s", TextAnchor.UpperCenter, Body);
        }
    }
}
