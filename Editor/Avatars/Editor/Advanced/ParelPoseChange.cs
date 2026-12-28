using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// What a section edit did to a preview's pose: the pose from before the edit, which the Scene view draws as a ghost,
    /// and the bones the edit turned, most first. <see cref="ParelSectionEdits"/> tells when an edit begins, like the start
    /// of a slider drag, and so when to take the pose before.
    /// </summary>
    internal sealed class ParelPoseChange
    {
        public const int BoneCount = (int)HumanBodyBones.LastBone;
        private const double Shown = 5.0, Fade = 1.0;
        private const float LeastTurn = 0.5f, LeastShift = 0.005f;

        private readonly bool[] _had = new bool[BoneCount];
        private readonly int[] _parents = new int[BoneCount];
        private readonly Vector3[] _places = new Vector3[BoneCount];
        private readonly Quaternion[] _turns = new Quaternion[BoneCount];
        private readonly List<Moved> _moved = new List<Moved>();
        private double _edited = double.NegativeInfinity;

        public readonly struct Moved
        {
            public readonly HumanBodyBones Bone;
            public readonly float Turn, Shift;

            public Moved(HumanBodyBones bone, float turn, float shift)
            {
                Bone = bone;
                Turn = turn;
                Shift = shift;
            }

            /// <summary>Degrees and centimetres weigh alike, to rank a hips shift among turns.</summary>
            public float Size => Turn + Shift * 100f;

            public string Amount
            {
                get
                {
                    string turn = Turn >= LeastTurn ? Turn.ToString(Turn < 10f ? "0.#" : "0") + "°" : null;
                    string shift = Shift >= LeastShift ? $"{Shift * 100f:0.#} cm" : null;
                    return turn != null && shift != null ? turn + ", " + shift : turn ?? shift;
                }
            }
        }

        /// <summary>The preview's own time the pose before was taken at. Take the pose after at the same time.</summary>
        public float At { get; private set; }

        /// <summary>True from an edit until the preview's own state changes, which makes the comparison stale.</summary>
        public bool Known => !double.IsNegativeInfinity(_edited);

        public IReadOnlyList<Moved> MovedBones => _moved;

        /// <summary>"4 bones, the Left Shoulder most (6°)", or that nothing moved.</summary>
        public string Text => _moved.Count switch
        {
            0 => "Nothing in this pose",
            1 => $"The {ParelLimitsPreviewText.Name(_moved[0].Bone)} ({_moved[0].Amount})",
            _ => $"{_moved.Count} bones, the {ParelLimitsPreviewText.Name(_moved[0].Bone)} most ({_moved[0].Amount})",
        };

        /// <summary>How strongly the Scene view draws the change: fully for a few seconds after the last edit, then fading out.</summary>
        public float Strength => Since < Shown ? 1f : Mathf.Clamp01((float)(1.0 - (Since - Shown) / Fade));

        /// <summary>True while the drawing fades, when a preview that doesn't repaint each frame should.</summary>
        public bool Fading => Since > Shown && Since < Shown + Fade + 0.25;

        private double Since => EditorApplication.timeSinceStartup - _edited;

        public void Before(Animator animator, float at)
        {
            At = at;
            for (int i = 0; i < BoneCount; i++)
            {
                Transform bone = animator.GetBoneTransform((HumanBodyBones)i);
                _had[i] = bone != null;
                if (bone == null) continue;
                _places[i] = bone.position;
                _turns[i] = bone.localRotation;
            }
            for (int i = 0; i < BoneCount; i++) _parents[i] = _had[i] ? Present(HumanTrait.GetParentBone(i)) : -1;
        }

        public void After(Animator animator)
        {
            _edited = EditorApplication.timeSinceStartup;
            _moved.Clear();
            for (int i = 0; i < BoneCount; i++)
            {
                Transform bone = _had[i] ? animator.GetBoneTransform((HumanBodyBones)i) : null;
                if (bone == null) continue;
                float turn = Quaternion.Angle(_turns[i], bone.localRotation);
                float shift = _parents[i] < 0 ? Vector3.Distance(_places[i], bone.position) : 0f;
                if (turn >= LeastTurn || shift >= LeastShift) _moved.Add(new Moved((HumanBodyBones)i, turn, shift));
            }
            _moved.Sort((a, b) => b.Size.CompareTo(a.Size));
        }

        public void Clear()
        {
            _edited = double.NegativeInfinity;
            _moved.Clear();
        }

        /// <summary>The nearest human bone above this one on the avatar, or -1.</summary>
        public int Parent(int bone) => _parents[bone];

        public Vector3 PlaceBefore(int bone) => _places[bone];

        private int Present(int bone)
        {
            while (bone >= 0 && !_had[bone]) bone = HumanTrait.GetParentBone(bone);
            return bone;
        }
    }
}
