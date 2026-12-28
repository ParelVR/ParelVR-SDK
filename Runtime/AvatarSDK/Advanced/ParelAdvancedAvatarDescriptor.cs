using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>
    /// Optional companion to the Avatar Descriptor: per-avatar control of how the game drives the body, face and
    /// everything around it. Each section is a shared asset; an empty slot keeps the game's own behaviour.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ParelAvatarDescriptor))]
    [AddComponentMenu("ParelVR/Avatar SDK/Parel Advanced Avatar Descriptor")]
    public sealed class ParelAdvancedAvatarDescriptor : MonoBehaviour
    {
        public ParelAvatarBodyIK bodyIK;
        public ParelAvatarProportions proportions;
        public ParelAvatarTrackerPoints trackerPoints;
        public ParelAvatarHeadNeck headNeck;
        public ParelAvatarLimits limits;
        public ParelAvatarCorrectives correctives;
        public ParelAvatarHands hands;
        public ParelAvatarWalking walking;
        public ParelAvatarIdle idle;
        public ParelAvatarLipSync lipSync;
        public ParelAvatarEyes eyes;
        public ParelAvatarPoints points;
        public ParelAvatarContacts contacts;
        public ParelAvatarAppearance appearance;
        public ParelAvatarParameters parameters;

        [Tooltip("Sections used in the Meta / Standalone VR (Quest) version in place of the section of the same kind; the build puts each in its slot.")]
        public List<ParelAvatarSection> questSections = new List<ParelAvatarSection>();

        public IEnumerable<ParelAvatarSection> Sections
        {
            get
            {
                yield return bodyIK;
                yield return proportions;
                yield return trackerPoints;
                yield return headNeck;
                yield return limits;
                yield return correctives;
                yield return hands;
                yield return walking;
                yield return idle;
                yield return lipSync;
                yield return eyes;
                yield return points;
                yield return contacts;
                yield return appearance;
                yield return parameters;
            }
        }

        public static ParelAdvancedAvatarDescriptor Of(Component avatarPart)
        {
            if (avatarPart == null) return null;
            ParelAdvancedAvatarDescriptor found = avatarPart.GetComponentInParent<ParelAdvancedAvatarDescriptor>(true);
            return found != null ? found : null;
        }

        /// <summary>The avatar's section of type <typeparamref name="T"/>, or the game's values when it has none.</summary>
        public static T For<T>(Component avatarPart) where T : ParelAvatarSection
        {
            ParelAdvancedAvatarDescriptor descriptor = Of(avatarPart);
            if (descriptor != null)
            {
                foreach (ParelAvatarSection section in descriptor.Sections)
                {
                    if (section is T match && match != null) return match;
                }
            }
            return ParelAvatarSection.Game<T>();
        }
    }
}
