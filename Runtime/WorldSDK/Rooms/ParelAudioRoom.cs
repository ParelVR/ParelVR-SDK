using UnityEngine;

namespace ParelVR.WorldSDK
{
    /// <summary>
    /// 3D Audio Room: tells 3D Audio Rooms how to split the world where it guesses wrong. Everything inside the box is
    /// one room (an open-plan floor, a cave, a stairwell), or, with Outdoors, open air with no echo of its own.
    /// </summary>
    [AddComponentMenu("ParelVR/World SDK/3D Audio Room")]
    public sealed class ParelAudioRoom : MonoBehaviour
    {
        [Tooltip("The middle of the box, from this object.")]
        public Vector3 center;
        [Tooltip("The box's size (scaled by this object).")]
        public Vector3 size = new Vector3(6f, 3f, 6f);
        [Tooltip("This is open air: no room echo, sound only fades with distance.")]
        public bool outdoors;

        public bool Contains(Vector3 p)
        {
            Vector3 local = transform.InverseTransformPoint(p) - center;
            Vector3 half = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        public Bounds WorldBounds => BoxBounds(transform, center, size);

        /// <summary>The world-space bounds of a box given in <paramref name="t"/>'s space.</summary>
        public static Bounds BoxBounds(Transform t, Vector3 center, Vector3 size)
        {
            var b = new Bounds(t.TransformPoint(center), Vector3.zero);
            for (int i = 0; i < 8; i++)
                b.Encapsulate(t.TransformPoint(center + Vector3.Scale(size * 0.5f, new Vector3(i & 1, (i >> 1) & 1, (i >> 2) & 1) * 2f - Vector3.one)));
            return b;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = outdoors ? new Color(0.4f, 0.8f, 1f, 0.8f) : new Color(1f, 0.75f, 0.3f, 0.8f);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
