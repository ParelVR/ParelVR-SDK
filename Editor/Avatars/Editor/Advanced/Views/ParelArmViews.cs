using ParelVR.AvatarSDK;
using UnityEngine;
using static ParelVR.SDK.Avatars.Inspectors.ParelViewCanvas;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// The VR body's arms and shoulders group, and the full-body trackers' chest and hand sizes: how far the shoulders
    /// move, which way the elbows point, how far the arm reaches, and what the hands are kept out of.
    /// </summary>
    internal static class ParelArmViews
    {
        private const float Clavicle = 0.16f, Arm = 0.22f, HeadSize = 0.07f;

        public static ParelSettingViews.Panel[] Arms(ParelAvatarBodyIK body) => new[]
        {
            new ParelSettingViews.Panel("Shoulder lift", c => Shoulder(c, body.ShoulderLiftMax, ParelAvatarBodyIK.ShoulderLiftMaxSpec.Game, HeadSize * 2f)),
            new ParelSettingViews.Panel("Shoulder reach", c => Shoulder(c, body.ShoulderForwardMax, ParelAvatarBodyIK.ShoulderForwardMaxSpec.Game, -0.03f)),
            new ParelSettingViews.Panel("Elbows out", c => ElbowsOut(c, body.ElbowsOut, ParelAvatarBodyIK.ElbowsOutSpec.Game)),
            new ParelSettingViews.Panel("Arm reach", c => Reach(c, body.SoftReachFrom, body.MostReach)),
        };

        public static ParelSettingViews.Panel[] Trackers(ParelAvatarBodyIK body) => new[]
        {
            new ParelSettingViews.Panel("Hands off the chest", c => Sizes(c, body)),
            new ParelSettingViews.Panel("Most chest turn", c => ChestTurn(c, body.ChestTurnMax, ParelAvatarBodyIK.ChestTurnMaxSpec.Game)),
        };

        /// <summary>
        /// The right collarbone turned from level toward up, with the arm raised: seen from the front with the head above
        /// (the lift), or from above with the head behind and the arm reaching forward (the reach).
        /// </summary>
        private static void Shoulder(ParelViewCanvas c, float most, float game, float headAt)
        {
            c.Fit(new Rect(-0.22f, -0.12f, 0.6f, 0.5f));
            var sternum = new Vector2(0.02f, 0f);
            c.Line(Body, 2f, new Vector2(-0.02f, 0f), new Vector2(-0.02f - Clavicle, 0f));
            c.Ring(Body, 2f, new Vector2(0f, headAt), HeadSize);
            c.Turn(sternum, Clavicle, 90f, -most, -game);
            Vector2 shoulder = sternum + Dir(90f - most) * Clavicle;
            c.Line(Body, 2f, shoulder, shoulder + Dir(10f) * Arm);
            c.Label(sternum + new Vector2(0.1f, -0.03f), $"{most:0}°", TextAnchor.UpperCenter, Value);
        }

        /// <summary>
        /// From the front, arms reaching toward you: their elbows hang down, turned out by the setting with the hands low,
        /// and further out (the faint line) with the hands up by the head.
        /// </summary>
        private static void ElbowsOut(ParelViewCanvas c, float share, float game)
        {
            float angle = Mathf.Atan(share) * Mathf.Rad2Deg, gameAngle = Mathf.Atan(game) * Mathf.Rad2Deg;
            float handsUp = Mathf.Atan(share * ParelAvatarBodyIK.ElbowsOutHandsUp) * Mathf.Rad2Deg;
            c.Fit(new Rect(-0.36f, -0.34f, 0.72f, 0.52f));
            c.Line(Body, 2f, new Vector2(-0.18f, 0f), new Vector2(0.18f, 0f));
            c.Ring(Body, 2f, new Vector2(0f, 0.1f), HeadSize);
            foreach (float side in Sides)
            {
                var shoulder = new Vector2(0.18f * side, 0f);
                c.Line(Faint(Value, 0.6f), 1.5f, shoulder, shoulder + Dir(180f - handsUp * side) * 0.2f);
                c.Turn(shoulder, 0.2f, 180f, -angle * side, -gameAngle * side);
            }
            c.Label(new Vector2(0f, -0.22f), $"{angle:0}° out, {handsUp:0}° up", TextAnchor.UpperCenter, Value);
        }

        /// <summary>An arm out from the shoulder, its length 1: past the first arc it eases out, the second is the most it reaches.</summary>
        private static void Reach(ParelViewCanvas c, float softFrom, float most)
        {
            c.Fit(new Rect(-0.12f, -0.7f, 1.47f, 1.4f));
            c.Disc(Body, Vector2.zero, 0.035f);
            c.Line(Body, 2f, Vector2.zero, new Vector2(1f, 0f));
            c.Arc(Faint(Body, 0.5f), 1f, Vector2.zero, 1f, 60f, 120f);
            c.Arc(Value, 2f, Vector2.zero, softFrom, 60f, 120f, true);
            c.Arc(Value, 2.5f, Vector2.zero, most, 60f, 120f);
            c.Label(Dir(60f) * softFrom, $"eases {softFrom:0.##}×", TextAnchor.LowerCenter, Value);
            c.Label(Dir(120f) * most, $"most {most:0.##}×", TextAnchor.UpperCenter, Value);
        }

        /// <summary>
        /// The chest from above with a hand kept off it, to scale: the chest, the clearance kept round it (forearms too),
        /// and the hand with its own clearance.
        /// </summary>
        private static void Sizes(ParelViewCanvas c, ParelAvatarBodyIK body)
        {
            float chest = body.ChestSize, keep = chest + body.BodyClearance, hand = body.HandSize, handKeep = hand + body.HandClearance;
            Vector2 at = Dir(60f) * (keep + handKeep);
            float right = Mathf.Max(keep, at.x + handKeep), top = Mathf.Max(keep, at.y + handKeep), edge = Mathf.Max(keep, 0.06f) + 0.04f;
            c.Fit(new Rect(-edge, -edge, right + edge + 0.02f, top + edge + 0.02f));
            Color on = body.HandsOffChest ? Value : Faint(Body, 0.6f);
            c.Disc(Faint(Body, 0.3f), Vector2.zero, chest);
            c.Ring(Body, 1.5f, Vector2.zero, chest);
            c.Ring(on, 1.5f, Vector2.zero, keep, true);
            c.Disc(Faint(on, 0.45f), at, hand);
            c.Ring(on, 1.5f, at, handKeep, true);
            c.Line(Body, 2f, new Vector2(-edge + 0.01f, -edge + 0.01f), new Vector2(-edge + 0.11f, -edge + 0.01f));
            c.Label(new Vector2(-edge + 0.06f, -edge + 0.015f), "10 cm", TextAnchor.LowerCenter, Body);
            c.Label(Vector2.zero, body.HandsOffChest ? "chest" : "off", TextAnchor.MiddleCenter, Body);
        }

        private static void ChestTurn(ParelViewCanvas c, float most, float game)
        {
            c.Fit(new Rect(-0.36f, -0.36f, 0.72f, 0.72f));
            c.Within(Vector2.zero, 0.3f, 0f, most, game);
            c.Ring(Body, 2f, Vector2.zero, HeadSize);
            c.Label(Dir(most) * 0.32f, $"{most:0}°", most > 90f ? TextAnchor.UpperLeft : TextAnchor.LowerLeft, Value);
        }
    }
}
