using UnityEngine;

namespace ParelVR.ItemSDK
{
    /// <summary>Which hand a grip is for.</summary>
    public enum ParelPropHand
    {
        Either,
        Left,
        Right
    }

    /// <summary>
    /// Where a hand holds a prop. Put it where the palm closes round the prop and turn it so that its blue arrow
    /// (+Z) points the way the prop points away from the hand (a camera's lens, a torch's beam) and its green arrow
    /// (+Y) points up out of the top of the fist. With Hold set to Grip the nearest grip snaps into the palm.
    /// </summary>
    [AddComponentMenu("ParelVR/Props/Prop Grip")]
    public sealed class ParelPropGrip : MonoBehaviour
    {
        [Tooltip("The hand this grip is for.")]
        public ParelPropHand hand = ParelPropHand.Either;

        public bool Fits(bool leftHand) => hand == ParelPropHand.Either || (hand == ParelPropHand.Left) == leftHand;

        private void OnDrawGizmos()
        {
            Matrix4x4 was = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            // A closed fist round the grip, about a real hand's size.
            Gizmos.color = new Color(1f, 0.78f, 0.35f, 0.9f);
            Gizmos.DrawWireCube(new Vector3(0f, 0f, 0f), new Vector3(0.09f, 0.1f, 0.05f));
            Gizmos.color = new Color(0.3f, 0.55f, 1f, 1f);
            Gizmos.DrawLine(Vector3.zero, Vector3.forward * 0.12f);
            Gizmos.color = new Color(0.35f, 0.85f, 0.4f, 1f);
            Gizmos.DrawLine(Vector3.zero, Vector3.up * 0.08f);
            Gizmos.matrix = was;
        }
    }
}
