using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>
    /// The avatar's body colliders: the standard slots' shape, tags and uses, colliders on more body parts or any bone
    /// (tails, wings, ears), and who may touch the avatar's contacts and grab its Motion Bones. Built by
    /// <see cref="ParelStandardContacts"/>; the rule is <see cref="ParelTouchRules"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "Colliders & Contacts", menuName = "ParelVR/Avatars/Advanced/Colliders & Contacts", order = 22)]
    public sealed class ParelAvatarContacts : ParelAvatarSection
    {
        public const int MaxColliders = 32, MaxExtraTags = 12;

        /// <summary>Body parts past the 14 standard slots; Bone is any bone, with only the tags it is given.</summary>
        public enum Part
        {
            Bone = 0,
            ThumbL = 1, ThumbR = 2,
            Hips = 3, Chest = 4, UpperChest = 5, Neck = 6,
            UpperArmL = 7, UpperArmR = 8, ForearmL = 9, ForearmR = 10,
            UpperLegL = 11, UpperLegR = 12, LowerLegL = 13, LowerLegR = 14,
        }

        public enum Shape
        {
            Game = 0,
            Sphere = 1,
            Capsule = 2,
            Box = 3,
        }

        /// <summary>A use left on Game keeps what the game does for that slot (new colliders: contacts on, the rest off).</summary>
        public enum Use
        {
            Game = 0,
            On = 1,
            Off = 2,
        }

        public enum Touchers
        {
            Everyone = 0,
            Friends = 1,
            OnlyMe = 2,
            Nobody = 3,
        }

        /// <summary>Changes to one of the 14 standard slots; its size and place stay the Avatar Descriptor's.</summary>
        [Serializable]
        public struct SlotChange
        {
            public ParelAvatarColliderSlot slot;
            public Shape shape;
            [Tooltip("Box only: width, length and depth in metres at the uploaded size (0 = from the slot's radius and height).")]
            public Vector3 boxSize;
            [Tooltip("Tags added to the slot's standard tags.")]
            public List<string> tags;
            [Tooltip("Contact Receivers react to it.")]
            public Use contacts;
            [Tooltip("It pushes Motion Bones (the game: hands and fingers).")]
            public Use motionBones;
            [Tooltip("Your controller buzzes when it touches a receiver with haptics (the game: hands and fingers; arm parts only).")]
            public Use haptics;
        }

        /// <summary>A collider on a body part past the standard slots, or on any bone.</summary>
        [Serializable]
        public struct BodyCollider
        {
            public Part part;
            [Tooltip("Part = Bone only.")]
            public ParelBoneRef bone;
            [Tooltip("Lay it along the bone to the next one (a capsule from the upper arm to the elbow); off: Position and Rotation place it.")]
            public bool fitToBone;
            public Shape shape;
            [Tooltip("Metres at the uploaded size (0 = the part's usual size).")]
            public float radius;
            [Tooltip("Capsule length in metres at the uploaded size, ends included (0 = the bone's length when fitted).")]
            public float height;
            [Tooltip("Box only: width, length and depth in metres at the uploaded size.")]
            public Vector3 boxSize;
            [Tooltip("Metres along the bone's own axes at the uploaded size.")]
            public Vector3 position;
            [Tooltip("Degrees about the bone's own axes; a capsule lies along Y.")]
            public Vector3 rotation;
            [Tooltip("Tags added to the part's standard tags (Bone has none of its own).")]
            public List<string> tags;
            public Use contacts;
            public Use motionBones;
            public Use haptics;
        }

        public static readonly ParelChoiceSpec WhoMayTouchSpec = new ParelChoiceSpec(nameof(whoMayTouch), "Touch", "Who may touch", 0,
            new[] { "Everyone", "Friends", "Only me", "Nobody" },
            "Who may set off this avatar's Contact Receivers and grab or pose its Motion Bones, on top of each component's own " +
            "choice. Friends: you and your friends (a third player's screen, which cannot know, counts them out). Only me: your " +
            "own avatar. Nobody: not even you. World contacts are not limited.");

        private static readonly ParelSettingSpec[] All = { WhoMayTouchSpec };

        public List<SlotChange> slots = new List<SlotChange>();
        public List<BodyCollider> colliders = new List<BodyCollider>();
        public ParelChoiceSetting whoMayTouch;

        public override string Title => "Colliders & Contacts";

        public override IReadOnlyList<ParelSettingSpec> Settings => All;

        public Touchers WhoMayTouch => (Touchers)WhoMayTouchSpec.Of(whoMayTouch);

        public override string Summary => $"{base.Summary}, {Rows}";

        /// <summary>How many standard slots the section changes and how many colliders it adds.</summary>
        public string Rows => slots.Count + (slots.Count == 1 ? " slot changed, " : " slots changed, ") + colliders.Count + (colliders.Count == 1 ? " added collider" : " added colliders");

        /// <summary>The change to a standard slot, if the section has one.</summary>
        public bool TryGetSlot(ParelAvatarColliderSlot slot, out SlotChange change)
        {
            foreach (SlotChange s in slots)
            {
                if (s.slot != slot) continue;
                change = s;
                return true;
            }
            change = default;
            return false;
        }

        /// <summary>Added colliders with contacts on; the performance rank counts them like Contact components.</summary>
        public int ExtraContacts
        {
            get
            {
                int count = 0;
                for (int i = 0; i < colliders.Count && i < MaxColliders; i++) count += colliders[i].contacts != Use.Off ? 1 : 0;
                return count;
            }
        }

        /// <summary>Motion Bone colliders past the game's hands and fingers; the performance rank counts them like Motion Bone Collider components.</summary>
        public int ExtraMotionBoneColliders
        {
            get
            {
                int count = 0;
                for (int i = 0; i < colliders.Count && i < MaxColliders; i++) count += colliders[i].motionBones == Use.On ? 1 : 0;
                foreach (ParelAvatarColliderSlot slot in BodySlots)
                    count += TryGetSlot(slot, out SlotChange change) && change.motionBones == Use.On ? 1 : 0;
                return count;
            }
        }

        private static readonly ParelAvatarColliderSlot[] BodySlots =
            { ParelAvatarColliderSlot.Head, ParelAvatarColliderSlot.Torso, ParelAvatarColliderSlot.FootL, ParelAvatarColliderSlot.FootR };

        public override IEnumerable<string> Conflicts()
        {
            if (colliders.Count > MaxColliders) yield return $"Only the first {MaxColliders} colliders are built.";
            var seen = new HashSet<ParelAvatarColliderSlot>();
            foreach (SlotChange s in slots)
            {
                if (!seen.Add(s.slot)) yield return $"The {s.slot} slot is changed twice; the first change counts.";
                if (s.tags != null && s.tags.Count > MaxExtraTags) yield return $"The {s.slot} slot has more than {MaxExtraTags} extra tags.";
            }
            for (int i = 0; i < colliders.Count; i++)
            {
                BodyCollider c = colliders[i];
                string name = $"Collider {i + 1} ({c.part})";
                if (c.part == Part.Bone && !c.bone.IsSet) yield return name + " has no bone.";
                if (c.radius < 0f || c.height < 0f) yield return name + " has a negative size.";
                if (c.tags != null && c.tags.Count > MaxExtraTags) yield return $"{name} has more than {MaxExtraTags} extra tags.";
                if (c.part == Part.Bone && c.contacts != Use.Off && (c.tags == null || c.tags.Count == 0)) yield return name + " has contacts on but no tags, so no receiver can react to it.";
            }
        }
    }
}
