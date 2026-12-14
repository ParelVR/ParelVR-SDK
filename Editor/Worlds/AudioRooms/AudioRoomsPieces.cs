using System.Collections.Generic;
using ParelVR.WorldSDK;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// The colliders that make rooms: no triggers, moving bodies or 3D Audio Openings, and no small props on their own.
    /// A piece too small to block sound by itself still counts when it touches one that counts, however many pieces
    /// away: a lintel over a door, a beam, the parts of a modular wall.
    /// </summary>
    internal static class AudioRoomsPieces
    {
        /// <summary>The counting colliders, in scene order.</summary>
        internal static List<Collider> Of(Scene scene, int mask, ParelAudioRoomsSettings.Walls walls)
        {
            var all = new List<Collider>();
            var counted = new HashSet<Collider>();
            var small = new List<Collider>();
            foreach (Collider c in AudioRoomsBaker.InScene<Collider>(scene))
            {
                if (!Solid(c, scene, mask)) continue;
                all.Add(c);
                if (ParelRaycastAudioEngine.BlockWeight(c) >= walls.blockWeight) counted.Add(c);
                else small.Add(c);
            }

            while (small.RemoveAll(c => Joins(c, counted, walls.touch)) > 0)
            {
            }

            return all.FindAll(counted.Contains);
        }

        private static bool Solid(Collider c, Scene scene, int mask)
        {
            if (c.isTrigger || !c.enabled || !c.gameObject.activeInHierarchy || c.gameObject.scene != scene) return false;
            if ((mask & (1 << c.gameObject.layer)) == 0 || c is CharacterController) return false;
            if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) return false;
            return c.GetComponentInParent<ParelAudioOpening>() == null;
        }

        /// <summary>Adds the collider to the counted set when it touches one in it.</summary>
        private static bool Joins(Collider c, HashSet<Collider> counted, float touch)
        {
            Bounds b = c.bounds;
            foreach (Collider other in Physics.OverlapBox(b.center, b.extents + Vector3.one * touch, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
            {
                if (other == c || !counted.Contains(other)) continue;
                counted.Add(c);
                return true;
            }

            return false;
        }
    }
}
