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
    /// A private physics world holding only the colliders that make rooms: no triggers, moving bodies, small props or
    /// 3D Audio Openings. Every ray and box test of the bake runs here, hitting faces from both sides. Wide flat ground
    /// sits on its own layer, as it needs less detail than walls.
    /// </summary>
    internal sealed class AudioRoomsGeometry : IDisposable
    {
        private const int WallLayer = 0, GroundLayer = 1;
        private const float GroundWidth = 20f, GroundHeight = 1f;

        internal readonly List<ParelAcoustic> Materials = new List<ParelAcoustic>();
        internal PhysicsScene Physics;
        internal int ColliderCount;

        private readonly Dictionary<AudioRoomsColliderId, int> _material = new Dictionary<AudioRoomsColliderId, int>();
        private readonly HashSet<AudioRoomsColliderId> _convex = new HashSet<AudioRoomsColliderId>();
        private readonly Dictionary<ParelAcoustic, int> _index = new Dictionary<ParelAcoustic, int>();
        private Scene _preview;

        /// <summary>Every collider, hit from either side.</summary>
        internal static QueryParameters Query => new QueryParameters((1 << WallLayer) | (1 << GroundLayer), false, QueryTriggerInteraction.Ignore, true);

        /// <summary>Every collider but wide flat ground.</summary>
        internal static QueryParameters DetailQuery => new QueryParameters(1 << WallLayer, false, QueryTriggerInteraction.Ignore, true);

        /// <summary>
        /// Copies every collider a bake ray from the area can reach: the floor under it, the roof over it and the walls
        /// round it count even where the area stops short of them.
        /// </summary>
        internal static AudioRoomsGeometry Copy(Scene scene, int mask, Bounds area)
        {
            var g = new AudioRoomsGeometry { _preview = EditorSceneManager.NewPreviewScene() };
            g.Physics = g._preview.GetPhysicsScene();
            Bounds reach = area;
            reach.Expand(2f * AudioRoomsTracer.MaxPath);
            UnityEngine.Physics.SyncTransforms();
            foreach (Collider c in AudioRoomsBaker.InScene<Collider>(scene))
                if (Counts(c, scene, mask) && reach.Intersects(c.bounds)) g.Add(c);
            UnityEngine.Physics.SyncTransforms();
            return g;
        }

        /// <summary>The material index of a collider the bake's rays hit.</summary>
        internal int MaterialOf(AudioRoomsColliderId collider) => _material.TryGetValue(collider, out int m) ? m : 0;

        /// <summary>Is the collider a convex solid (all points between two inside it are inside it too)?</summary>
        internal bool IsConvex(AudioRoomsColliderId collider) => _convex.Contains(collider);

        public void Dispose()
        {
            if (_preview.IsValid()) EditorSceneManager.ClosePreviewScene(_preview);
        }

        private static bool Counts(Collider c, Scene scene, int mask)
        {
            if (c.isTrigger || !c.enabled || !c.gameObject.activeInHierarchy || c.gameObject.scene != scene) return false;
            if ((mask & (1 << c.gameObject.layer)) == 0 || c is CharacterController) return false;
            if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) return false;
            if (c.GetComponentInParent<ParelAudioOpening>() != null) return false;
            return ParelRaycastAudioEngine.BlockWeight(c) >= 0.5f;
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

            go.layer = IsGround(source) ? GroundLayer : WallLayer;
            AudioRoomsColliderId id = AudioRoomsColliderId.Of(copy);
            _material[id] = IndexOf(ParelRaycastAudioEngine.MaterialOf(source));
            if (copy is BoxCollider || copy is SphereCollider || copy is CapsuleCollider || copy is MeshCollider { convex: true }) _convex.Add(id);
            ColliderCount++;
        }

        private static bool IsGround(Collider c)
        {
            Vector3 size = c.bounds.size;
            return size.x > GroundWidth && size.z > GroundWidth && (c is TerrainCollider || size.y < GroundHeight);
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
