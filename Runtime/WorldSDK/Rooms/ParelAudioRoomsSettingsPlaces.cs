using System;
using UnityEngine;

namespace ParelVR.WorldSDK
{
    public sealed partial class ParelAudioRoomsSettings
    {
        /// <summary>Where players can be: the floors they reach and the air round them, which the rooms are made of.</summary>
        [Serializable]
        public sealed class Players
        {
            [Tooltip("The least free height over a floor for a player to fit there, in meters. Lower it if players crawl " +
                     "through low gaps.")]
            [Min(0.1f)] public float headroom = 1.2f;
            [Tooltip("The highest step a player walks over, in meters: anything lower on a floor does not stop a player " +
                     "standing there.")]
            [Min(0f)] public float stepHeight = 0.5f;
            [Tooltip("How high a player jumps or climbs onto another floor, in meters. Floors a player can walk, step, jump " +
                     "or drop to from a spawn point or a portal are playable.")]
            [Min(0f)] public float jumpHeight = 1f;
            [Tooltip("The steepest slope a player stands on, in degrees.")]
            [Range(0f, 89f)] public float steepestSlope = 50f;
            [Tooltip("Floors lower than this height (meters) are never playable. Set it to your world's respawn height.")]
            public float lowestFloor = -100f;
            [Tooltip("Air is a place players can be where a box this wide (meters) fits. Hollows behind narrower slits " +
                     "(inside props, between double floors, cracks in walls) are left out.")]
            [Min(0.05f)] public float playerWidth = 0.5f;
            [Tooltip("Air within this distance (meters) of where players fit is kept too, out to the walls.")]
            [Min(0f)] public float airToWalls = 0.4f;
            [Tooltip("Height over the floor (meters) from which the air players can be in is grown.")]
            [Min(0.1f)] public float chestHeight = 1f;
            [Tooltip("Listening points sit no higher than this over a floor players can reach, in meters. Raise it in " +
                     "worlds where players fly.")]
            [Min(0.5f)] public float listeningHeight = 2.6f;
            [Tooltip("A floor nobody can walk to still counts, unless at least this share of rays from over it meet the " +
                     "backs of faces: then it is shut inside a mesh.")]
            [Range(0f, 1f)] public float shutInside = 0.4f;
            [Tooltip("Rays from over each floor nobody can walk to, testing whether it is shut inside a mesh.")]
            [Min(4)] public int shutRays = 32;
            [Tooltip("How far past the built parts of the world (meters) the bake looks for floors.")]
            [Min(0f)] public float searchReach = 20f;
            [Tooltip("This far (meters) past the area the rooms cover, the world counts as open air: sound that gets " +
                     "there is gone.")]
            [Min(1f)] public float openReach = 30f;
        }

        /// <summary>How fine the bake looks at the world.</summary>
        [Serializable]
        public sealed class Detail
        {
            [Tooltip("The smallest air cell, in meters. Smaller finds thinner walls and narrower gaps; each halving takes " +
                     "several times longer and more memory.")]
            [Min(0.02f)] public float finestCell = 0.0625f;
            [Tooltip("In a big world the smallest cell grows until the cells fit Cell Budget, up to this size (meters). " +
                     "Past it the bake stops with an error.")]
            [Min(0.02f)] public float coarsestCell = 0.5f;
            [Tooltip("The most air cells, in millions. More lets big worlds keep finer detail, and uses more memory.")]
            [Min(1f)] public float cellBudget = 24f;
            [Tooltip("Wide flat ground (terrain, big floor slabs) needs less detail than walls: its cells are at least " +
                     "this size, in meters.")]
            [Min(0.02f)] public float finestGroundCell = 0.25f;
            [Tooltip("In a big world the ground's cells grow first, up to this size (meters), before walls lose detail.")]
            [Min(0.02f)] public float coarsestGroundCell = 8f;
            [Tooltip("A collider wider than this (meters) both ways and thinner than Ground Thickness is ground, and so is " +
                     "every terrain.")]
            [Min(1f)] public float groundWidth = 20f;
            [Tooltip("See Ground Width, in meters.")]
            [Min(0.01f)] public float groundThickness = 1f;
            [Tooltip("The distance between listening points, in meters. Smaller finds smaller rooms and takes longer.")]
            [Min(0.25f)] public float listeningSpacing = 1f;
            [Tooltip("The most points the bake listens from when it tells rooms apart. More tells more rooms apart and " +
                     "takes longer.")]
            [Min(16)] public int listeningAnchors = 1024;
            [Tooltip("The cells the game uses to tell which room you are in, in meters. Smaller is sharper at doorways and " +
                     "makes the rooms file bigger.")]
            [Min(0.02f)] public float lookupCell = 0.125f;
        }

        /// <summary>What is indoors and what is outdoors.</summary>
        [Serializable]
        public sealed class Covered
        {
            [Tooltip("A listening point that sees at least this share of the sky (counting straight up most) is outdoors.")]
            [Range(0f, 1f)] public float openSky = 0.5f;
            [Tooltip("A run of covered points stays indoors only where at least this share of it has a roof overhead: a " +
                     "yard's corners and a street between tall walls see little sky, but have no roof.")]
            [Range(0f, 1f)] public float roofedShare = 0.5f;
            [Tooltip("Covered air at least this far (meters, through the air) from open sky is inside a room. Shallower " +
                     "covered air joins the outdoors when its border with the open air is wide (Wide Share, under " +
                     "Splitting into rooms): eaves, a porch, a walkway with open sides. A small hut behind its doorway " +
                     "stays a room.")]
            [Min(0f)] public float roomDepth = 3.5f;
            [Tooltip("Rays per listening point that look for the sky.")]
            [Min(8)] public int skyRays = 128;
            [Tooltip("Rays per listening point that look for a roof overhead.")]
            [Min(4)] public int roofRays = 16;
            [Tooltip("How far from straight up the roof rays look, in degrees.")]
            [Range(1f, 89f)] public float roofCone = 30f;
            [Tooltip("Surfaces steeper than this (degrees) are walls, not roofs, to the roof rays: the tall walls of a " +
                     "street do not make it a room.")]
            [Range(1f, 89f)] public float roofSlope = 60f;
        }
    }
}
