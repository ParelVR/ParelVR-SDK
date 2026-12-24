using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.ItemSDK
{
    /// <summary>When an action runs.</summary>
    public enum ParelPropTrigger
    {
        /// <summary>The trigger is pressed while the prop is held.</summary>
        UseDown,
        /// <summary>The trigger is let go.</summary>
        UseUp,
        /// <summary>The prop is picked up.</summary>
        PickUp,
        /// <summary>The prop is let go.</summary>
        Drop,
        /// <summary>The prop comes out (the owner brings it into the world).</summary>
        Spawn
    }

    /// <summary>
    /// Something a prop does: on <see cref="trigger"/>, its <see cref="effects"/> run in order. With
    /// <see cref="everyone"/> on, every player in the instance sees it happen (the owner's game tells theirs);
    /// off, only the player holding it does. A prop can carry any number of actions anywhere under its descriptor.
    /// </summary>
    [AddComponentMenu("ParelVR/Props/Prop Action")]
    public sealed class ParelPropAction : MonoBehaviour
    {
        [Tooltip("When it runs.")]
        public ParelPropTrigger trigger = ParelPropTrigger.UseDown;

        [Tooltip("Every player sees it (sent over the network). Off: only the player holding it.")]
        public bool everyone = true;

        [Tooltip("At most this often (s); presses in between are ignored. Keeps spam off the network.")]
        [Range(0f, 5f)] public float cooldown = 0.1f;

        public List<ParelPropEffect> effects = new List<ParelPropEffect>();

        private float lastRun = -999f;

        public bool Answers(ParelPropTrigger t) => t == trigger && Time.unscaledTime - lastRun >= cooldown;

        public void Run()
        {
            lastRun = Time.unscaledTime;
            foreach (ParelPropEffect effect in effects)
            {
                if (effect != null) effect.Run();
            }
        }
    }
}
