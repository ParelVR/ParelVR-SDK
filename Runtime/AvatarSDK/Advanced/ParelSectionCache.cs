using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>Remembers an avatar's section between frames and looks it up again when the avatar changes.</summary>
    public struct ParelSectionCache<T> where T : ParelAvatarSection
    {
        private Component _avatar;
        private T _section;

        public T For(Component avatar)
        {
            if (_section == null || avatar != _avatar)
            {
                _avatar = avatar;
                _section = ParelAdvancedAvatarDescriptor.For<T>(avatar);
            }
            return _section;
        }
    }
}
