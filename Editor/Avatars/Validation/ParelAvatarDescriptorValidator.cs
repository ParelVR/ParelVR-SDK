using System;
using System.Collections.Generic;
using System.Linq;
using ParelVR.AvatarSDK;
using ParelVR.SDK.Core.Validation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ParelVR.SDK.Avatars.Validation
{
    /// <summary>
    /// Everything the Builder checks before an avatar can be built -- the ParelVR take on the usual avatar
    /// SDK's validation list. Errors block the build; warnings and info are shown next to it, many
    /// with an Auto Fix.
    /// </summary>
    public static class ParelAvatarDescriptorValidator
    {
        public static ValidationReport Validate(ParelAvatarDescriptor descriptor)
        {
            var report = new ValidationReport();
            if (descriptor == null)
            {
                report.AddError("No avatar selected.");
                return report;
            }

            GameObject root = descriptor.gameObject;
            if (!root.activeInHierarchy)
            {
                report.AddWarning($"'{root.name}' is disabled in the scene -- it will upload, but you can't preview it.", () =>
                {
                    Undo.RecordObject(root, "Enable Avatar");
                    root.SetActive(true);
                });
            }

            CheckRig(descriptor, report);
            CheckView(descriptor, report);
            CheckLipSync(descriptor, report);
            CheckComponents(root, report);
            CheckExpressions(descriptor, report);
            CheckLayers(descriptor, report);
            CheckDynamics(root, report);
            CheckScale(root, report);
            CheckEyeLook(descriptor, report);
            CheckStations(root, report);
            ParelAvatarToolsValidator.Check(descriptor, report);
            ParelAdvancedValidator.Check(descriptor, report);
            CheckPerformance(root, report);
            return report;
        }

        private static void CheckStations(GameObject root, ValidationReport report)
        {
            foreach (ParelStation station in root.GetComponentsInChildren<ParelStation>(true))
            {
                if (station.GetComponent<Collider>() != null) continue;
                report.AddWarning($"Station '{station.name}' has no Collider, so nobody can point at it to sit.", () =>
                {
                    var box = Undo.AddComponent<BoxCollider>(station.gameObject);
                    box.isTrigger = true;
                    box.size = new Vector3(0.5f, 0.5f, 0.5f);
                }, station);
            }
        }

        private static void CheckEyeLook(ParelAvatarDescriptor descriptor, ValidationReport report)
        {
            if (!descriptor.EnableEyeLook) return;
            ParelAvatarDescriptor.CustomEyeLookSettings s = descriptor.EyeLookSettings;
            if (s.leftEye == null && s.rightEye == null)
            {
                report.AddWarning("Eye Look is on but no eye bones are set, so the eyes won't move. Set them under Eye Look > Eyes > Transforms.", null, descriptor);
            }
            switch (s.eyelidType)
            {
                case ParelAvatarDescriptor.EyelidType.Blendshapes:
                    if (s.eyelidsSkinnedMesh == null || s.eyelidsBlendshapes == null || s.eyelidsBlendshapes.Length == 0 || s.eyelidsBlendshapes[0] < 0)
                    {
                        report.AddWarning("Eyelid Type is Blendshapes but no Blink blend shape is picked, so the avatar won't blink.", () =>
                        {
                            Undo.RecordObject(descriptor, "Auto Detect Blink");
                            descriptor.AutoDetectBlink(true);
                            EditorUtility.SetDirty(descriptor);
                        }, descriptor);
                    }
                    break;
                case ParelAvatarDescriptor.EyelidType.Bones:
                    if (s.upperLeftEyelid == null && s.upperRightEyelid == null)
                    {
                        report.AddWarning("Eyelid Type is Bones but no eyelid bones are set, so the avatar won't blink.", null, descriptor);
                    }
                    break;
            }
        }

        private static void CheckRig(ParelAvatarDescriptor descriptor, ValidationReport report)
        {
            Animator animator = descriptor.AvatarAnimator;
            if (animator == null)
            {
                Animator found = descriptor.GetComponentInChildren<Animator>(true);
                report.AddError("The Avatar Descriptor has no Animator assigned.", found == null ? (System.Action)null : () =>
                {
                    Undo.RecordObject(descriptor, "Assign Animator");
                    descriptor.AvatarAnimator = found;
                    EditorUtility.SetDirty(descriptor);
                });
                return;
            }

            if (animator.avatar == null || !animator.isHuman)
            {
                report.AddError("The avatar's rig isn't Humanoid. Select the model, set Rig > Animation Type to Humanoid, and apply.");
                return;
            }

            if (animator.runtimeAnimatorController != null)
            {
                report.AddWarning("The root Animator has a controller assigned. ParelVR supplies the locomotion controller itself, so it's ignored -- put toggles and other animation in the FX layer instead.", () =>
                {
                    Undo.RecordObject(animator, "Clear Animator Controller");
                    if (descriptor.FxController == null)
                    {
                        Undo.RecordObject(descriptor, "Move Controller to FX");
                        descriptor.FxController = animator.runtimeAnimatorController;
                        EditorUtility.SetDirty(descriptor);
                    }
                    animator.runtimeAnimatorController = null;
                    EditorUtility.SetDirty(animator);
                });
            }
        }

        private static void CheckView(ParelAvatarDescriptor descriptor, ValidationReport report)
        {
            if (!descriptor.ViewPointInitialized)
            {
                report.AddWarning("The View Point hasn't been set -- your first-person camera may sit in the wrong place.", () =>
                {
                    Undo.RecordObject(descriptor, "Auto Detect View Point");
                    descriptor.AutoDetectViewPoint();
                    EditorUtility.SetDirty(descriptor);
                });
            }
            else if (descriptor.ViewPoint.y < 0.1f)
            {
                report.AddWarning("The View Point is at the avatar's feet. Move it between the eyes.", () =>
                {
                    Undo.RecordObject(descriptor, "Auto Detect View Point");
                    descriptor.AutoDetectViewPoint();
                    EditorUtility.SetDirty(descriptor);
                });
            }
        }

        private static void CheckLipSync(ParelAvatarDescriptor descriptor, ValidationReport report)
        {
            switch (descriptor.LipSync)
            {
                case ParelAvatarDescriptor.LipSyncStyle.Default:
                    if (ParelVisemeAutoMapper.FindFaceMesh(descriptor.gameObject) == null)
                    {
                        report.AddInfo("No viseme blend shapes were found, so this avatar's mouth won't move when you talk.");
                    }
                    break;
                case ParelAvatarDescriptor.LipSyncStyle.JawFlapBone:
                    if (descriptor.JawBone == null) report.AddWarning("Lip sync is set to Jaw Flap Bone but no jaw bone is assigned, so the mouth will not move.");
                    break;
                case ParelAvatarDescriptor.LipSyncStyle.JawFlapBlendShape:
                    if (descriptor.JawFlapMesh == null || ParelVisemeAutoMapper.BlendShapeIndex(descriptor.JawFlapMesh, descriptor.JawFlapBlendShape) < 0)
                    {
                        report.AddWarning("Lip sync is set to Jaw Flap Blend Shape but the mesh or blend shape is not set, so the mouth will not move.");
                    }
                    break;
                case ParelAvatarDescriptor.LipSyncStyle.VisemeBlendShape:
                    if (descriptor.VisemeSkinnedMesh == null)
                    {
                        report.AddWarning("Lip sync is set to Viseme Blend Shape but no face mesh is assigned.", () => AutoLipSync(descriptor));
                    }
                    else
                    {
                        string[] names = descriptor.VisemeBlendShapes;
                        int missing = 0;
                        for (int i = 10; i < 15; i++)
                        {
                            if (ParelVisemeAutoMapper.BlendShapeIndex(descriptor.VisemeSkinnedMesh, names[i]) < 0) missing++;
                        }
                        if (missing > 0)
                        {
                            report.AddWarning($"{missing} of the 5 vowel visemes (aa, E, ih, oh, ou) aren't mapped to a blend shape.", () => AutoLipSync(descriptor));
                        }
                    }
                    break;
            }
        }

        private static void AutoLipSync(ParelAvatarDescriptor descriptor)
        {
            Undo.RecordObject(descriptor, "Auto Detect Lip Sync");
            descriptor.AutoDetectLipSync(true);
            descriptor.AutoDetectBlink(false);
            EditorUtility.SetDirty(descriptor);
        }

        private static void CheckComponents(GameObject root, ValidationReport report)
        {
            var disallowed = new List<Component>();
            var missing = new List<GameObject>();
            ParelAvatarComponentPolicy.FindDisallowed(root, disallowed, missing);

            if (disallowed.Count > 0)
            {
                string types = string.Join(", ", disallowed.Select(c => c.GetType().Name).Distinct().Take(8));
                report.AddWarning($"{disallowed.Count} component(s) aren't allowed on avatars and will be removed from the upload: {types}", () =>
                {
                    foreach (Component c in disallowed)
                    {
                        if (c != null) Undo.DestroyObjectImmediate(c);
                    }
                });
            }

            if (missing.Count > 0)
            {
                report.AddWarning($"{missing.Count} object(s) have missing scripts. They're removed from the upload.", () =>
                {
                    foreach (GameObject go in missing)
                    {
                        if (go != null)
                        {
                            Undo.RegisterCompleteObjectUndo(go, "Remove Missing Scripts");
                            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
                        }
                    }
                });
            }
        }

        private static void CheckExpressions(ParelAvatarDescriptor descriptor, ValidationReport report)
        {
            ParelExpressionsMenu menu = descriptor.ExpressionsMenu;
            ParelExpressionParameters parameters = descriptor.ExpressionParameters;

            if (parameters != null)
            {
                int cost = parameters.CalcTotalCost();
                if (cost > ParelExpressionParameters.MaxSyncedBits)
                {
                    report.AddError($"Synced Expression Parameters use {cost} of {ParelExpressionParameters.MaxSyncedBits} bits. Remove some or untick Synced on the ones others don't need to see.");
                }

                var seen = new HashSet<string>();
                foreach (ParelExpressionParameters.Parameter p in parameters.parameters)
                {
                    if (p == null || string.IsNullOrWhiteSpace(p.name)) continue;
                    if (!seen.Add(p.name)) report.AddError($"Expression Parameter '{p.name}' is defined more than once.");
                }
            }

            if (menu != null)
            {
                if (parameters == null)
                {
                    report.AddError("An Expressions Menu is assigned but no Expression Parameters. Every menu control needs its parameter defined there.");
                }

                var visited = new HashSet<ParelExpressionsMenu>();
                CheckMenu(menu, parameters, report, visited, menu.name);
            }

            AnimatorController fx = descriptor.FxController as AnimatorController;
            if (fx != null && parameters != null)
            {
                foreach (ParelExpressionParameters.Parameter p in parameters.parameters)
                {
                    if (p == null || string.IsNullOrWhiteSpace(p.name)) continue;
                    AnimatorControllerParameter ap = fx.parameters.FirstOrDefault(x => x.name == p.name);
                    if (ap == null)
                    {
                        report.AddInfo($"Parameter '{p.name}' isn't used by the FX controller.");
                        continue;
                    }
                    bool compatible = (p.valueType == ParelExpressionParameters.ValueType.Bool && (ap.type == AnimatorControllerParameterType.Bool || ap.type == AnimatorControllerParameterType.Trigger))
                        || (p.valueType == ParelExpressionParameters.ValueType.Int && ap.type == AnimatorControllerParameterType.Int)
                        || (p.valueType == ParelExpressionParameters.ValueType.Float && ap.type == AnimatorControllerParameterType.Float);
                    if (!compatible)
                    {
                        report.AddWarning($"Parameter '{p.name}' is a {p.valueType} in Expression Parameters but a {ap.type} in the FX controller. It will be converted, but matching types avoids surprises.");
                    }
                }
            }
        }

        private static readonly ParelAvatarLayer[] AllLayers =
        {
            ParelAvatarLayer.Base, ParelAvatarLayer.Additive, ParelAvatarLayer.Gesture, ParelAvatarLayer.Action,
            ParelAvatarLayer.FX, ParelAvatarLayer.Sitting, ParelAvatarLayer.TPose, ParelAvatarLayer.IKPose,
        };

        private static void CheckLayers(ParelAvatarDescriptor descriptor, ValidationReport report)
        {
            // ParelVR's IK runs inside the Base layer's IK pass: without it, tracking does not move the body.
            if (descriptor.BaseLayer is AnimatorController baseController && baseController.layers.Length > 0 && !baseController.layers[0].iKPass)
            {
                report.AddError("The Base layer's first animator layer needs IK Pass switched on, or head and hand tracking will not move the avatar.",
                    () => global::ParelVR.SDK.Avatars.Inspectors.ParelAvatarDescriptorEditor.EnableIkPass(baseController));
            }

            foreach (ParelAvatarLayer layer in AllLayers)
            {
                RuntimeAnimatorController assigned = descriptor.GetLayer(layer);
                if (assigned == null) continue;
                if (!(assigned is AnimatorController controller))
                {
                    report.AddWarning($"The {layer} layer uses an Animator Override Controller. Use a plain Animator Controller so its parameters and behaviours can be checked.");
                    continue;
                }

                int foreign = 0;
                foreach (StateMachineBehaviour behaviour in controller.GetBehaviours<StateMachineBehaviour>())
                {
                    if (behaviour == null || behaviour.GetType().Namespace != "ParelVR.AvatarSDK") foreign++;
                }
                if (foreign > 0)
                {
                    report.AddWarning($"The {layer} layer has {foreign} state behaviour(s) that are not from the ParelVR Avatar SDK (or are missing). They do nothing in ParelVR.");
                }
            }

            if (descriptor.AdditiveLayer != null)
            {
                report.AddInfo("The Additive layer is blended as a normal layer on top of locomotion in ParelVR; keep its animations small (breathing, sway).");
            }
        }

        /// <summary>
        /// Common Motion Bone set-up mistakes, one sentence each. Shared by the avatar Builder and the
        /// Motion Bone inspector.
        /// </summary>
        internal static void CollectMotionBoneIssues(ParelMotionBone bone, List<string> issues)
        {
            Transform chain = bone.Root;
            ParelAvatarDescriptor descriptor = bone.GetComponentInParent<ParelAvatarDescriptor>(true);
            Transform avatar = descriptor != null ? descriptor.transform : null;

            if (avatar != null && !chain.IsChildOf(avatar))
            {
                issues.Add($"Root Transform '{chain.name}' is outside the avatar, so it isn't uploaded with it.");
            }

            int count = bone.ChainBoneCount();
            if (count > ParelMotionBone.MaxParticles)
            {
                issues.Add($"Covers {count} bones; only the first {ParelMotionBone.MaxParticles} are simulated. Split it into several Motion Bones.");
            }
            if (chain.childCount == 0 && bone.endpointPosition == Vector3.zero)
            {
                issues.Add("Starts at a bone with no children and has no Endpoint Position, so nothing will move.");
            }

            if (bone.colliders != null)
            {
                int empty = 0;
                foreach (ParelMotionBoneCollider collider in bone.colliders)
                {
                    if (collider == null)
                    {
                        empty++;
                        continue;
                    }
                    if (collider.shapeType != ParelMotionBoneCollider.ShapeType.Plane && !(collider.radius > 0f))
                    {
                        issues.Add($"Collider '{collider.name}' has no radius, so bones pass straight through it.");
                    }
                }
                if (empty > 0) issues.Add($"The Colliders list has {empty} empty slot(s).");
            }

            if (avatar == null) return;

            // Humanoid bones belong to animation and IK; simulating them makes the two fight every frame.
            Animator animator = avatar.GetComponent<Animator>();
            if (animator != null && animator.isHuman)
            {
                for (HumanBodyBones humanBone = HumanBodyBones.Hips; humanBone < HumanBodyBones.LastBone; humanBone++)
                {
                    Transform t = animator.GetBoneTransform(humanBone);
                    if (t == null) continue;
                    // The humanoid Jaw is not driven by animation or IK here (lip sync uses the descriptor's
                    // own Jaw Bone), and Unity's auto rig often maps it to the first child of the head --
                    // a hair root -- which flagged hair chains that never touch the real jaw.
                    if (humanBone == HumanBodyBones.Jaw && descriptor.JawBone != t) continue;
                    bool moved = t == chain ? RotatesRoot(bone, chain) : t.IsChildOf(chain) && !IsIgnored(bone, t);
                    if (!moved) continue;
                    issues.Add($"Moves the humanoid {ObjectNames.NicifyVariableName(humanBone.ToString())} bone ('{t.name}'), which animation and IK also drive. Start the chain below it or add it to Ignore Transforms.");
                    break;
                }
            }

            // Two Motion Bones writing the same transforms fight each other.
            foreach (ParelMotionBone other in avatar.GetComponentsInChildren<ParelMotionBone>(true))
            {
                if (other == bone) continue;
                Transform otherRoot = other.Root;
                if (otherRoot == chain)
                {
                    issues.Add($"The Motion Bone on '{other.name}' has the same Root Transform; keep one of them.");
                    break;
                }
                if (otherRoot.IsChildOf(chain) && !IsIgnored(bone, otherRoot))
                {
                    issues.Add($"The Motion Bone on '{other.name}' starts inside this chain at '{otherRoot.name}', so both move those bones. Add '{otherRoot.name}' to Ignore Transforms.");
                    break;
                }
            }
        }

        /// <summary>Does the simulation turn the chain's root bone? (It only does when it can aim it at its children.)</summary>
        private static bool RotatesRoot(ParelMotionBone bone, Transform root)
        {
            int children = 0;
            for (int i = 0; i < root.childCount; i++)
            {
                if (!IsIgnored(bone, root.GetChild(i))) children++;
            }
            if (children == 0) return bone.endpointPosition != Vector3.zero;
            return children == 1 || bone.multiChildType != ParelMotionBone.MultiChildType.Ignore;
        }

        private static bool IsIgnored(ParelMotionBone bone, Transform t)
        {
            if (bone.ignoreTransforms == null) return false;
            foreach (Transform ignored in bone.ignoreTransforms)
            {
                if (ignored != null && t.IsChildOf(ignored)) return true;
            }
            return false;
        }

        private static void CheckDynamics(GameObject root, ValidationReport report)
        {
            var issues = new List<string>();
            foreach (ParelMotionBone motionBone in root.GetComponentsInChildren<ParelMotionBone>(true))
            {
                issues.Clear();
                CollectMotionBoneIssues(motionBone, issues);
                foreach (string issue in issues) report.AddWarning($"Motion Bone on '{motionBone.name}': {issue}", null, motionBone);
            }

            CheckContacts(root, report);
        }

        private static void CheckContacts(GameObject root, ValidationReport report)
        {
            ParelAvatarDescriptor descriptor = root.GetComponent<ParelAvatarDescriptor>();
            var fx = descriptor != null ? descriptor.FxController as UnityEditor.Animations.AnimatorController : null;
            var known = new HashSet<string>(StringComparer.Ordinal);
            if (descriptor != null)
                foreach (ParelAvatarLayer layer in (ParelAvatarLayer[])Enum.GetValues(typeof(ParelAvatarLayer)))
                    if (descriptor.GetLayer(layer) is UnityEditor.Animations.AnimatorController controller)
                        foreach (AnimatorControllerParameter p in controller.parameters) known.Add(p.name);

            int localOnly = 0;
            foreach (ParelContactBase contact in root.GetComponentsInChildren<ParelContactBase>(true))
            {
                if (contact.localOnly) localOnly++;
                if (contact.collisionTags != null && contact.collisionTags.Count > ParelContactBase.MaxTags)
                    report.AddWarning($"Contact on '{contact.name}' has {contact.collisionTags.Count} tags; only the first {ParelContactBase.MaxTags} are used.", null, contact);
                if (!string.IsNullOrEmpty(contact.activeWhen) && known.Count > 0 && !known.Contains(contact.activeWhen))
                    report.AddWarning($"Contact on '{contact.name}' is switched on by '{contact.activeWhen}', which no playable layer has, so it is never on.", null, contact);
            }
            if (localOnly > 256) report.AddError($"The avatar has {localOnly} Local Only contacts; at most 256 are allowed.");

            foreach (ParelContactReceiver receiver in root.GetComponentsInChildren<ParelContactReceiver>(true))
            {
                bool hasOutputs = receiver.outputs != null && receiver.outputs.Exists(o => o != null && !string.IsNullOrEmpty(o.parameter));
                if (string.IsNullOrEmpty(receiver.parameter) && !hasOutputs) report.AddWarning($"Contact Receiver on '{receiver.name}' sets no parameter, so it does nothing.", null, receiver);
                if (receiver.collisionTags == null || receiver.collisionTags.Count == 0) report.AddWarning($"Contact Receiver on '{receiver.name}' has no collision tags, so nothing can touch it.", null, receiver);
                if (!receiver.allowSelf && !receiver.allowOthers) report.AddWarning($"Contact Receiver on '{receiver.name}' allows neither you nor others, so nothing can touch it.", null, receiver);
                if (receiver.onContactEnter.GetPersistentEventCount() > 0 || receiver.onContactExit.GetPersistentEventCount() > 0)
                    report.AddInfo($"Contact Receiver on '{receiver.name}' has events; events only run in worlds and are ignored on avatars.", null, receiver);

                if (known.Count == 0) continue;
                var missing = new List<string>();
                if (!string.IsNullOrEmpty(receiver.parameter) && !known.Contains(receiver.parameter)) missing.Add(receiver.parameter);
                if (receiver.outputs != null)
                    foreach (ParelContactReceiver.Output output in receiver.outputs)
                        if (output != null && !string.IsNullOrEmpty(output.parameter) && !known.Contains(output.parameter)) missing.Add(output.parameter);
                if (missing.Count > 0)
                    report.AddWarning($"Contact Receiver on '{receiver.name}' sets {string.Join(", ", missing)}, which no playable layer has" +
                                      (fx != null ? " (the receiver's \"Add these parameters to the FX controller\" button adds them)." : "."), null, receiver);
            }
        }

        private static void CheckMenu(ParelExpressionsMenu menu, ParelExpressionParameters parameters, ValidationReport report, HashSet<ParelExpressionsMenu> visited, string path)
        {
            if (menu == null || !visited.Add(menu)) return;
            if (menu.controls == null) return;

            if (menu.controls.Count > ParelExpressionsMenu.MaxControls)
            {
                report.AddError($"Menu '{path}' has {menu.controls.Count} controls; the most a page can hold is {ParelExpressionsMenu.MaxControls}. Move some into a Sub Menu.");
            }

            foreach (ParelExpressionsMenu.Control c in menu.controls)
            {
                if (c == null) continue;
                CheckParam(c.parameter?.name, parameters, report, path, c.name);
                int subCount = ParelExpressionsMenu.Control.SubParameterCount(c.type);
                for (int i = 0; i < subCount; i++) CheckParam(c.GetSubParameter(i), parameters, report, path, c.name);

                if (c.type == ParelExpressionsMenu.ControlType.SubMenu)
                {
                    if (c.subMenu == null) report.AddWarning($"Sub Menu '{c.name}' in '{path}' has no menu assigned.");
                    else CheckMenu(c.subMenu, parameters, report, visited, path + " > " + c.name);
                }

                if (c.type == ParelExpressionsMenu.ControlType.RadialPuppet && c.GetSubParameter(0) == null)
                {
                    report.AddWarning($"Radial Puppet '{c.name}' in '{path}' has no Rotation parameter.");
                }
            }
        }

        private static void CheckParam(string parameterName, ParelExpressionParameters parameters, ValidationReport report, string path, string controlName)
        {
            if (string.IsNullOrEmpty(parameterName) || parameters == null) return;
            if (parameters.FindParameter(parameterName) == null)
            {
                report.AddError($"'{controlName}' in menu '{path}' uses parameter '{parameterName}', which isn't in Expression Parameters.");
            }
        }

        private static void CheckScale(GameObject root, ValidationReport report)
        {
            Vector3 s = root.transform.localScale;
            if (Mathf.Abs(s.x - s.y) > 0.0001f || Mathf.Abs(s.y - s.z) > 0.0001f)
            {
                report.AddWarning("The avatar root is scaled unevenly. Use a uniform scale (or scale the model in its import settings).");
            }
        }

        private static void CheckPerformance(GameObject root, ValidationReport report)
        {
            ParelAvatarPerformance perf = ParelAvatarPerformance.Measure(root);
            ParelAvatarPerformance.Rank rank = perf.OverallRank;
            string summary = $"Performance: {ParelAvatarPerformance.RankLabel(rank)} on PC, {ParelAvatarPerformance.RankLabel(perf.MobileRank)} on Quest -- {perf.Triangles:N0} triangles, {perf.MaterialSlots} material slots, {perf.SkinnedMeshes} skinned meshes, {perf.Bones} bones, {perf.MotionBones} Motion Bones ({perf.MotionBoneTransforms} bones{(perf.MotionBoneWorldTransforms > 0 ? $", {perf.MotionBoneWorldTransforms} with World Collision" : string.Empty)}), {perf.Contacts} contacts.";
            if (rank == ParelAvatarPerformance.Rank.VeryPoor) report.AddWarning(summary + " Very Poor avatars may be hidden by other players' performance settings.");
            else report.AddInfo(summary);
        }
    }
}
