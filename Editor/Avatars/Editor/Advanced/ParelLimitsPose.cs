using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// What the rotation limits preview is asked to pose: the hands' gesture and each turned bone's local rotation before
    /// its limits. Serializable so that Ctrl+Z can take a change back (<see cref="ParelPreviewUndo"/>).
    /// </summary>
    [Serializable]
    internal sealed class ParelLimitsPose
    {
        /// <summary>The controller gesture both hands make (PVRFingerPose.Gestures), or -1 for the T-pose.</summary>
        public int gesture = -1;
        public List<HumanBodyBones> bones = new List<HumanBodyBones>();
        public List<Quaternion> turns = new List<Quaternion>();

        public bool TryGet(HumanBodyBones bone, out Quaternion turn)
        {
            int at = bones.IndexOf(bone);
            turn = at >= 0 ? turns[at] : Quaternion.identity;
            return at >= 0;
        }

        public void Set(HumanBodyBones bone, Quaternion turn)
        {
            int at = bones.IndexOf(bone);
            if (at >= 0)
            {
                turns[at] = turn;
                return;
            }
            bones.Add(bone);
            turns.Add(turn);
        }

        /// <summary>Drops the turns of bones that are no longer limited.</summary>
        public void Keep(ICollection<HumanBodyBones> limited)
        {
            for (int i = bones.Count - 1; i >= 0; i--)
            {
                if (limited.Contains(bones[i])) continue;
                bones.RemoveAt(i);
                turns.RemoveAt(i);
            }
        }

        public void ClearTurns()
        {
            bones.Clear();
            turns.Clear();
        }
    }
}
