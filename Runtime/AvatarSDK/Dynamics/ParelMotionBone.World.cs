using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>World Collision: the bones rest on and slide along the world's own colliders.</summary>
    public sealed partial class ParelMotionBone
    {
        /// <summary>A bone is at least this thick against the world, so Radius 0 chains rest on a floor instead of in it.</summary>
        private const float MinWorldRadius = 0.005f;
        /// <summary>The least room (meters at scale 1) a chain looks for colliders in past last frame's bounds, on top of its swing.</summary>
        private const float ReachMargin = 0.1f;
        /// <summary>Share of a bone's sliding speed the world takes each step it touches it.</summary>
        private const float WorldFriction = 0.5f;

        private Bounds _reach;

        /// <summary>Where the chain can be during this frame's steps (World Collision looks for colliders there).</summary>
        internal Bounds WorldReach => _reach;

        /// <summary>World Collision checks one step of this chain took the last time it had the world; 0 until then.</summary>
        internal int WorldChecksPerStep;

        /// <summary>Whether this frame's steps have the world. The system grants it within its budget, nearest chains first.</summary>
        internal bool WorldThisFrame;

        /// <summary>The World Collision checks this frame's steps are expected to take; 0 when the frame takes no step.</summary>
        internal int WorldCostThisFrame(float deltaTime)
        {
            int steps = Mathf.Min(MaxStepsPerFrame, Mathf.FloorToInt((_accumulator + FrameTime(deltaTime)) * ReferenceRate));
            if (steps <= 0) return 0;
            return 1 + steps * (WorldChecksPerStep > 0 ? WorldChecksPerStep : 2 * _count);
        }

        private void NoteWorldChecks(int checks, int steps)
        {
            if (steps > 0) WorldChecksPerStep = Mathf.Max(1, (checks + steps - 1) / steps);
        }

        /// <summary>
        /// Last frame's bounds, also carried by the root's move this frame, plus room for the swing: the fastest bone's last
        /// step for as many steps as a frame can take, and at least <see cref="ReachMargin"/> at the avatar's scale.
        /// </summary>
        private Bounds ReachThisFrame(float scale)
        {
            float fastest = 0f;
            for (int i = 1; i < _count; i++) fastest = Mathf.Max(fastest, (_particles[i].Position - _particles[i].PrevPosition).sqrMagnitude);
            float margin = Mathf.Max(MinWorldRadius, ReachMargin * scale) + Mathf.Sqrt(fastest) * MaxStepsPerFrame;
            Bounds reach = _bounds;
            Bounds carried = _bounds;
            carried.center += _particles[0].AnimPosition - _particles[0].Position;
            reach.Encapsulate(carried);
            reach.Expand(2f * margin);
            return reach;
        }

        /// <summary>
        /// Keeps one bone out of the world by turning it about its parent, its length kept, against each collider as it is
        /// at this step's moment <paramref name="u"/>. The bone can't go through a surface (thin walls, one-sided floors; a
        /// bone left behind one comes back), its tip can't sink into one, and neither can the middle of a long bone (a tail
        /// over a table edge). A bone whose parent is too deep in the world to reach out follows its parent. Touching the
        /// world stops a bone sinking further and takes some of its slide.
        /// </summary>
        private void CollideWorld(ref Particle p, ref Particle parent, Vector3 restOffset, List<ParelMotionBoneWorld.Nearby> world, float u)
        {
            float radius = Mathf.Max(p.Radius, MinWorldRadius);
            Vector3 pivot = parent.Position;
            Vector3 touched = Vector3.zero;

            for (int c = 0; c < world.Count; c++)
            {
                if (ParelMotionBoneWorld.Crosses(world[c], u, pivot, p.Position, radius, out Vector3 surface, out Vector3 normal))
                {
                    TurnOutOf(pivot, ref p.Position, surface, normal, restOffset, ref touched);
                }
            }
            for (int c = 0; c < world.Count; c++)
            {
                if (ParelMotionBoneWorld.Overlaps(world[c], u, p.Position, radius, out Vector3 normal, out float depth))
                {
                    TurnOutOf(pivot, ref p.Position, p.Position + normal * depth, normal, restOffset, ref touched);
                }
            }
            if (p.RestLength > 2f * radius) KeepMiddleOut(ref p, pivot, Mathf.Max(radius, parent.Radius), restOffset, world, u, ref touched);
            if (touched == Vector3.zero) return;

            Vector3 away = touched.normalized;
            Vector3 velocity = p.Position - p.PrevPosition;
            Vector3 slide = velocity - away * Vector3.Dot(velocity, away);
            p.PrevPosition = p.Position - slide * (1f - WorldFriction);
        }

        private static void KeepMiddleOut(ref Particle p, Vector3 pivot, float radius, Vector3 restOffset, List<ParelMotionBoneWorld.Nearby> world, float u, ref Vector3 touched)
        {
            for (int c = 0; c < world.Count; c++)
            {
                Vector3 middle = (pivot + p.Position) * 0.5f;
                if (!ParelMotionBoneWorld.Overlaps(world[c], u, middle, radius, out Vector3 normal, out float depth)) continue;
                // The tip is twice as far from the parent as the middle, so the surface it has to clear is too.
                TurnOutOf(pivot, ref p.Position, pivot + (middle + normal * depth - pivot) * 2f, normal, restOffset, ref touched);
            }
        }

        /// <summary>
        /// Turns the bone about <paramref name="pivot"/>, its length kept, until its tip is on the outer side of the plane
        /// through <paramref name="surface"/> facing <paramref name="normal"/>. It turns the way it already leans along the
        /// surface, or the way its rest pose leans when it points straight in. Nothing happens when the bone is too short
        /// to reach out.
        /// </summary>
        private static void TurnOutOf(Vector3 pivot, ref Vector3 tip, Vector3 surface, Vector3 normal, Vector3 restOffset, ref Vector3 touched)
        {
            Vector3 bone = tip - pivot;
            float length = bone.magnitude;
            if (length < 1e-6f) return;
            float need = Vector3.Dot(surface - pivot, normal) / length;
            Vector3 direction = bone / length;
            float along = Vector3.Dot(direction, normal);
            if (need > 1f || along >= need) return;

            Vector3 side = direction - normal * along;
            if (side.sqrMagnitude < 1e-8f) side = restOffset - normal * Vector3.Dot(restOffset, normal);
            if (side.sqrMagnitude < 1e-8f) side = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right);
            tip = pivot + (normal * need + side.normalized * Mathf.Sqrt(1f - need * need)) * length;
            touched += normal;
        }
    }
}
