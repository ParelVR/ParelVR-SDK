using UnityEngine;

namespace ParelVR.WorldSDK
{
    /// <summary>
    /// Every value 3D Audio Rooms works with, in nine groups: who the rooms are for, how fine the bake looks, what is
    /// indoors, how space splits into rooms, how openings are shaped, what counts as a wall, the sound simulation, the
    /// bass waves, and how sound is heard while playing. 3D Audio components hearing by Rooms point at one, and several
    /// zones and worlds can share it. With none, the defaults are used.
    /// </summary>
    [CreateAssetMenu(fileName = "3D Audio Rooms Settings", menuName = "ParelVR/3D Audio Rooms Settings", order = 400)]
    public sealed partial class ParelAudioRoomsSettings : ScriptableObject
    {
        public Players players = new Players();
        public Detail detail = new Detail();
        public Covered covered = new Covered();
        public Splitting splitting = new Splitting();
        public Openings openings = new Openings();
        public Walls walls = new Walls();
        public Rays rays = new Rays();
        public Waves waves = new Waves();
        public Playing playing = new Playing();

        private static readonly Playing DefaultPlaying = new Playing();

        /// <summary>How sound is heard while playing, from <paramref name="settings"/> or the defaults.</summary>
        internal static Playing PlayingOf(ParelAudioRoomsSettings settings) => settings != null ? settings.playing : DefaultPlaying;
    }
}
