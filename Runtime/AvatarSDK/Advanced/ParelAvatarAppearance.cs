using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>
    /// Who sees each part of the avatar and where, its shadow in the wearer's own view, one place every part takes its
    /// light from, bounds padding, the look when a viewer's Shield turns Shaders off, and the clip it plays on avatar
    /// pedestals. The game applies it in PVRAvatarAppearance.
    /// </summary>
    [CreateAssetMenu(fileName = "Appearance & Visibility", menuName = "ParelVR/Avatars/Advanced/Appearance & Visibility", order = 23)]
    public sealed class ParelAvatarAppearance : ParelAvatarSection
    {
        public const int MaxParts = 64, MaxFallbacks = 64;

        public enum SeenBy
        {
            Everyone = 0,
            OnlyMe = 1,
            OnlyOthers = 2,
        }

        public enum OwnShadow
        {
            Game = 0,
            Copy = 1,
            Off = 2,
        }

        [Serializable]
        public struct Part
        {
            [Tooltip("The object: every renderer on it and below it follows this row. A later row wins over an earlier one.")]
            public ParelBoneRef target;
            public SeenBy seenBy;
            [Tooltip("Not drawn in your own view; still in your mirrors and photos and for everyone else. Its shadow stays.")]
            public bool hideInFirstPerson;
            [Tooltip("Not drawn in mirrors, photos, portals or on avatar pedestals, for anyone.")]
            public bool hideInMirrorsAndPhotos;
            [Tooltip("Its shadow in your own view. Copy: a shadow-only copy, so a part under the head (hair, a hat) keeps its shadow while the head is hidden; skinned meshes only. Off: none in your own view.")]
            public OwnShadow shadowInFirstPerson;
        }

        [Serializable]
        public struct Fallback
        {
            public ParelBoneRef renderer;
            [Tooltip("The material slot, from 0; -1 for every slot. A later row wins over an earlier one.")]
            public int slot;
            [Tooltip("Drawn in that slot when a viewer's Shield turns Shaders off. Use one of the game's shaders (Standard, VRM/MToon, Unlit/Texture and the rest of GameShaders).")]
            public Material material;
        }

        /// <summary>The game's own shaders: Shield keeps materials that use them, and makes plain copies of the rest.</summary>
        public static readonly string[] GameShaders =
        {
            "Standard", "Standard (Specular setup)",
            "VRM/MToon", "VRM10/MToon10", "UniGLTF/UniUnlit",
            "Unlit/Texture", "Unlit/Color", "Unlit/Transparent", "Unlit/Transparent Cutout",
            "Sprites/Default", "UI/Default",
            "Mobile/Diffuse", "Mobile/Particles/Alpha Blended", "Mobile/Particles/Additive",
            "Legacy Shaders/Diffuse", "Legacy Shaders/Transparent/Diffuse", "Legacy Shaders/Transparent/Cutout/Diffuse",
            "Legacy Shaders/Particles/Alpha Blended", "Legacy Shaders/Particles/Additive",
            "Particles/Standard Unlit", "Particles/Standard Surface",
            "TextMeshPro/Distance Field", "TextMeshPro/Mobile/Distance Field",
        };

        public static readonly ParelFloatSpec BoundsPaddingSpec = new ParelFloatSpec(nameof(boundsPadding), "Look", "Bounds padding", 0f, 0f, 2f, "m",
            "Grows every skinned mesh's bounds on all sides, so parts that move far from where they were modelled (long hair, " +
            "tails, wings) stop vanishing at the edge of the screen. Larger bounds draw a little more often.");

        private static readonly ParelSettingSpec[] All = { BoundsPaddingSpec };

        public List<Part> parts = new List<Part>();
        [Tooltip("Every renderer takes its light and reflections from this bone, so meshes next to each other are lit alike. None: each renderer's own.")]
        public ParelBoneRef lightingAnchor;
        public ParelFloatSetting boundsPadding;
        public List<Fallback> fallbacks = new List<Fallback>();
        [Tooltip("A humanoid clip the avatar loops on avatar pedestals in place of the game's idle. Your FX layers still run on top.")]
        public AnimationClip previewClip;

        public override string Title => "Appearance & Visibility";

        public override IReadOnlyList<ParelSettingSpec> Settings => All;

        public float BoundsPadding => BoundsPaddingSpec.Of(boundsPadding);

        /// <summary>The clip pedestals loop, or null for the game's idle.</summary>
        public AnimationClip PreviewClip => previewClip != null && previewClip.isHumanMotion ? previewClip : null;

        public override string Summary => $"{base.Summary}, {Rows}";

        /// <summary>The rows and choices besides the settings.</summary>
        public string Rows
        {
            get
            {
                string text = parts.Count + (parts.Count == 1 ? " part, " : " parts, ") + fallbacks.Count + (fallbacks.Count == 1 ? " Shield material" : " Shield materials");
                if (lightingAnchor.IsSet) text += ", one lighting anchor";
                if (previewClip != null) text += ", preview clip " + previewClip.name;
                return text;
            }
        }

        /// <summary>The row each renderer of the avatar follows; a later row wins.</summary>
        public void Resolve(Animator animator, Dictionary<Renderer, Part> into)
        {
            into.Clear();
            for (int i = 0; i < parts.Count && i < MaxParts; i++)
            {
                Transform target = parts[i].target.Resolve(animator);
                if (target == null) continue;
                foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>(true)) into[renderer] = parts[i];
            }
        }

        public override IEnumerable<string> Conflicts()
        {
            if (parts.Count > MaxParts) yield return $"Only the first {MaxParts} parts are used.";
            if (fallbacks.Count > MaxFallbacks) yield return $"Only the first {MaxFallbacks} Shield materials are used.";
            for (int i = 0; i < parts.Count; i++)
            {
                Part p = parts[i];
                if (!p.target.IsSet) yield return $"Part {i + 1} has no object.";
                if (p.seenBy == SeenBy.OnlyOthers && p.hideInMirrorsAndPhotos) yield return $"Part {i + 1} is seen by others only and hidden in mirrors and photos: you never see it, and others only in their own view.";
            }
            for (int i = 0; i < fallbacks.Count; i++)
            {
                Fallback f = fallbacks[i];
                if (!f.renderer.IsSet) yield return $"Shield material {i + 1} has no renderer.";
                if (f.material == null) yield return $"Shield material {i + 1} has no material.";
                else if (f.material.shader == null || Array.IndexOf(GameShaders, f.material.shader.name) < 0)
                    yield return $"Shield material {i + 1} ({f.material.name}) does not use one of the game's shaders; Shield draws a plain copy of it.";
            }
            if (previewClip != null && !previewClip.isHumanMotion) yield return $"The preview clip {previewClip.name} is not a humanoid clip; pedestals play the game's idle.";
        }
    }
}
