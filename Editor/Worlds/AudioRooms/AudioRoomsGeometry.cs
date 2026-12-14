using System;
using System.Collections.Generic;
using ParelVR.WorldSDK;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// A private physics world holding only the colliders that make rooms (see <see cref="AudioRoomsPieces"/>). Every ray
    /// and box test of the bake runs here, hitting faces from both sides. Wide flat ground sits on its own layer, as it
    /// needs less detail than walls. Once the area is known, the bake's world ends the open reach past it: sound that gets that
    /// far before it meets anything has gone to the open air, as far mountains and valley sides make echoes of their own,
    /// not part of a room's.
    /// </summary>
    internal sealed class AudioRoomsGeometry : IDisposable
    {
        private const int WallLayer = 0, GroundLayer = 1;

        private readonly ParelAudioRoomsSettings _settings;
        internal readonly List<ParelAcoustic> Materials = new List<ParelAcoustic>();
        internal PhysicsScene Physics;
        internal int ColliderCount;

        /// <summary>The area and the open reach round it: past its edge is open air.</summary>
        internal Bounds Open;

        /// <summary>Round every copied collider, and round all but wide flat ground (false Built when there is none).</summary>
        internal Bounds World, Built;

        internal bool AnyBuilt;

        private readonly Dictionary<AudioRoomsColliderId, int> _material = new Dictionary<AudioRoomsColliderId, int>();
        private readonly HashSet<AudioRoomsColliderId> _convex = new HashSet<AudioRoomsColliderId>();
        private readonly Dictionary<ParelAcoustic, int> _index = new Dictionary<ParelAcoustic, int>();
        private Scene _preview;

        private AudioRoomsGeometry(ParelAudioRoomsSettings settings) => _settings = settings;

        /// <summary>Every collider, hit from either side.</summary>
        internal static QueryParameters Query => new QueryParameters((1 << WallLayer) | (1 << GroundLayer), false, QueryTriggerInteraction.Ignore, true);

        /// <summary>Every collider but wide flat ground.</summary>
        internal static QueryParameters DetailQuery => new QueryParameters(1 << WallLayer, false, QueryTriggerInteraction.Ignore, true);

        /// <summary>Copies every collider that counts; the open edge is the world's until <see cref="SetArea"/>.</summary>
        internal static AudioRoomsGeometry Copy(Scene scene, int mask, ParelAudioRoomsSettings settings)
        {
            var g = new AudioRoomsGeometry(settings) { _preview = EditorSceneManager.NewPreviewScene() };
            g.Physics = g._preview.GetPhysicsScene();
            UnityEngine.Physics.SyncTransforms();
            foreach (Collider c in AudioRoomsPieces.Of(scene, mask, settings.walls)) g.Add(c);
            UnityEngine.Physics.SyncTransforms();
            g.SetArea(g.World);
            return g;
        }

        /// <summary>Puts the open edge the open reach past the area.</summary>
        internal void SetArea(Bounds area)
        {
            Open = area;
            Open.Expand(2f * _settings.players.openReach);
        }

        /// <summary>The material index of a collider the bake's rays hit.</summary>
        internal int MaterialOf(AudioRoomsColliderId collider) => _material.TryGetValue(collider, out int m) ? m : 0;

        /// <summary>How far a ray from a point inside the open edge runs before it passes the edge.</summary>
        internal float ToOpenEdge(Vector3 from, Vector3 dir) => AudioRoomsVectors.BoxExit(Open.min, Open.max, from, dir);

        /// <summary>Is the collider a convex solid (all points between two inside it are inside it too)?</summary>
        internal bool IsConvex(AudioRoomsColliderId collider) => _convex.Contains(collider);

        public void Dispose()
        {
            if (_preview.IsValid()) EditorSceneManager.ClosePreviewScene(_preview);
        }

        private void Add(Collider source)
        {
            var go = new GameObject(source.name);
            SceneManager.MoveGameObjectToScene(go, _preview);
            Transform t = source.transform;
            go.transform.SetPositionAndRotation(t.position, t.rotation);
            go.transform.localScale = t.lossyScale;
            Collider copy = AudioRoomsColliderCopy.Make(source, go);
            if (copy == null)
            {
                Object.DestroyImmediate(go);
                return;
            }

            bool ground = IsGround(source);
            go.layer = ground ? GroundLayer : WallLayer;
            Grow(ref World, source.bounds, ColliderCount == 0);
            if (!ground) Grow(ref Built, source.bounds, !AnyBuilt);
            AnyBuilt |= !ground;
            AudioRoomsColliderId id = AudioRoomsColliderId.Of(copy);
            _material[id] = IndexOf(ParelRaycastAudioEngine.MaterialOf(source));
            if (copy is BoxCollider || copy is SphereCollider || copy is CapsuleCollider || copy is MeshCollider { convex: true }) _convex.Add(id);
            ColliderCount++;
        }

        private static void Grow(ref Bounds into, Bounds b, bool first)
        {
            if (first) into = b;
            else into.Encapsulate(b);
        }

        private bool IsGround(Collider c)
        {
            Vector3 size = c.bounds.size;
            ParelAudioRoomsSettings.Detail d = _settings.detail;
            return size.x > d.groundWidth && size.z > d.groundWidth && (c is TerrainCollider || size.y < d.groundThickness);
        }

        private int IndexOf(ParelAcoustic acoustic)
        {
            if (_index.TryGetValue(acoustic, out int i)) return i;
            i = Materials.Count;
            Materials.Add(acoustic);
            _index[acoustic] = i;
            return i;
        }
    }
}
