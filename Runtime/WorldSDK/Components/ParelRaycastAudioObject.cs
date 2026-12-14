using UnityEngine;

namespace ParelVR.WorldSDK
{
    /// <summary>
    /// 3D Audio Raycast, Single Object: a sound that comes from one object (a radio, a fire, a speaker, a machine).
    /// Add it next to the object's AudioSource. Walls and props between you and it let only some of it through by what
    /// they are made of, it finds its way round corners and through doorways and is heard from there, it reflects off
    /// the walls, floor and ceiling round you, it fills the room with that room's echo, and it loses its highs far
    /// away. The object's own colliders never block it. A Single Object inside a 3D Audio Raycast Zone uses its own
    /// settings instead of the zone's, unless it hears like the world: then it takes the zone's while it is in it and
    /// goes back to its own, hearing by Rooms, when it leaves.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    [AddComponentMenu("ParelVR/World SDK/3D Audio Raycast Single Object")]
    [DisallowMultipleComponent]
    public sealed class ParelRaycastAudioObject : ParelRaycastAudio
    {
        [Header("Object")]
        [Tooltip("How big the sound is (meters). The muffling rays spread over this size, so a big sound peeking out " +
                 "past a wall is only partly muffled, and up close it sounds as big as this.")]
        [Min(0f)] public float soundSize = 0.25f;

        [Tooltip("Hear it as the world hears its own sounds: with the settings of the 3D Audio Raycast Zone round it, " +
                 "looked up every second, and outside any zone through the 3D Audio Rooms bake round it, or with rays " +
                 "where there is none. For sounds a game adds to worlds, such as portals.")]
        public bool likeTheWorld;

        private ParelRaycastAudioZone _following;
        private object[] _ownHearing;
        private bool _looked;
        private float _nextLook;

        private AudioSource _own;
        private ParelRaycastAudioVoice _voice;

        /// <summary>The AudioSource this drives.</summary>
        public AudioSource Sound => _own != null ? _own : _own = GetComponent<AudioSource>();

        public override float Occlusion => _voice != null ? _voice.Occlusion : 0f;

        internal override void Begin()
        {
            if (likeTheWorld) Follow();
            _voice = ParelRaycastAudioEngine.Attach(this, Sound, soundSize, false);
        }

        internal override void Prepare(Vector3 ear, float dt)
        {
            if (likeTheWorld && Time.unscaledTime >= _nextLook) Follow();
            if (_voice == null) Begin();
            else if (_voice.Radius != soundSize)
            {
                _voice.Radius = soundSize;
                _voice.ApplySourceSettings();
            }
        }

        /// <summary>
        /// Takes the hearing of the zone round it, or its own with Rooms (rays outside any bake) when no zone takes
        /// sounds here; the zone is compared by reference, so a destroyed one is let go.
        /// </summary>
        private void Follow()
        {
            _nextLook = Time.unscaledTime + 1f;
            ParelRaycastAudioZone zone = ParelRaycastAudioEngine.ZoneHolding(_following, transform.position);
            if (_looked && ReferenceEquals(zone, _following)) return;
            _looked = true;
            _ownHearing ??= SaveHearing();
            _following = zone;
            if (zone != null) CopyHearing(zone);
            else
            {
                RestoreHearing(_ownHearing);
                hearing = Hearing.Rooms;
            }

            ParelRaycastAudioEngine.MaskChanged();
            if (_voice != null) _voice.ApplySourceSettings();
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.35f, 0.8f, 1f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, Mathf.Max(0.05f, soundSize));
            AudioSource source = Sound;
            if (source != null)
            {
                Gizmos.color = new Color(0.35f, 0.8f, 1f, 0.25f);
                Gizmos.DrawWireSphere(transform.position, source.maxDistance);
            }

            ParelRaycastAudioZone.DrawHearing(_voice);
        }
#endif
    }
}
