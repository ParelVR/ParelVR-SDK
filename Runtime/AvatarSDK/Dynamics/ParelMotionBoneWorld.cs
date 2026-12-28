using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>
    /// World Collision's side of the system: finds the world colliders near a chain once a frame, remembers where each was
    /// last frame so a step sees a moving one where it was at that step's moment, tells whether a bone goes into one, and
    /// counts the frame's checks.
    /// </summary>
    internal static class ParelMotionBoneWorld
    {
        /// <summary>A world collider near a chain this frame, with where it was at the end of last frame and where it is now.</summary>
        internal struct Nearby
        {
            public Collider Collider;
            /// <summary>Covers the collider at the end of last frame and now.</summary>
            public Bounds Bounds;
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 PrevPosition;
            public Quaternion PrevRotation;
            public bool Moved;

            /// <summary>The collider's pose at moment <paramref name="u"/> of this frame (0 = the end of last frame, 1 = now).</summary>
            public Pose At(float u) => Moved
                ? new Pose(Vector3.LerpUnclamped(PrevPosition, Position, u), Quaternion.SlerpUnclamped(PrevRotation, Rotation, u))
                : new Pose(Position, Rotation);
        }

        /// <summary>A collider's pose at the end of the frame it was last near a chain, and at the end of the frame before.</summary>
        private struct Seen
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 PrevPosition;
            public Quaternion PrevRotation;
            public int Frame;
        }

        private const int MostNearby = 1024;
        private const int IgnoreRaycastLayer = 2;
        /// <summary>The probe never moves from far below any world: only its shape is used, at the pose each check gives.</summary>
        private static readonly Vector3 ProbeParking = new Vector3(0f, -10000f, 0f);
        private static readonly Dictionary<Collider, Seen> Poses = new Dictionary<Collider, Seen>();
        private static readonly List<Collider> Forgotten = new List<Collider>();
        private static Collider[] _found = new Collider[64];
        private static SphereCollider _probe;
        private static int _frame;
        private static bool _synced;

        /// <summary>Checks made since <see cref="BeginFrame"/>.</summary>
        internal static int Used { get; private set; }

        internal static void BeginFrame()
        {
            Used = 0;
            _synced = false;
            _frame++;
            if ((_frame & 63) != 0) return;
            foreach (KeyValuePair<Collider, Seen> entry in Poses)
            {
                if (entry.Value.Frame < _frame - 1) Forgotten.Add(entry.Key);
            }
            foreach (Collider collider in Forgotten) Poses.Remove(collider);
            Forgotten.Clear();
        }

        /// <summary>The world colliders in the chain's reach this frame: on the given layers, solid, not a character, not on its own avatar.</summary>
        internal static void Collect(ParelMotionBone bone, int layers, List<Nearby> into)
        {
            into.Clear();
            if (!_synced)
            {
                // Raycast and OverlapBox see the physics scene, which only takes up Transform moves (doors, platforms) at the
                // next physics step unless they are synced.
                Physics.SyncTransforms();
                _synced = true;
            }
            Bounds reach = bone.WorldReach;
            PhysicsScene physics = bone.gameObject.scene.GetPhysicsScene();
            int found = Overlap(physics, reach, layers);
            while (found == _found.Length && _found.Length < MostNearby)
            {
                _found = new Collider[_found.Length * 2];
                found = Overlap(physics, reach, layers);
            }

            Transform own = bone.OwnerRoot != null ? bone.OwnerRoot : bone.Root;
            for (int i = 0; i < found; i++)
            {
                Collider collider = _found[i];
                _found[i] = null;
                if (collider == null || collider is CharacterController) continue;
                Transform t = collider.transform;
                if (!t.IsChildOf(own)) into.Add(Track(collider, t));
            }
        }

        private static int Overlap(PhysicsScene physics, Bounds reach, int layers)
        {
            Used++;
            return physics.OverlapBox(reach.center, reach.extents, _found, Quaternion.identity, layers, QueryTriggerInteraction.Ignore);
        }

        /// <summary>The collider now and at the end of last frame. One that wasn't near a chain last frame, or jumped, stands still.</summary>
        private static Nearby Track(Collider collider, Transform t)
        {
            bool known = Poses.TryGetValue(collider, out Seen seen);
            if (!known || seen.Frame != _frame)
            {
                Vector3 position = t.position;
                Quaternion rotation = t.rotation;
                bool steady = known && seen.Frame == _frame - 1 &&
                              (position - seen.Position).sqrMagnitude < ParelMotionBone.TeleportDistance * ParelMotionBone.TeleportDistance;
                seen = new Seen
                {
                    Position = position,
                    Rotation = rotation,
                    PrevPosition = steady ? seen.Position : position,
                    PrevRotation = steady ? seen.Rotation : rotation,
                    Frame = _frame,
                };
                Poses[collider] = seen;
            }

            bool moved = seen.PrevPosition != seen.Position || seen.PrevRotation != seen.Rotation;
            return new Nearby
            {
                Collider = collider,
                Bounds = moved ? Swept(collider.bounds, seen) : collider.bounds,
                Position = seen.Position,
                Rotation = seen.Rotation,
                PrevPosition = seen.PrevPosition,
                PrevRotation = seen.PrevRotation,
                Moved = moved,
            };
        }

        /// <summary>The collider's bounds over its move from last frame: shifted back by the move, grown by what turning can add.</summary>
        private static Bounds Swept(Bounds now, Seen seen)
        {
            Bounds before = now;
            before.center += seen.PrevPosition - seen.Position;
            now.Encapsulate(before);
            float turn = Quaternion.Angle(seen.PrevRotation, seen.Rotation) * Mathf.Deg2Rad;
            if (turn > 0f) now.Expand(2f * turn * (now.extents.magnitude + Vector3.Distance(now.center, seen.Position)));
            return now;
        }

        /// <summary>
        /// Whether the bone from <paramref name="from"/> to <paramref name="to"/>, its tip <paramref name="radius"/> thick,
        /// goes into the collider's surface where the collider is at moment <paramref name="u"/>. Gives the point the tip has
        /// to stay out past and the surface's normal.
        /// </summary>
        internal static bool Crosses(Nearby nearby, float u, Vector3 from, Vector3 to, float radius, out Vector3 surface, out Vector3 normal)
        {
            surface = default;
            normal = default;
            Vector3 bone = to - from;
            float length = bone.magnitude;
            if (length < 1e-6f) return false;
            var path = new Bounds(from, Vector3.zero);
            path.Encapsulate(to);
            path.Expand(2f * radius);
            if (!nearby.Bounds.Intersects(path)) return false;

            Used++;
            // Collider.Raycast sees the collider where it is now, so the ray goes where it would be against the collider as
            // it is now, and the hit comes back to where the collider was at this step.
            Pose then = nearby.At(u);
            var now = new Pose(nearby.Position, nearby.Rotation);
            var ray = new Ray(Carry(then, now, from), Turn(then, now, bone / length));
            if (!nearby.Collider.Raycast(ray, out RaycastHit hit, length + radius)) return false;
            normal = Turn(now, then, hit.normal);
            surface = Carry(now, then, hit.point) + normal * radius;
            return true;
        }

        /// <summary>Which way and how far a sphere must move to leave the collider as it is at moment <paramref name="u"/>. False when it isn't in it.</summary>
        internal static bool Overlaps(Nearby nearby, float u, Vector3 center, float radius, out Vector3 direction, out float depth)
        {
            direction = default;
            depth = 0f;
            if (!nearby.Bounds.Intersects(new Bounds(center, Vector3.one * (2f * radius)))) return false;

            Used++;
            SphereCollider probe = Probe;
            if (probe.radius != radius) probe.radius = radius;
            Pose at = nearby.At(u);
            return Physics.ComputePenetration(probe, center, Quaternion.identity, nearby.Collider, at.position, at.rotation, out direction, out depth)
                   && depth > 0f;
        }

        /// <summary>The point that sits on a collider at <paramref name="to"/> where <paramref name="point"/> sits on it at <paramref name="from"/>.</summary>
        private static Vector3 Carry(Pose from, Pose to, Vector3 point) => to.position + Turn(from, to, point - from.position);

        private static Vector3 Turn(Pose from, Pose to, Vector3 direction) => to.rotation * (Quaternion.Inverse(from.rotation) * direction);

        private static SphereCollider Probe
        {
            get
            {
                if (_probe != null) return _probe;
                var go = new GameObject("ParelVR Motion Bone World Probe") { layer = IgnoreRaycastLayer };
                go.transform.position = ProbeParking;
                if (Application.isPlaying)
                {
                    go.hideFlags = HideFlags.HideInHierarchy;
                    Object.DontDestroyOnLoad(go);
                }
                else
                {
                    go.hideFlags = HideFlags.HideAndDontSave;
                }
                _probe = go.AddComponent<SphereCollider>();
                _probe.isTrigger = true;
                return _probe;
            }
        }

        /// <summary>Removes the probe. Edit-mode callers (tests, tools) call it when done; in Play Mode it goes when Play Mode ends.</summary>
        internal static void ReleaseProbe()
        {
            if (_probe == null) return;
            Object.DestroyImmediate(_probe.gameObject);
            _probe = null;
        }
    }
}
