using ParelVR.AvatarSDK;
using UnityEngine;
using static ParelVR.SDK.Avatars.Inspectors.ParelViewCanvas;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// Head and Neck from above, forward up: when the VR body comes round under a turned head and how much of the turn
    /// the chest and hips take, and how a desktop look spreads over the chest, neck and head.
    /// </summary>
    internal static class ParelHeadTurnViews
    {
        private const float VrTurnShown = 60f, DesktopLookShown = 90f;

        public static ParelSettingViews.Panel[] VrTurn(ParelAvatarHeadNeck head) => new[]
        {
            new ParelSettingViews.Panel("Body comes round", c => ComesRound(c, head.TurnPast, head.TurnStep)),
            new ParelSettingViews.Panel($"Head turned {VrTurnShown:0}°", c => Turned(c,
                ("hips", VrTurnShown * head.BodyWithHead, Value), ("chest", VrTurnShown * head.ChestWithHead, Value), ("head", VrTurnShown, Body))),
        };

        public static ParelSettingViews.Panel[] DesktopLook(ParelAvatarHeadNeck head)
        {
            float chest = DesktopLookShown * head.DesktopChest, neck = chest + (DesktopLookShown - chest) * head.DesktopNeck;
            return new[]
            {
                new ParelSettingViews.Panel($"Looking {DesktopLookShown:0}° round", c => Turned(c,
                    ("chest", chest, Value), ("neck", neck, Value), ("head", DesktopLookShown, Body))),
            };
        }

        /// <summary>The head turns freely within the wide wedge; past it the body is pulled round. Coming round past the narrow one, the feet step.</summary>
        private static void ComesRound(ParelViewCanvas c, float past, float step)
        {
            c.Fit(new Rect(-0.4f, -0.4f, 0.8f, 0.8f));
            c.Within(Vector2.zero, 0.3f, 0f, past, ParelAvatarHeadNeck.TurnPastSpec.Game);
            c.Line(Value, 2f, Dir(-step) * 0.2f, Vector2.zero, Dir(step) * 0.2f);
            c.Line(Body, 2f, Vector2.zero, Vector2.up * 0.12f);
            c.Label(Dir(past) * 0.32f, $"head {past:0}°", past > 90f ? TextAnchor.UpperLeft : TextAnchor.LowerLeft, Value);
            c.Label(Dir(-step) * 0.22f, $"step {step:0}°", TextAnchor.LowerRight, Value);
        }

        /// <summary>
        /// One arc per part, inner to outer, from where the feet face (up) to where that part faces; the names stack on the
        /// left so they never overlap.
        /// </summary>
        private static void Turned(ParelViewCanvas c, params (string name, float turn, Color colour)[] parts)
        {
            c.Fit(new Rect(-0.32f, -0.04f, 0.7f, 0.4f));
            c.Line(Faint(Body, 0.5f), 1f, Vector2.zero, Vector2.up * 0.36f);
            for (int i = 0; i < parts.Length; i++)
            {
                float radius = 0.12f + 0.08f * i;
                c.Line(Faint(parts[i].colour, 0.6f), 1f, Vector2.zero, Dir(parts[i].turn) * radius);
                c.Arc(parts[i].colour, 2.5f, Vector2.zero, radius, 0f, parts[i].turn);
                c.Label(new Vector2(-0.01f, radius), $"{parts[i].name} {parts[i].turn:0}°", TextAnchor.MiddleRight, parts[i].colour);
            }
        }
    }
}
