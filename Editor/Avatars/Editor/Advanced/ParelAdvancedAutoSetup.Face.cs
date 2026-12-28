using System;
using System.Linq;
using ParelVR.AvatarSDK;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ParelVR.SDK.Avatars.Inspectors
{
    internal static partial class ParelAdvancedAutoSetup
    {
        private const int Aa = 10, Oh = 13;

        /// <summary>
        /// Unified Expressions shapes driven by a v2 parameter of the same name (docs.vrcft.io). Eye look, lids and pupils
        /// come with the eyes' own tracking; shapes no tracking interface sends are left out.
        /// </summary>
        private static readonly string[] SameName =
        {
            "EyeSquintRight", "EyeSquintLeft",
            "BrowPinchRight", "BrowPinchLeft", "BrowLowererRight", "BrowLowererLeft", "BrowInnerUpRight", "BrowInnerUpLeft", "BrowOuterUpRight", "BrowOuterUpLeft",
            "NoseSneerRight", "NoseSneerLeft", "NasalDilationRight", "NasalDilationLeft", "NasalConstrictRight", "NasalConstrictLeft",
            "CheekSquintRight", "CheekSquintLeft", "JawOpen", "MouthClosed",
            "LipSuckUpperRight", "LipSuckUpperLeft", "LipSuckLowerRight", "LipSuckLowerLeft", "LipSuckCornerRight", "LipSuckCornerLeft",
            "LipFunnelUpperRight", "LipFunnelUpperLeft", "LipFunnelLowerRight", "LipFunnelLowerLeft",
            "LipPuckerUpperRight", "LipPuckerUpperLeft", "LipPuckerLowerRight", "LipPuckerLowerLeft",
            "MouthUpperUpRight", "MouthUpperUpLeft", "MouthLowerDownRight", "MouthLowerDownLeft", "MouthUpperDeepenRight", "MouthUpperDeepenLeft",
            "MouthCornerPullRight", "MouthCornerPullLeft", "MouthCornerSlantRight", "MouthCornerSlantLeft",
            "MouthFrownRight", "MouthFrownLeft", "MouthStretchRight", "MouthStretchLeft", "MouthDimpleRight", "MouthDimpleLeft",
            "MouthRaiserUpper", "MouthRaiserLower", "MouthPressRight", "MouthPressLeft", "MouthTightenerRight", "MouthTightenerLeft",
            "TongueOut", "TongueRoll", "TongueTwistRight", "TongueTwistLeft",
        };

        /// <summary>Shapes on one side of a two-way v2 parameter: positive or negative end (docs.vrcft.io, Parameters).</summary>
        private static readonly (string Shape, string Parameter, float Strength)[] TwoWay =
        {
            ("CheekPuffRight", "CheekPuffSuckRight", 100f), ("CheekSuckRight", "CheekPuffSuckRight", -100f),
            ("CheekPuffLeft", "CheekPuffSuckLeft", 100f), ("CheekSuckLeft", "CheekPuffSuckLeft", -100f),
            ("JawRight", "JawX", 100f), ("JawLeft", "JawX", -100f), ("JawForward", "JawZ", 100f), ("JawBackward", "JawZ", -100f),
            ("MouthUpperRight", "MouthUpperX", 100f), ("MouthUpperLeft", "MouthUpperX", -100f),
            ("MouthLowerRight", "MouthLowerX", 100f), ("MouthLowerLeft", "MouthLowerX", -100f),
            ("TongueRight", "TongueX", 100f), ("TongueLeft", "TongueX", -100f), ("TongueUp", "TongueY", 100f), ("TongueDown", "TongueY", -100f),
            ("TongueBendDown", "TongueArchY", 100f), ("TongueCurlUp", "TongueArchY", -100f),
            ("TongueSquish", "TongueShape", 100f), ("TongueFlat", "TongueShape", -100f),
        };

        private static string Mouth(ParelAvatarPoints section, ParelAvatarDescriptor descriptor, Animator animator)
        {
            if (section.mouth.IsSet) return "The mouth point is set already.";
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            SkinnedMeshRenderer face = FaceMesh(descriptor);
            string shape = MouthShape(descriptor, face);
            if (head == null || string.IsNullOrEmpty(shape)) return "Found no mouth-open shape to measure; with a jaw bone, set the point by hand.";
            if (!TryMiddleOfShape(face, shape, out Vector3 middle)) return $"{shape} moves nothing on {face.name}.";
            section.mouth = new ParelAvatarPoints.Point
            {
                bone = ParelBoneRef.For(head, animator),
                offset = Vector3.Scale(head.InverseTransformPoint(middle), head.lossyScale),
            };
            return $"Set the mouth point from {shape}.";
        }

        private static string TrackedShapes(ParelAvatarLipSync section, ParelAvatarDescriptor descriptor)
        {
            SkinnedMeshRenderer face = FaceMesh(descriptor);
            int added = 0;
            foreach (SkinnedMeshRenderer mesh in descriptor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (mesh.sharedMesh == null) continue;
                string path = mesh == face ? string.Empty : AnimationUtility.CalculateTransformPath(mesh.transform, descriptor.transform);
                for (int i = 0; i < mesh.sharedMesh.blendShapeCount; i++)
                {
                    string shape = mesh.sharedMesh.GetBlendShapeName(i);
                    if (!TryParameter(shape, out string parameter, out float strength) || Listed(section, parameter, shape, path)) continue;
                    section.trackedShapes.Add(new ParelAvatarLipSync.TrackedShape { parameter = parameter, mesh = path, shape = shape, strength = strength });
                    added++;
                }
            }
            return added == 0
                ? "Found no new blend shapes named like Unified Expressions shapes."
                : $"Added {Count(added, "face tracking row")}. Add the parameters others should see to the Expression Parameters, synced (8 bits each, {ParelExpressionParameters.MaxSyncedBits} in all).";
        }

        private static bool TryParameter(string shape, out string parameter, out float strength)
        {
            string same = SameName.FirstOrDefault(n => string.Equals(n, shape, StringComparison.OrdinalIgnoreCase));
            if (same != null)
            {
                parameter = "v2/" + same;
                strength = 100f;
                return true;
            }
            foreach ((string name, string twoWay, float side) in TwoWay)
            {
                if (!string.Equals(name, shape, StringComparison.OrdinalIgnoreCase)) continue;
                parameter = "v2/" + twoWay;
                strength = side;
                return true;
            }
            parameter = null;
            strength = 0f;
            return false;
        }

        private static bool Listed(ParelAvatarLipSync section, string parameter, string shape, string path) =>
            section.trackedShapes.Any(t =>
                t.parameter != null && (t.parameter == parameter || t.parameter.EndsWith("/" + parameter, StringComparison.Ordinal))
                && string.Equals(string.IsNullOrEmpty(t.shape) ? t.parameter.Substring(t.parameter.LastIndexOf('/') + 1) : t.shape, shape, StringComparison.OrdinalIgnoreCase)
                && (t.mesh ?? string.Empty) == path);

        private static SkinnedMeshRenderer FaceMesh(ParelAvatarDescriptor descriptor) =>
            descriptor.VisemeSkinnedMesh != null ? descriptor.VisemeSkinnedMesh : ParelVisemeAutoMapper.FindFaceMesh(descriptor.gameObject);

        private static string MouthShape(ParelAvatarDescriptor descriptor, SkinnedMeshRenderer face)
        {
            if (face == null || face.sharedMesh == null) return null;
            if (descriptor.LipSync == ParelAvatarDescriptor.LipSyncStyle.JawFlapBlendShape) return descriptor.JawFlapBlendShape;
            if (descriptor.LipSync == ParelAvatarDescriptor.LipSyncStyle.JawFlapBone) return null;
            string[] visemes = descriptor.LipSync == ParelAvatarDescriptor.LipSyncStyle.VisemeBlendShape ? descriptor.VisemeBlendShapes : ParelVisemeAutoMapper.DetectVisemes(face.sharedMesh);
            return !string.IsNullOrEmpty(visemes[Aa]) ? visemes[Aa] : visemes[Oh];
        }

        /// <summary>The middle, in world space, of the vertices a blend shape moves at least half as far as its furthest.</summary>
        private static bool TryMiddleOfShape(SkinnedMeshRenderer face, string shape, out Vector3 middle)
        {
            middle = default;
            Mesh mesh = face.sharedMesh;
            int index = ParelVisemeAutoMapper.BlendShapeIndex(face, shape);
            if (index < 0) return false;
            var deltas = new Vector3[mesh.vertexCount];
            mesh.GetBlendShapeFrameVertices(index, mesh.GetBlendShapeFrameCount(index) - 1, deltas, null, null);
            float furthest = deltas.Max(d => d.sqrMagnitude);
            if (furthest <= 0f) return false;

            var baked = new Mesh();
            try
            {
                face.BakeMesh(baked, true);
                Vector3[] at = baked.vertices;
                Vector3 sum = Vector3.zero;
                int count = 0;
                for (int i = 0; i < deltas.Length && i < at.Length; i++)
                {
                    if (deltas[i].sqrMagnitude < furthest * 0.25f) continue;
                    sum += at[i];
                    count++;
                }
                if (count == 0) return false;
                middle = face.transform.TransformPoint(sum / count);
                return true;
            }
            finally
            {
                Object.DestroyImmediate(baked);
            }
        }
    }
}
