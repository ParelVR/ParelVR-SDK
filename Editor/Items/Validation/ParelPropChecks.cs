using System.Collections.Generic;
using ParelVR.ItemSDK;
using ParelVR.SDK.Items.Build;
using UnityEngine;

namespace ParelVR.SDK.Items.Validation
{
    /// <summary>A prop's rules: its size, its triangles, its grips and its actions.</summary>
    internal static class ParelPropChecks
    {
        public static void Run(ParelPropDescriptor prop, ParelItemStats stats, List<ParelItemCheck> checks)
        {
            Transform root = prop.transform;
            if (stats.HasRenderers)
            {
                Vector3 size = stats.LocalBounds.size;
                float longest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                if (longest > ParelPropDescriptor.MaxSize)
                    checks.Add(new ParelItemCheck(true, $"It is {ParelItemChecks.Both(longest)} long; props fit in {ParelItemChecks.Both(ParelPropDescriptor.MaxSize)}. Model it at real size (1 unit = 1 m).", prop));
                else if (longest < 0.02f)
                    checks.Add(new ParelItemCheck(false, $"It is only {ParelItemChecks.Both(longest)} across. Props are modelled at real size (1 unit = 1 m).", prop));
            }
            if (stats.Triangles > ParelItemChecks.PropTrianglesMax)
                checks.Add(new ParelItemCheck(true, $"{stats.Triangles:N0} triangles; props may have {ParelItemChecks.PropTrianglesMax:N0}.", prop));
            else if (stats.Triangles > ParelItemChecks.PropTrianglesQuest)
                checks.Add(new ParelItemCheck(false, $"{stats.Triangles:N0} triangles: fine on PC, heavy on a Quest (aim for {ParelItemChecks.PropTrianglesQuest:N0}).", prop));
            if (stats.Lights > 2)
                checks.Add(new ParelItemCheck(false, $"{stats.Lights} lights. Every light costs everyone near the prop; one is usually enough. Quest versions drop them.", prop));

            if (prop.hold == ParelPropHold.Grip && prop.Grips.Length == 0)
                checks.Add(new ParelItemCheck(false, "Hold is Grip but there is no Prop Grip: it will be held by its origin. Add a Prop Grip where the hand closes round it.", prop));
            if (root.GetComponentInChildren<Collider>(true) == null)
                checks.Add(new ParelItemCheck(false, "No colliders: players grab it by its box, and it falls through floors when dropped. Add a Box or Capsule Collider that fits it.", prop));
            foreach (Rigidbody body in root.GetComponentsInChildren<Rigidbody>(true))
                if (body.transform != root) checks.Add(new ParelItemCheck(false, $"'{body.name}' has its own Rigidbody: only the prop as a whole moves under physics. Joints between parts are fine.", body));

            Actions(prop, checks);
        }

        private static void Actions(ParelPropDescriptor prop, List<ParelItemCheck> checks)
        {
            int shared = 0;
            foreach (ParelPropAction action in prop.GetComponentsInChildren<ParelPropAction>(true))
            {
                if (action.everyone) shared++;
                if (action.effects == null || action.effects.Count == 0)
                {
                    checks.Add(new ParelItemCheck(false, $"The action on '{action.name}' does nothing: add an effect.", action));
                    continue;
                }
                foreach (ParelPropEffect effect in action.effects)
                {
                    if (effect == null) continue;
                    Object target = effect.Reference();
                    if (target == null)
                        checks.Add(new ParelItemCheck(false, $"An effect of the action on '{action.name}' ({effect.kind}) points at nothing.", action));
                    else if (ParelItemChecks.Outside(target, prop.transform))
                        checks.Add(new ParelItemCheck(true, $"An effect of the action on '{action.name}' points at '{target.name}', which isn't part of the prop.", action));
                }
            }
            if (shared > 32) checks.Add(new ParelItemCheck(true, $"{shared} actions are shared with everyone; a prop may share 32.", prop));
        }
    }
}
