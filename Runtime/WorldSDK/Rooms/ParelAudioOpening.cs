using UnityEngine;

namespace ParelVR.WorldSDK
{
    /// <summary>
    /// 3D Audio Opening: a door, window or hatch for 3D Audio Rooms. Put it on the moving part (the door leaf, the
    /// window pane). When the rooms are found at build, its colliders are not counted as wall, so the gap it fills is an
    /// opening; while playing, sound goes through that opening as far as it is open, and through the door itself (by
    /// what it is made of, see 3D Audio Raycast Material) for the rest. Build the world with it closed.
    /// </summary>
    [AddComponentMenu("ParelVR/World SDK/3D Audio Opening")]
    [DisallowMultipleComponent]
    public sealed class ParelAudioOpening : MonoBehaviour
    {
        [Tooltip("Follow how far it has turned or slid from where it was when the world was built (closed). " +
                 "Off = Open Amount is set by an animation or a script.")]
        public bool followMovement = true;
        [Tooltip("How far it turns to be fully open (hinged doors and windows).")]
        [Range(10f, 180f)] public float openAngle = 90f;
        [Tooltip("How far it slides to be fully open, in meters (sliding doors, hatches).")]
        [Min(0.05f)] public float openDistance = 0.8f;
        [Tooltip("0 = closed, 1 = fully open. Set by an animation or a script when Follow Movement is off.")]
        [Range(0f, 1f)] public float openAmount;

        [SerializeField, HideInInspector] private Vector3 builtPosition;
        [SerializeField, HideInInspector] private Quaternion builtRotation = Quaternion.identity;

        /// <summary>How open it is now, 0..1.</summary>
        public float Open
        {
            get
            {
                if (!followMovement) return Mathf.Clamp01(openAmount);
                float turned = Quaternion.Angle(builtRotation, transform.rotation) / openAngle;
                float slid = Vector3.Distance(builtPosition, transform.position) / openDistance;
                return Mathf.Clamp01(Mathf.Max(turned, slid));
            }
        }

        /// <summary>Called by the build: where it is now counts as closed.</summary>
        public void MarkBuiltPose()
        {
            builtPosition = transform.position;
            builtRotation = transform.rotation;
        }

        internal ParelAcoustic Material
        {
            get
            {
                Collider c = GetComponentInChildren<Collider>();
                if (c != null) return ParelRaycastAudioEngine.MaterialOf(c);
                ParelRaycastAudioMaterial set = GetComponentInParent<ParelRaycastAudioMaterial>();
                return set != null ? set.Values : ParelAcoustic.Of(ParelRaycastAudioMaterial.Kind.Wood);
            }
        }
    }
}
