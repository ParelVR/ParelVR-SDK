using UnityEngine;

namespace ParelVR.ItemSDK
{
    /// <summary>
    /// A portal frame cosmetic: the ring drawn round every portal its wearer drops, in place of the built-in steel
    /// gate. The portal's doorway, its loading shards, its sound and the world's name card stay the game's; the
    /// frame is the ring. Model it at the reference size in <see cref="ParelPortalFrameSpec"/> (the SDK's Portal Frame
    /// Template shows every measurement), origin on the floor under the middle of the opening.
    /// <para>The game drives it every frame with <see cref="SetGateState"/>: it grows out of the floor as the portal
    /// stands up, its spin parts turn faster as the portal opens, and its glow brightens with them.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("ParelVR/Cosmetics/Portal Frame")]
    public sealed class ParelPortalFrame : MonoBehaviour, IParelItemRoot
    {
        [SerializeField, HideInInspector] private string itemId = "";

        public string ItemId { get => itemId; set => itemId = value ?? ""; }
        public string Kind => ParelItemBundleFormat.CosmeticKind;
        public string Slot => ParelCosmeticSlots.PortalFrame;

        [Tooltip("Parts that turn round the opening as the portal spins up, like the built-in ring's rotor. They turn round the middle of the opening; don't put one inside another.")]
        public Transform[] spinParts = new Transform[0];

        [Tooltip("1 = the built-in rotor's speed. Negative turns the other way.")]
        [Range(-3f, 3f)] public float spinSpeed = 1f;

        [Tooltip("Renderers whose glow follows the portal: low while it stands, bright as it opens. Their materials need Emission switched on.")]
        public Renderer[] glowRenderers = new Renderer[0];

        [Tooltip("The colour property the glow is written to.")]
        public string glowProperty = "_EmissionColor";

        [Tooltip("Glow in the portal's own blue. Off: in Glow Colour.")]
        public bool portalColour = true;

        [ColorUsage(false, false)]
        public Color glowColour = new Color(0.12f, 0.5f, 1f, 1f);

        [Tooltip("How bright the glow gets with the portal fully open (HDR intensity).")]
        [Range(0f, 8f)] public float glowStrength = 3f;

        [Tooltip("Where the world's name card hangs. Empty: just above the top of the frame.")]
        public Transform signAnchor;

        [Tooltip("Keep the built-in ring's lights (the glow the portal throws on the floor and the players near it).")]
        public bool keepPortalLights = true;

        private Vector3 restScale;
        private Vector3[] restPositions;
        private Quaternion[] restRotations;
        private MaterialPropertyBlock block;
        private int glowId;
        private bool ready;

        private void Prepare()
        {
            if (ready) return;
            ready = true;
            restScale = transform.localScale;
            restPositions = new Vector3[spinParts.Length];
            restRotations = new Quaternion[spinParts.Length];
            Quaternion inverse = Quaternion.Inverse(transform.rotation);
            for (int i = 0; i < spinParts.Length; i++)
            {
                if (spinParts[i] == null) continue;
                restPositions[i] = transform.InverseTransformPoint(spinParts[i].position);
                restRotations[i] = inverse * spinParts[i].rotation;
            }
            block = new MaterialPropertyBlock();
            glowId = Shader.PropertyToID(string.IsNullOrEmpty(glowProperty) ? "_EmissionColor" : glowProperty);
        }

        /// <summary>
        /// The portal's state: <paramref name="built"/> how far it has stood up (0..1), <paramref name="spin"/> its
        /// speed (0..1 of flat out), <paramref name="spinAngle"/> how far the built-in rotor has turned (radians),
        /// <paramref name="open"/> how open it is (0..1), and the portal's <paramref name="colour"/>.
        /// </summary>
        public void SetGateState(float built, float spin, float spinAngle, float open, Color colour)
        {
            Prepare();
            float b = Mathf.Clamp01(built);
            float grown = 1f - (1f - b) * (1f - b) * (1f - b);
            transform.localScale = restScale * Mathf.Max(0.0001f, grown);

            Quaternion turn = Quaternion.AngleAxis(spinAngle * spinSpeed * Mathf.Rad2Deg, Vector3.forward);
            Vector3 centre = ParelPortalFrameSpec.Centre;
            for (int i = 0; i < spinParts.Length; i++)
            {
                if (spinParts[i] == null) continue;
                Vector3 at = transform.TransformPoint(centre + turn * (restPositions[i] - centre));
                spinParts[i].SetPositionAndRotation(at, transform.rotation * turn * restRotations[i]);
            }

            Color tint = (portalColour ? colour : glowColour) * (glowStrength * (0.12f + 0.88f * Mathf.Max(Mathf.Clamp01(spin), Mathf.Clamp01(open))) * b);
            foreach (Renderer r in glowRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(glowId, tint);
                r.SetPropertyBlock(block);
            }
        }
    }
}
