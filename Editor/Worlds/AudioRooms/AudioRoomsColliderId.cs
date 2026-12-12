using System;
using UnityEngine;
#if UNITY_6000_4_OR_NEWER
using RawId = UnityEngine.EntityId;
#else
using RawId = System.Int32;
#endif

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// A collider as physics queries name it: its EntityId from Unity 6.4 (which marks instance ids obsolete), its
    /// instance id before that. The default value is no collider.
    /// </summary>
    internal readonly struct AudioRoomsColliderId : IEquatable<AudioRoomsColliderId>
    {
        private readonly RawId _raw;

        private AudioRoomsColliderId(RawId raw) => _raw = raw;

        internal bool IsNone => _raw == default;

#if UNITY_6000_4_OR_NEWER
        internal static AudioRoomsColliderId Of(Collider c) => new AudioRoomsColliderId(c.GetEntityId());
        internal static AudioRoomsColliderId Of(RaycastHit hit) => new AudioRoomsColliderId(hit.colliderEntityId);
        internal static AudioRoomsColliderId Of(ColliderHit hit) => new AudioRoomsColliderId(hit.entityId);
#else
        internal static AudioRoomsColliderId Of(Collider c) => new AudioRoomsColliderId(c.GetInstanceID());
        internal static AudioRoomsColliderId Of(RaycastHit hit) => new AudioRoomsColliderId(hit.colliderInstanceID);
        internal static AudioRoomsColliderId Of(ColliderHit hit) => new AudioRoomsColliderId(hit.instanceID);
#endif

        public bool Equals(AudioRoomsColliderId other) => _raw.Equals(other._raw);

        public override bool Equals(object obj) => obj is AudioRoomsColliderId other && Equals(other);

        public override int GetHashCode() => _raw.GetHashCode();

        public static bool operator ==(AudioRoomsColliderId a, AudioRoomsColliderId b) => a.Equals(b);

        public static bool operator !=(AudioRoomsColliderId a, AudioRoomsColliderId b) => !a.Equals(b);
    }
}
