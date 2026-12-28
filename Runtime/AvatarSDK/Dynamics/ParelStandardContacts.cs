using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>
    /// The contacts every avatar carries from its descriptor's collider settings: senders on the head, torso, hands, feet
    /// and fingers with the standard tags, and Motion Bone colliders on the hands and fingers. Colliders &amp; Contacts
    /// changes each slot's shape, tags and uses and adds colliders on more parts or any bone
    /// (ParelStandardContacts.Parts.cs). Used by the game and by the SDK's avatar simulator, so both behave the same.
    /// </summary>
    public static partial class ParelStandardContacts
    {
        /// <summary>One collider to make, in its bone's local space.</summary>
        private struct Build
        {
            public string Name;
            public Transform Bone;
            public ParelContactBase.ShapeType Shape;
            public float Radius, Height;
            public Vector3 Size, Position;
            public Quaternion Rotation;
            public List<string> Tags;
            public bool Contacts, MotionBones;
            public int HapticHand;
        }

        /// <summary>Builds them under the avatar's bones; returns what was made so it can be destroyed with the avatar.</summary>
        public static List<GameObject> Create(ParelAvatarDescriptor descriptor, Animator animator, Transform owner, bool wearerIsLocal)
        {
            var created = new List<GameObject>();
            if (descriptor == null || animator == null || !animator.isHuman) return created;
            ParelAvatarContacts section = ParelAdvancedAvatarDescriptor.For<ParelAvatarContacts>(descriptor);
            float avatarScale = Mathf.Max(0.0001f, owner.lossyScale.y);
            foreach (ParelAvatarColliderSlot slot in Enum.GetValues(typeof(ParelAvatarColliderSlot)))
            {
                if (TrySlot(descriptor, animator, section, slot, avatarScale, wearerIsLocal, out Build build)) created.Add(Make(build, owner));
            }
            for (int i = 0; i < section.colliders.Count && i < ParelAvatarContacts.MaxColliders; i++)
            {
                if (TryPart(animator, section.colliders[i], avatarScale, wearerIsLocal, out Build build)) created.Add(Make(build, owner));
            }
            ParelContactSystem.ClearSinkCache();
            return created;
        }

        private static bool TrySlot(ParelAvatarDescriptor descriptor, Animator animator, ParelAvatarContacts section, ParelAvatarColliderSlot slot,
            float avatarScale, bool wearerIsLocal, out Build build)
        {
            build = default;
            ParelAvatarDescriptor.ColliderConfig config = descriptor.GetCollider(slot);
            if (config == null || config.state == ParelAvatarDescriptor.ColliderState.Disabled) return false;
            bool custom = config.state == ParelAvatarDescriptor.ColliderState.Custom;
            Transform bone = custom && config.transform != null ? config.transform : animator.GetBoneTransform(BoneFor(slot));
            if (bone == null) return false;

            section.TryGetSlot(slot, out ParelAvatarContacts.SlotChange change);
            bool hand = IsHandOrFinger(slot);
            float toBone = avatarScale / Mathf.Max(0.0001f, bone.lossyScale.y);
            build = new Build
            {
                Name = "ParelVR Collider " + slot,
                Bone = bone,
                Shape = ShapeOf(change.shape, slot == ParelAvatarColliderSlot.Head ? ParelContactBase.ShapeType.Sphere : ParelContactBase.ShapeType.Capsule),
                Radius = config.radius * toBone,
                Height = config.height * toBone,
                Size = BoxSize(change.boxSize, config.radius, config.height) * toBone,
                Position = custom ? config.position : Vector3.zero,
                Rotation = custom ? config.rotation : Quaternion.identity,
                Tags = WithExtra(TagsFor(slot), change.tags),
                Contacts = Uses(change.contacts, true),
                MotionBones = Uses(change.motionBones, hand),
                HapticHand = wearerIsLocal && hand && Uses(change.haptics, true) ? (IsLeft(slot) ? 1 : 2) : 0,
            };
            return build.Contacts || build.MotionBones;
        }

        private static GameObject Make(in Build build, Transform owner)
        {
            var go = new GameObject(build.Name);
            go.transform.SetParent(build.Bone, false);
            if (build.Contacts)
            {
                var sender = go.AddComponent<ParelContactSender>();
                sender.shapeType = build.Shape;
                sender.radius = build.Radius;
                sender.height = build.Height;
                sender.size = build.Size;
                sender.position = build.Position;
                sender.rotation = build.Rotation;
                sender.collisionTags = build.Tags;
                sender.OwnerRootOverride = owner;
                sender.HapticHand = build.HapticHand;
            }
            if (build.MotionBones)
            {
                bool box = build.Shape == ParelContactBase.ShapeType.Box;
                var collider = go.AddComponent<ParelMotionBoneCollider>();
                collider.shapeType = build.Shape == ParelContactBase.ShapeType.Sphere ? ParelMotionBoneCollider.ShapeType.Sphere : ParelMotionBoneCollider.ShapeType.Capsule;
                collider.radius = box ? Mathf.Min(build.Size.x, build.Size.z) * 0.5f : build.Radius;
                collider.height = box ? build.Size.y : build.Height;
                collider.position = build.Position;
                collider.rotation = build.Rotation;
                collider.OwnerRootOverride = owner;
                ParelMotionBoneSystem.RegisterGlobalCollider(collider);
            }
            return go;
        }

        private static ParelContactBase.ShapeType ShapeOf(ParelAvatarContacts.Shape shape, ParelContactBase.ShapeType game)
        {
            switch (shape)
            {
                case ParelAvatarContacts.Shape.Sphere: return ParelContactBase.ShapeType.Sphere;
                case ParelAvatarContacts.Shape.Capsule: return ParelContactBase.ShapeType.Capsule;
                case ParelAvatarContacts.Shape.Box: return ParelContactBase.ShapeType.Box;
                default: return game;
            }
        }

        private static bool Uses(ParelAvatarContacts.Use use, bool game) => use == ParelAvatarContacts.Use.On || use == ParelAvatarContacts.Use.Game && game;

        /// <summary>A box's size in metres: the one given, else as wide as the radius and as long as the height.</summary>
        private static Vector3 BoxSize(Vector3 given, float radius, float height) =>
            given.x > 0f && given.y > 0f && given.z > 0f ? given : new Vector3(2f * radius, Mathf.Max(height, 2f * radius), 2f * radius);

        private static List<string> WithExtra(List<string> tags, List<string> extra)
        {
            if (extra == null) return tags;
            foreach (string tag in extra)
            {
                if (tags.Count >= ParelContactBase.MaxTags) break;
                if (!string.IsNullOrWhiteSpace(tag) && !tags.Contains(tag)) tags.Add(tag);
            }
            return tags;
        }

        public static bool IsHandOrFinger(ParelAvatarColliderSlot slot) =>
            slot != ParelAvatarColliderSlot.Head && slot != ParelAvatarColliderSlot.Torso &&
            slot != ParelAvatarColliderSlot.FootL && slot != ParelAvatarColliderSlot.FootR;

        private static bool IsLeft(ParelAvatarColliderSlot slot) => slot.ToString().EndsWith("L", StringComparison.Ordinal);

        public static HumanBodyBones BoneFor(ParelAvatarColliderSlot slot)
        {
            switch (slot)
            {
                case ParelAvatarColliderSlot.Head: return HumanBodyBones.Head;
                case ParelAvatarColliderSlot.Torso: return HumanBodyBones.Chest;
                case ParelAvatarColliderSlot.HandL: return HumanBodyBones.LeftHand;
                case ParelAvatarColliderSlot.HandR: return HumanBodyBones.RightHand;
                case ParelAvatarColliderSlot.FootL: return HumanBodyBones.LeftFoot;
                case ParelAvatarColliderSlot.FootR: return HumanBodyBones.RightFoot;
                case ParelAvatarColliderSlot.FingerIndexL: return HumanBodyBones.LeftIndexDistal;
                case ParelAvatarColliderSlot.FingerIndexR: return HumanBodyBones.RightIndexDistal;
                case ParelAvatarColliderSlot.FingerMiddleL: return HumanBodyBones.LeftMiddleDistal;
                case ParelAvatarColliderSlot.FingerMiddleR: return HumanBodyBones.RightMiddleDistal;
                case ParelAvatarColliderSlot.FingerRingL: return HumanBodyBones.LeftRingDistal;
                case ParelAvatarColliderSlot.FingerRingR: return HumanBodyBones.RightRingDistal;
                case ParelAvatarColliderSlot.FingerLittleL: return HumanBodyBones.LeftLittleDistal;
                default: return HumanBodyBones.RightLittleDistal;
            }
        }

        /// <summary>The standard tags of a body part, from general to specific: Hand, HandL; Finger, FingerL, FingerIndex, FingerIndexL.</summary>
        public static List<string> TagsFor(ParelAvatarColliderSlot slot)
        {
            switch (slot)
            {
                case ParelAvatarColliderSlot.Head: return new List<string> { "Head" };
                case ParelAvatarColliderSlot.Torso: return new List<string> { "Torso" };
                case ParelAvatarColliderSlot.HandL: return new List<string> { "Hand", "HandL" };
                case ParelAvatarColliderSlot.HandR: return new List<string> { "Hand", "HandR" };
                case ParelAvatarColliderSlot.FootL: return new List<string> { "Foot", "FootL" };
                case ParelAvatarColliderSlot.FootR: return new List<string> { "Foot", "FootR" };
            }
            return Sided("Finger", slot.ToString());
        }

        /// <summary>General, general with side, specific, specific with side: "Finger", "FingerL", "FingerIndex", "FingerIndexL".</summary>
        private static List<string> Sided(string general, string specificWithSide)
        {
            string side = specificWithSide.Substring(specificWithSide.Length - 1);
            string specific = specificWithSide.Substring(0, specificWithSide.Length - 1);
            return new List<string> { general, general + side, specific, specificWithSide };
        }
    }
}
