using System;
using UnityEngine;

namespace ParelVR.ItemSDK
{
    /// <summary>One thing an action does to the prop.</summary>
    public enum ParelPropEffectKind
    {
        /// <summary>Switch an object on if it is off, off if it is on.</summary>
        ToggleObject,
        ObjectOn,
        ObjectOff,
        PlaySound,
        StopSound,
        PlayParticles,
        StopParticles,
        /// <summary>Flip an Animator bool parameter.</summary>
        ToggleAnimatorBool,
        SetAnimatorBool,
        SetAnimatorTrigger,
        SetAnimatorFloat,
        /// <summary>Switch a light on if it is off, off if it is on.</summary>
        ToggleLight
    }

    /// <summary>
    /// One step of a <see cref="ParelPropAction"/>. Only the fields its kind uses matter: an object for the object
    /// kinds, an Audio Source for sounds, a Particle System for particles, an Animator and a parameter for the
    /// animator kinds, a Light for lights. Everything it points at must be part of the prop.
    /// </summary>
    [Serializable]
    public sealed class ParelPropEffect
    {
        public ParelPropEffectKind kind = ParelPropEffectKind.ToggleObject;
        public GameObject target;
        public AudioSource sound;
        public ParticleSystem particles;
        public Animator animator;
        [Tooltip("The Animator parameter's name.")]
        public string parameter = "";
        [Tooltip("SetAnimatorBool: on or off. SetAnimatorFloat: the value.")]
        public float value = 1f;
        public Light light;

        public void Run()
        {
            switch (kind)
            {
                case ParelPropEffectKind.ToggleObject: if (target != null) target.SetActive(!target.activeSelf); break;
                case ParelPropEffectKind.ObjectOn: if (target != null) target.SetActive(true); break;
                case ParelPropEffectKind.ObjectOff: if (target != null) target.SetActive(false); break;
                case ParelPropEffectKind.PlaySound: if (sound != null) sound.Play(); break;
                case ParelPropEffectKind.StopSound: if (sound != null) sound.Stop(); break;
                case ParelPropEffectKind.PlayParticles: if (particles != null) particles.Play(true); break;
                case ParelPropEffectKind.StopParticles: if (particles != null) particles.Stop(true); break;
                case ParelPropEffectKind.ToggleLight: if (light != null) light.enabled = !light.enabled; break;
                default: RunAnimator(); break;
            }
        }

        private void RunAnimator()
        {
            if (animator == null || string.IsNullOrEmpty(parameter) || animator.runtimeAnimatorController == null) return;
            switch (kind)
            {
                case ParelPropEffectKind.ToggleAnimatorBool: animator.SetBool(parameter, !animator.GetBool(parameter)); break;
                case ParelPropEffectKind.SetAnimatorBool: animator.SetBool(parameter, value >= 0.5f); break;
                case ParelPropEffectKind.SetAnimatorTrigger: animator.SetTrigger(parameter); break;
                case ParelPropEffectKind.SetAnimatorFloat: animator.SetFloat(parameter, value); break;
            }
        }

        /// <summary>The object this step points at (for checking it is part of the prop); null when it points at nothing.</summary>
        public UnityEngine.Object Reference()
        {
            switch (kind)
            {
                case ParelPropEffectKind.PlaySound:
                case ParelPropEffectKind.StopSound: return sound;
                case ParelPropEffectKind.PlayParticles:
                case ParelPropEffectKind.StopParticles: return particles;
                case ParelPropEffectKind.ToggleLight: return light;
                case ParelPropEffectKind.ToggleObject:
                case ParelPropEffectKind.ObjectOn:
                case ParelPropEffectKind.ObjectOff: return target;
                default: return animator;
            }
        }
    }
}
