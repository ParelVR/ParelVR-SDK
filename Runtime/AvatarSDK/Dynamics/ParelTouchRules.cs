using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>
    /// The avatar-wide limit on who may set off an avatar's Contact Receivers and grab or pose its Motion Bones
    /// (Colliders &amp; Contacts, Who may touch), on top of each component's own choice.
    /// </summary>
    public static class ParelTouchRules
    {
        /// <summary>
        /// Set by the platform: whether the players wearing two avatars are friends, as far as this client can know (it
        /// knows its own player's friends only).
        /// </summary>
        public static Func<Transform, Transform, bool> AreFriends;

        private static readonly Dictionary<Transform, ParelAvatarContacts.Touchers> Rules = new Dictionary<Transform, ParelAvatarContacts.Touchers>();
        private static readonly HashSet<Transform> Others = new HashSet<Transform>();

        /// <summary>Whether the avatar <paramref name="toucher"/> may touch the avatar <paramref name="owner"/>; world contacts (null) always may.</summary>
        public static bool Allows(Transform owner, Transform toucher)
        {
            if (owner == null || toucher == null) return true;
            switch (RuleOf(owner))
            {
                case ParelAvatarContacts.Touchers.Friends:
                    return toucher == owner || AreFriends != null && AreFriends(owner, toucher);
                case ParelAvatarContacts.Touchers.OnlyMe:
                    return toucher == owner;
                case ParelAvatarContacts.Touchers.Nobody:
                    return false;
                default:
                    return true;
            }
        }

        /// <summary>How many other avatars are touching the Contact Receivers on the avatar <paramref name="owner"/> right now.</summary>
        public static int AvatarsTouching(Transform owner)
        {
            Others.Clear();
            IReadOnlyList<ParelContactReceiver> receivers = ParelContactSystem.AllReceivers;
            for (int i = 0; i < receivers.Count; i++)
            {
                ParelContactReceiver receiver = receivers[i];
                if (receiver == null || receiver.OwnerRoot != owner) continue;
                foreach (ParelContactSender sender in receiver.Touching)
                {
                    Transform other = sender != null ? sender.OwnerRoot : null;
                    if (other != null && other != owner) Others.Add(other);
                }
            }
            return Others.Count;
        }

        /// <summary>Forget the avatars' rules (called when avatars change).</summary>
        public static void Forget() => Rules.Clear();

        private static ParelAvatarContacts.Touchers RuleOf(Transform owner)
        {
            if (Rules.TryGetValue(owner, out ParelAvatarContacts.Touchers rule)) return rule;
            rule = ParelAdvancedAvatarDescriptor.For<ParelAvatarContacts>(owner).WhoMayTouch;
            Rules[owner] = rule;
            return rule;
        }
    }
}
