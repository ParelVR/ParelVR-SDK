using System;
using ParelVR.AvatarSDK;
using PVR.Avatar;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>How far the descriptor's Eye Look poses really turn the eyes, which Eyes &amp; Blinking's "turn by" rows have to match for the eyes to land on what they look at.</summary>
    internal static class ParelEyePoseTurns
    {
        /// <summary>Degrees the Left, Right, Up and Down poses turn the eyes' gaze from Straight (x, y, z, w), over both eyes; false without Eye Look eyes.</summary>
        public static bool Measure(ParelAvatarDescriptor avatar, out Vector4 turns)
        {
            turns = Vector4.zero;
            if (avatar == null || !avatar.CustomEyeLook) return false;
            ParelAvatarDescriptor.CustomEyeLookSettings s = avatar.EyeLookSettings;
            int eyes = 0;
            for (int i = 0; i < 2; i++)
            {
                bool left = i == 0;
                Transform eye = left ? s.leftEye : s.rightEye;
                if (eye == null || eye.parent == null) continue;
                Quaternion straight = PVREyeLook.Pick(s.eyesLookingStraight, left);
                Vector3 axis = Quaternion.Inverse(eye.parent.rotation * straight) * avatar.transform.forward;
                Vector3 ahead = straight * axis;
                turns += new Vector4(Turn(s.eyesLookingLeft), Turn(s.eyesLookingRight), Turn(s.eyesLookingUp), Turn(s.eyesLookingDown));
                eyes++;

                float Turn(ParelAvatarDescriptor.EyeRotations pose) => Vector3.Angle(ahead, PVREyeLook.Pick(pose, left) * axis);
            }
            if (eyes == 0) return false;
            turns /= eyes;
            return true;
        }

        public static bool CanUse(Vector4 turns) => Sideways(turns) >= 1f || UpDown(turns) >= 1f;

        public static void Use(ParelAvatarEyes section, Vector4 turns)
        {
            Undo.RecordObject(section, "Eye Look pose turns");
            if (Sideways(turns) >= 1f) section.gazeSideways = Setting(ParelAvatarEyes.GazeSidewaysSpec, Sideways(turns));
            if (UpDown(turns) >= 1f) section.gazeUpDown = Setting(ParelAvatarEyes.GazeUpDownSpec, UpDown(turns));
            EditorUtility.SetDirty(section);
        }

        private static float Sideways(Vector4 turns) => (turns.x + turns.y) * 0.5f;
        private static float UpDown(Vector4 turns) => (turns.z + turns.w) * 0.5f;

        private static ParelFloatSetting Setting(ParelFloatSpec spec, float degrees) =>
            new ParelFloatSetting { on = true, value = spec.Clamp((float)Math.Round(degrees, 1)) };
    }
}
