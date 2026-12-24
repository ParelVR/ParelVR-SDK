using System.Collections.Generic;
using System.Linq;
using ParelVR.ItemSDK;
using ParelVR.SDK.Items.Build;
using UnityEngine;

namespace ParelVR.SDK.Items.Validation
{
    public sealed class ParelItemCheck
    {
        public bool Blocks;
        public string Message;
        public Object Focus;

        public ParelItemCheck(bool blocks, string message, Object focus = null)
        {
            Blocks = blocks;
            Message = message;
            Focus = focus;
        }
    }

    /// <summary>
    /// What stops an item from being built (Blocks) and what is worth knowing first. Props and portal frames each
    /// have their own rules; both share the component policy and the "everything points inside the item" rule.
    /// </summary>
    public static class ParelItemChecks
    {
        public const int PropTrianglesMax = 70000, PropTrianglesQuest = 15000;

        public static List<ParelItemCheck> Run(GameObject root, out ParelItemStats stats)
        {
            var checks = new List<ParelItemCheck>();
            stats = ParelItemStats.Measure(root);
            if (root == null) return checks;
            var prop = root.GetComponent<ParelPropDescriptor>();
            var frame = root.GetComponent<ParelPortalFrame>();
            if (prop != null && frame != null)
            {
                checks.Add(new ParelItemCheck(true, "This object is both a prop and a portal frame. Keep one of the two components.", root));
                return checks;
            }
            if (!stats.HasRenderers) checks.Add(new ParelItemCheck(true, "Nothing under it draws: add the item's meshes as children.", root));
            Components(root, prop != null, checks);
            if (prop != null) ParelPropChecks.Run(prop, stats, checks);
            if (frame != null) ParelFrameChecks.Run(frame, stats, checks);
            return checks;
        }

        private static void Components(GameObject root, bool isProp, List<ParelItemCheck> checks)
        {
            var disallowed = new List<Component>();
            var missing = new List<GameObject>();
            ParelItemComponentPolicy.FindDisallowed(root, isProp, disallowed, missing);
            if (missing.Count > 0)
                checks.Add(new ParelItemCheck(false, $"{missing.Count} object(s) have missing scripts; they are left out of the build.", missing[0]));
            if (disallowed.Count == 0) return;
            string names = string.Join(", ", disallowed.Select(c => c.GetType().Name).Distinct().Take(6));
            string what = isProp ? "Props" : "Cosmetics";
            checks.Add(new ParelItemCheck(false, $"{what} can't carry {names}: left out of the build ({disallowed.Count} component(s)). Items run in other players' worlds, so only ParelVR's item components and Unity's drawing, sound and physics parts are kept.", disallowed[0]));
        }

        /// <summary>A step that points at something outside the item (it would be missing in the game).</summary>
        public static bool Outside(Object reference, Transform root)
        {
            if (reference == null) return false;
            Transform t = reference is Component c ? c.transform : reference is GameObject g ? g.transform : null;
            return t == null || !t.IsChildOf(root);
        }

        public static string Both(float metres) => ParelPortalFrameSpec.Both(metres);
    }
}
