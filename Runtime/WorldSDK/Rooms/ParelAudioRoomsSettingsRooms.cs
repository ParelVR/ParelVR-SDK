using System;
using UnityEngine;

namespace ParelVR.WorldSDK
{
    public sealed partial class ParelAudioRoomsSettings
    {
        /// <summary>How the air splits into rooms, and where the borders between rooms settle.</summary>
        [Serializable]
        public sealed class Splitting
        {
            [Tooltip("Two spaces whose echoes differ by more than this (dB) are separate rooms. Lower makes more, smaller " +
                     "rooms; higher makes fewer, bigger ones.")]
            [Min(0.5f)] public float splitDb = 4f;
            [Tooltip("Two spaces are compared only where one of them hears the other within this much (dB) of its loudest: " +
                     "fainter levels rest on few rays.")]
            [Min(1f)] public float heardDb = 6f;
            [Tooltip("Rooms smaller than this (cubic meters) join the room next to them.")]
            [Min(0f)] public float smallestRoom = 4f;
            [Tooltip("Two touching rooms whose shared border is at least this share of the smaller room's size are one " +
                     "room: an opening that wide is no doorway. A shallow roofed place whose border with the open air is " +
                     "that wide is outdoors, as eaves or a porch. The size is the volume to the power 2/3.")]
            [Min(0f)] public float wideShare = 0.5f;
            [Tooltip("How far (meters) a border between rooms may move to settle in the narrowest place near it, such as " +
                     "a doorway.")]
            [Min(0f)] public float cutReach = 2f;
            [Tooltip("A border between indoors and outdoors first straightens within this distance (meters) of where it lies.")]
            [Min(0f)] public float straighten = 1f;
            [Tooltip("A part of a room that a border move would hand over keeps its new side only if what is left of the " +
                     "border is under this share: the move must narrow it, as a doorway does.")]
            [Range(0.05f, 1f)] public float narrowing = 0.6f;
            [Tooltip("A border move never gives more than this share of an indoor room to the outdoors.")]
            [Range(0f, 1f)] public float mostShed = 0.5f;
            [Tooltip("A border between indoors and outdoors never moves within this distance (meters) of a point deep " +
                     "inside a room.")]
            [Min(0f)] public float pinRadius = 0.45f;
            [Tooltip("Air further than this (meters) from the listening points that sees open sky counts as outdoors: it " +
                     "goes to the outdoors and tells how deep a room is, as over the drop beside a roofed walkway.")]
            [Min(0f)] public float openAirReach = 1.5f;
        }

        /// <summary>How the openings between rooms are shaped.</summary>
        [Serializable]
        public sealed class Openings
        {
            [Tooltip("Openings follow the border's direction averaged over this distance (meters), so a slanted gap's " +
                     "staircase of cells stays one opening. It grows to four of the finest cells where the bake made them coarse.")]
            [Min(0f)] public float smoothing = 0.5f;
            [Tooltip("A border that bends more than this (degrees) splits into one opening per side, as round the " +
                     "corner of a room open on two sides.")]
            [Range(5f, 90f)] public float mostBend = 50f;
            [Tooltip("Touching parts of a border within this distance (meters) of one flat plane make one opening. It " +
                     "grows to two of the finest cells where the bake made them coarse.")]
            [Min(0f)] public float flatness = 0.5f;
            [Tooltip("Bits of border smaller than this (square meters) join the opening next to them.")]
            [Min(0f)] public float smallestPart = 0.5f;
            [Tooltip("An opening whose gap fills less than this share of its rectangle splits in two: an L-shaped gap " +
                     "becomes two rectangles.")]
            [Range(0f, 1f)] public float leastFill = 0.5f;
            [Tooltip("A split is kept only when its two rectangles together cover at most this share of the one.")]
            [Range(0.1f, 1f)] public float splitGain = 0.7f;
            [Tooltip("Neither rectangle of a split may be smaller than this (square meters).")]
            [Min(0f)] public float smallestSplit = 0.5f;
            [Tooltip("An opening's rectangle is trimmed to where the air goes on at least this far (meters) on both " +
                     "sides: a ledge along the outside of a wall is no part of a window.")]
            [Min(0f)] public float throughDepth = 0.5f;
            [Tooltip("An opening slides along its direction at most this far (meters) to sit in the narrowest part of " +
                     "its gap.")]
            [Min(0f)] public float mostSlide = 0.5f;
            [Tooltip("A 3D Audio Opening (a door) controls the found openings within this distance (meters) of its box.")]
            [Min(0f)] public float doorReach = 0.25f;
        }

        /// <summary>What counts as a wall, and how much sound walls let through.</summary>
        [Serializable]
        public sealed class Walls
        {
            [Tooltip("How big a collider must be to count as a wall on its own: 0 = everything, 0.5 = about 1 square " +
                     "meter on its biggest side, 1 = 1.5 square meters or more. Smaller pieces still count when they " +
                     "touch a wall: a lintel over a door, the parts of a modular wall.")]
            [Range(0f, 1f)] public float blockWeight = 0.5f;
            [Tooltip("Pieces this close (meters) to a wall count as touching it.")]
            [Min(0f)] public float touch = 0.02f;
            [Tooltip("A wall this thick (meters) lets through what its 3D Audio Raycast Material says; one twice as thick " +
                     "lets through a quarter as much.")]
            [Min(0.01f)] public float thinWall = 0.15f;
            [Tooltip("How far (meters) the bake goes through a wall to find the room behind it.")]
            [Min(0.1f)] public float wallReach = 2f;
            [Tooltip("The most solid layers the bake goes through to find the room behind a wall.")]
            [Min(1)] public int mostLayers = 3;
        }
    }
}
