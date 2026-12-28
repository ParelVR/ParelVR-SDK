using System;
using ParelVR.AvatarSDK;
using PVR.Avatar;
using uLipSync;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ParelVR.SDK.Avatars.Inspectors
{
    internal sealed class ParelLipSyncMouth : IDisposable
    {
        private const string GameProfileGuid = "0beeb56a431ea1646bb55ff6c6fc5a62";

        private readonly ParelPreviewAvatar _copy;
        private readonly ParelAvatarDescriptor _descriptor;
        private readonly PVRLipSyncAnalyser _analyser = new PVRLipSyncAnalyser();
        private readonly bool _ownsProfile;
        private SkinnedMeshRenderer _face;
        private PVRFaceShapes _shapes;
        private int _jawShape;

        private ParelLipSyncMouth(ParelAvatarDescriptor avatar, Profile profile)
        {
            _ownsProfile = !BasisUlipSyncDriver.IsInitialized;
            BasisUlipSyncDriver.Initialize(profile);
            _copy = new ParelPreviewAvatar(avatar);
            _descriptor = _copy.Root.GetComponent<ParelAvatarDescriptor>();
        }

        public ParelAvatarLipSync Section { get; private set; }
        public float[] SoundLevels => _analyser.SoundLevels;
        public float Volume => _analyser.Volume;
        public float JawOpening { get; private set; }
        public bool MovesJaw => PVRLipSyncRig.MovedJawBone(_descriptor, Section) != null || _jawShape >= 0;

        public string Moves
        {
            get
            {
                if (_shapes != null)
                {
                    string missing = _shapes.Missing > 0 ? $"; {_shapes.Missing} rows name a mesh or blend shape the avatar doesn't have" : "";
                    return $"{_shapes.Shapes.Count} blend shapes, from the section's sounds{missing}";
                }
                if (_face.name != PVRLipSyncRig.ProbeName) return $"The visemes on {_face.name}";
                return _descriptor.LipSync == ParelAvatarDescriptor.LipSyncStyle.VisemeParameterOnly
                    ? "Nothing on the face: Viseme Parameter Only leaves the mouth to the FX animator, which the preview doesn't run"
                    : "The jaw only";
            }
        }

        public static ParelLipSyncMouth Start(ParelAvatarDescriptor avatar, out string problem)
        {
            problem = null;
            if (avatar.LipSync == ParelAvatarDescriptor.LipSyncStyle.None)
            {
                problem = "The descriptor's Lip Sync is None, so the game never moves this mouth.";
                return null;
            }
            var profile = AssetDatabase.LoadAssetAtPath<Profile>(AssetDatabase.GUIDToAssetPath(GameProfileGuid));
            if (profile == null)
            {
                problem = "The game's lip sync profile is missing from this project: reinstall the ParelVR SDK.";
                return null;
            }
            var mouth = new ParelLipSyncMouth(avatar, profile);
            problem = mouth.Rebuild();
            if (problem == null) return mouth;
            mouth.Dispose();
            return null;
        }

        public string Rebuild()
        {
            DropProbe();
            Section = ParelAdvancedAvatarDescriptor.For<ParelAvatarLipSync>(_descriptor);
            _face = PVRLipSyncRig.VisemeFace(_descriptor, out int[] visemes);
            if (_face == null) return "The descriptor's Lip Sync has no face mesh: set one, or pick Default to let the game find it.";
            HideProbe();
            if (_face.sharedMesh == null || _face.sharedMesh.blendShapeCount == 0) return $"{_face.name} has no blend shapes, so the game can't move it.";
            _analyser.Setup(Section, _face, visemes);
            _shapes = Section.DrivesShapes ? PVRFaceShapes.Build(Section, _copy.Animator, _face, visemes, PVRLipSyncRig.RowFace(_descriptor, _face)) : null;
            _jawShape = PVRLipSyncRig.JawShapeIndex(_descriptor);
            return null;
        }

        public void Hear(float[] samples, int count, float deltaTime)
        {
            if (count > 0) _analyser.Hear(samples, 1, count);
            _analyser.Simulate(deltaTime);
            _analyser.Apply();
            JawOpening = Section.JawOpening(_analyser.SoundLevels);
            PVRLipSyncRig.MoveJaw(_descriptor, Section, _jawShape, JawOpening);
            _shapes?.Write(Section, _analyser.SoundLevels, null);
        }

        public void Dispose()
        {
            _analyser.Dispose();
            DropProbe();
            _copy.Dispose();
            if (_ownsProfile) BasisUlipSyncDriver.DisposeShared();
        }

        private void HideProbe()
        {
            if (_face.name != PVRLipSyncRig.ProbeName) return;
            _face.gameObject.hideFlags = ParelPreviewAvatar.Flags;
            _face.sharedMesh.hideFlags = HideFlags.HideAndDontSave;
            _face.sharedMaterial.hideFlags = HideFlags.HideAndDontSave;
        }

        private void DropProbe()
        {
            if (_face == null || _face.name != PVRLipSyncRig.ProbeName) return;
            Object.DestroyImmediate(_face.sharedMesh);
            Object.DestroyImmediate(_face.sharedMaterial);
            Object.DestroyImmediate(_face.gameObject);
            _face = null;
        }
    }
}
