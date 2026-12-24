using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.ItemSDK
{
    /// <summary>How a prop sits in the hand.</summary>
    public enum ParelPropHold
    {
        /// <summary>The nearest <see cref="ParelPropGrip"/> snaps into the palm (a camera, a torch, a sword).</summary>
        Grip,
        /// <summary>It stays where it was grabbed (a ball, a box, a plant).</summary>
        Free
    }

    /// <summary>What a prop does when it is let go.</summary>
    public enum ParelPropRelease
    {
        /// <summary>Falls (or flies, when thrown) under physics.</summary>
        Drop,
        /// <summary>Stays where it was let go, in the air.</summary>
        Float,
        /// <summary>Goes back to its owner's hip after a moment.</summary>
        Return
    }

    /// <summary>
    /// The root of a user prop: something a player owns and brings into any world, the way they bring the camera.
    /// Everything the prop is sits under this object. Players pick it up, hold it (by its <see cref="ParelPropGrip"/>s),
    /// use it with the trigger (its <see cref="ParelPropAction"/>s) and let go of it; everyone in the instance sees it
    /// move. The game keeps it in its owner's hands: other players can look but not take it.
    /// <para>Build: the prop is modelled at real size, with its origin where it rests on the floor.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("ParelVR/Props/Prop Descriptor")]
    public sealed class ParelPropDescriptor : MonoBehaviour, IParelItemRoot
    {
        [SerializeField, HideInInspector] private string itemId = "";

        public string ItemId { get => itemId; set => itemId = value ?? ""; }
        public string Kind => ParelItemBundleFormat.PropKind;
        public string Slot => "";

        /// <summary>A prop must fit in a box this size (m) on every side.</summary>
        public const float MaxSize = 3f;

        [Tooltip("How it sits in the hand: snapped by a grip, or held where it was grabbed.")]
        public ParelPropHold hold = ParelPropHold.Grip;

        [Tooltip("What it does when let go.")]
        public ParelPropRelease release = ParelPropRelease.Drop;

        [Tooltip("Falls when dropped (Drop only).")]
        public bool useGravity = true;

        [Tooltip("Can be thrown: it keeps the hand's speed when let go.")]
        public bool throwable = true;

        [Tooltip("Mass in kg, for throwing and knocking into things.")]
        [Range(0.05f, 50f)] public float mass = 1f;

        [Tooltip("Players bump into it while it lies in the world (it never pushes the player holding it).")]
        public bool collideWithPlayers;

        [Tooltip("How far in front of the owner it appears when they bring it out (m).")]
        [Range(0.3f, 3f)] public float spawnDistance = 0.8f;

        private ParelPropAction[] actions;

        /// <summary>Every action on the prop, in hierarchy order; an action's place in this list is how the game names it on the network.</summary>
        public IReadOnlyList<ParelPropAction> Actions
        {
            get
            {
                if (actions == null) actions = GetComponentsInChildren<ParelPropAction>(true);
                return actions;
            }
        }

        /// <summary>The grips, in hierarchy order.</summary>
        public ParelPropGrip[] Grips => GetComponentsInChildren<ParelPropGrip>(true);

        /// <summary>The grip nearest to <paramref name="handPosition"/> that fits that hand; null when the prop has none (held at its origin).</summary>
        public ParelPropGrip GripFor(Vector3 handPosition, bool leftHand)
        {
            ParelPropGrip best = null;
            float bestDistance = float.MaxValue;
            foreach (ParelPropGrip grip in Grips)
            {
                if (!grip.Fits(leftHand)) continue;
                float d = (grip.transform.position - handPosition).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = grip; }
            }
            return best;
        }

        /// <summary>
        /// Runs every action for <paramref name="trigger"/> here, and answers the ones everyone should see, by index:
        /// the game sends those to the other players, who run them with <see cref="RunAction"/>.
        /// </summary>
        public List<int> Fire(ParelPropTrigger trigger)
        {
            var shared = new List<int>();
            IReadOnlyList<ParelPropAction> list = Actions;
            for (int i = 0; i < list.Count; i++)
            {
                ParelPropAction action = list[i];
                if (action == null || !action.enabled || !action.Answers(trigger)) continue;
                action.Run();
                if (action.everyone) shared.Add(i);
            }
            return shared;
        }

        /// <summary>Runs one action another player's prop ran (by its index in <see cref="Actions"/>).</summary>
        public void RunAction(int index)
        {
            IReadOnlyList<ParelPropAction> list = Actions;
            if (index >= 0 && index < list.Count && list[index] != null) list[index].Run();
        }

        /// <summary>The bounds of everything the prop draws, in world space.</summary>
        public Bounds RendererBounds()
        {
            bool any = false;
            var bounds = new Bounds(transform.position, Vector3.zero);
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            return bounds;
        }

        private void OnTransformChildrenChanged() => actions = null;
    }
}
