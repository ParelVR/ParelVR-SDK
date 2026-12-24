using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;

namespace ParelVR.ItemSDK
{
    /// <summary>
    /// The components a Market item may carry. The SDK strips everything else before it builds, and the game strips
    /// it again when it loads a bundle (a bundle is never trusted for having come from the SDK). Props may collide
    /// and move under physics; portal frames are only looked at, so they carry no colliders, bodies or sound.
    /// No scripts but ParelVR's item components: an item runs in other players' worlds.
    /// </summary>
    public static class ParelItemComponentPolicy
    {
        private static readonly HashSet<Type> Shared = new HashSet<Type>
        {
            typeof(Transform),
            typeof(MeshFilter),
            typeof(MeshRenderer),
            typeof(SkinnedMeshRenderer),
            typeof(Animator),
            typeof(ParticleSystem),
            typeof(ParticleSystemRenderer),
            typeof(TrailRenderer),
            typeof(LineRenderer),
            typeof(Light),
            typeof(LODGroup),
            typeof(AimConstraint),
            typeof(LookAtConstraint),
            typeof(ParentConstraint),
            typeof(PositionConstraint),
            typeof(RotationConstraint),
            typeof(ScaleConstraint),
        };

        private static readonly HashSet<Type> PropOnly = new HashSet<Type>
        {
            typeof(AudioSource),
            typeof(Rigidbody),
            typeof(BoxCollider),
            typeof(SphereCollider),
            typeof(CapsuleCollider),
            typeof(MeshCollider),
            typeof(HingeJoint),
            typeof(FixedJoint),
            typeof(SpringJoint),
            typeof(ConfigurableJoint),
            typeof(CharacterJoint),
        };

        private const string OwnNamespace = "ParelVR.ItemSDK";

        public static bool IsAllowed(Type type, bool prop)
        {
            if (type == null) return false;
            if (Shared.Contains(type) || (prop && PropOnly.Contains(type))) return true;
            string ns = type.Namespace ?? string.Empty;
            return ns == OwnNamespace || ns.StartsWith(OwnNamespace + ".", StringComparison.Ordinal);
        }

        /// <summary>Every component under <paramref name="root"/> that isn't allowed, plus objects with missing scripts.</summary>
        public static void FindDisallowed(GameObject root, bool prop, List<Component> disallowed, List<GameObject> withMissingScripts)
        {
            if (root == null) return;
            var buffer = new List<Component>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                buffer.Clear();
                t.GetComponents(buffer);
                foreach (Component c in buffer)
                {
                    if (c == null)
                    {
                        if (withMissingScripts != null && !withMissingScripts.Contains(t.gameObject)) withMissingScripts.Add(t.gameObject);
                        continue;
                    }
                    if (!IsAllowed(c.GetType(), prop)) disallowed?.Add(c);
                }
            }
        }

        /// <summary>Removes every component that isn't allowed (dependents first, over a few passes). Answers the removed type names.</summary>
        public static List<string> RemoveDisallowed(GameObject root, bool prop)
        {
            var removed = new List<string>();
            var disallowed = new List<Component>();
            for (int pass = 0; pass < 4 && root != null; pass++)
            {
                disallowed.Clear();
                FindDisallowed(root, prop, disallowed, null);
                if (disallowed.Count == 0) break;
                for (int i = disallowed.Count - 1; i >= 0; i--)
                {
                    Component c = disallowed[i];
                    if (c == null) continue;
                    string name = c.GetType().FullName;
                    try
                    {
                        UnityEngine.Object.DestroyImmediate(c);
                        if (c == null) removed.Add(name);
                    }
                    catch (Exception)
                    {
                        // Still required by another component removed later; the next pass gets it.
                    }
                }
            }
            return removed;
        }
    }
}
