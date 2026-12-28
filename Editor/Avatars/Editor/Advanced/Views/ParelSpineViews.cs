using ParelVR.AvatarSDK;
using UnityEngine;
using static ParelVR.SDK.Avatars.Inspectors.ParelViewCanvas;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// The VR body's spine group from the side, facing right, in body heights: how far the torso tips in the most forward
    /// bow, in a crouch and in a deep squat.
    /// </summary>
    internal static class ParelSpineViews
    {
        private const float Ankle = 0.04f, Shin = 0.25f, Thigh = 0.25f, Torso = 0.3f, Neck = 0.05f, Head = 0.065f;
        private const float Standing = Ankle + Shin + Thigh;

        public static ParelSettingViews.Panel[] Spine(ParelAvatarBodyIK body) => new[]
        {
            Figure("Most bow", Standing, body.BowMax, ParelAvatarBodyIK.BowMaxSpec.Game),
            Figure("Crouch lean", 0.44f, body.SquatLeanLow, ParelAvatarBodyIK.SquatLeanLowSpec.Game),
            Figure("Deep squat lean", 0.3f, body.SquatLeanDeep, ParelAvatarBodyIK.SquatLeanDeepSpec.Game),
        };

        private static ParelSettingViews.Panel Figure(string caption, float hips, float lean, float game) =>
            new ParelSettingViews.Panel(caption, canvas => Draw(canvas, hips, lean, game));

        private static void Draw(ParelViewCanvas c, float hipsHeight, float lean, float game)
        {
            c.Fit(new Rect(-0.3f, -0.02f, 0.85f, 1.06f));
            var ankle = new Vector2(0f, Ankle);
            // The lower the hips, the further back they sit over the heels.
            var hip = new Vector2((hipsHeight - Standing) * 0.5f, hipsHeight);
            c.Line(Faint(Body, 0.5f), 1f, new Vector2(-0.28f, 0f), new Vector2(0.5f, 0f));
            c.Line(Body, 1.5f, new Vector2(-0.03f, 0f), new Vector2(0.11f, 0f), ankle, new Vector2(-0.03f, 0f));
            c.Line(Body, 2f, ankle, Knee(ankle, hip), hip);
            c.Turn(hip, Torso, 0f, lean, game);
            Vector2 up = Dir(lean), neck = hip + up * Torso;
            c.Line(Value, 2.5f, neck, neck + up * Neck);
            c.Ring(Value, 2f, neck + up * (Neck + Head), Head);
            c.Label(hip + new Vector2(-0.03f, 0.15f), $"{lean:0}°", TextAnchor.MiddleRight, Value);
        }

        /// <summary>The knee of a leg from the ankle to the hip, bent forward.</summary>
        private static Vector2 Knee(Vector2 ankle, Vector2 hip)
        {
            Vector2 along = hip - ankle;
            float reach = Mathf.Min(along.magnitude, Shin + Thigh - 1e-4f);
            Vector2 up = along.normalized, forward = new Vector2(up.y, -up.x);
            float cos = (Shin * Shin + reach * reach - Thigh * Thigh) / (2f * Shin * reach);
            return ankle + (up * cos + forward * Mathf.Sqrt(Mathf.Max(0f, 1f - cos * cos))) * Shin;
        }
    }
}
