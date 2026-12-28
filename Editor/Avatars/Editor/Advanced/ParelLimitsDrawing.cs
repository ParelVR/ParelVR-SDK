using ParelVR.AvatarSDK;
using PVR.Avatar;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// A limited bone in the Scene view, coloured as the game's Body IK debug view colours it: the bend and side it may
    /// reach as a cone from the joint (an arc when only one of them is limited), its twist range round it, the bone, red
    /// while a limit holds it, and the turn asked of it as a dotted line while it is held.
    /// </summary>
    internal static class ParelLimitsDrawing
    {
        public static readonly Color Free = new Color32(120, 220, 140, 255);
        public static readonly Color Held = new Color32(255, 90, 90, 255);
        private const int EdgeSteps = 8;

        public static void Joint(ParelLimitsPoser poser, int joint)
        {
            PVRBoneLimitSet limits = poser.Limits;
            PVRJointFrame frame = limits.Frame(joint);
            ParelAvatarLimits.BoneLimit limit = limits.Limit(joint);
            Vector3 at = frame.Bone.position;
            float length = poser.Length(joint);
            Color colour = limits.AtLimit(joint) ? Held : Free;
            if (limit.limitBend && limit.limitSide) Cone(at, frame, limit.bend, limit.side, length, colour);
            else if (limit.limitBend) Fan(at, frame.BendAxis, frame.RestAlong, limit.bend, length, colour);
            else if (limit.limitSide) Fan(at, frame.SideAxis, frame.RestAlong, limit.side, length, colour);
            if (limit.limitTwist) Twist(poser, joint, at + frame.Along * length * 0.5f, length * 0.3f, colour);
            Handles.color = colour;
            Handles.DrawLine(at, at + frame.Along * length, 3f);
            if (!limits.AtLimit(joint)) return;
            Vector3 asked = limits.Angles(joint);
            Handles.DrawDottedLine(at, at + Direction(frame, asked.x, asked.y) * length, 4f);
        }

        private static Vector3 Direction(PVRJointFrame frame, float bend, float side) =>
            PVRSwingTwist.Swing(new Vector2(bend, side), frame.BendAxis, frame.SideAxis) * frame.RestAlong;

        private static void Cone(Vector3 at, PVRJointFrame frame, Vector2 bend, Vector2 side, float length, Color colour)
        {
            Vector2[] corners = { new Vector2(bend.x, side.x), new Vector2(bend.y, side.x), new Vector2(bend.y, side.y), new Vector2(bend.x, side.y) };
            var rim = new Vector3[corners.Length * EdgeSteps + 1];
            for (int i = 0; i < rim.Length - 1; i++)
            {
                Vector2 angles = Vector2.Lerp(corners[i / EdgeSteps], corners[(i / EdgeSteps + 1) % corners.Length], (float)(i % EdgeSteps) / EdgeSteps);
                rim[i] = at + Direction(frame, angles.x, angles.y) * length;
            }
            rim[rim.Length - 1] = rim[0];
            Handles.color = Fill(colour);
            for (int i = 0; i < rim.Length - 1; i++) Handles.DrawAAConvexPolygon(at, rim[i], rim[i + 1]);
            Handles.color = Edge(colour);
            Handles.DrawAAPolyLine(2f, rim);
            for (int i = 0; i < corners.Length; i++) Handles.DrawLine(at, rim[i * EdgeSteps]);
        }

        private static void Fan(Vector3 at, Vector3 axis, Vector3 rest, Vector2 range, float length, Color colour)
        {
            Vector3 from = Quaternion.AngleAxis(range.x, axis) * rest;
            Handles.color = Fill(colour);
            Handles.DrawSolidArc(at, axis, from, range.y - range.x, length);
            Handles.color = Edge(colour);
            Handles.DrawWireArc(at, axis, from, range.y - range.x, length, 2f);
            Handles.DrawLine(at, at + from * length);
            Handles.DrawLine(at, at + Quaternion.AngleAxis(range.y, axis) * rest * length);
        }

        private static void Twist(ParelLimitsPoser poser, int joint, Vector3 centre, float radius, Color colour)
        {
            PVRJointFrame frame = poser.Limits.Frame(joint);
            Vector2 range = poser.Limits.Limit(joint).twist;
            Vector3 axis = frame.TwistAxis, mark = poser.TwistMark(joint);
            Vector3 untwisted = Quaternion.AngleAxis(-frame.Angles().z, axis) * mark;
            Handles.color = Fill(colour);
            Handles.DrawSolidArc(centre, axis, Quaternion.AngleAxis(range.x, axis) * untwisted, range.y - range.x, radius);
            Handles.color = colour;
            Handles.DrawLine(centre, centre + mark * radius, 2f);
        }

        private static Color Fill(Color colour) => new Color(colour.r, colour.g, colour.b, 0.12f);
        private static Color Edge(Color colour) => new Color(colour.r, colour.g, colour.b, 0.6f);
    }
}
