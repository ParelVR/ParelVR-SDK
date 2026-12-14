using System;
using UnityEngine;

namespace ParelVR.WorldSDK
{
    public sealed partial class ParelAudioRoomsSettings
    {
        /// <summary>The sound simulation that tells rooms apart and measures them.</summary>
        [Serializable]
        public sealed class Rays
        {
            [Tooltip("Rays from each listening anchor when the bake tells rooms apart.")]
            [Min(64)] public int raysPerAnchor = 1024;
            [Tooltip("Rays let loose in each room to measure its echo and how much of it passes to the rooms next to it.")]
            [Min(64)] public int raysPerRoom = 4096;
            [Tooltip("Only sound that has bounced this many times counts when the bake tells rooms apart, so the levels " +
                     "say which space a point shares with the anchor, not how near it is.")]
            [Min(0)] public int fromBounce = 2;
            [Tooltip("Rays are followed until they are this much quieter (dB).")]
            [Min(10f)] public float rangeDb = 60f;
            [Tooltip("Rays are followed at most this far (meters).")]
            [Min(10f)] public float longestPath = 700f;
            [Tooltip("Rays are followed for at most this many bounces.")]
            [Min(1)] public int mostBounces = 200;
            [Tooltip("The share of bounces that scatter in a random direction instead of reflecting like a mirror.")]
            [Range(0f, 1f)] public float scattering = 0.2f;
        }

        /// <summary>The wave simulation of the bass, when Bake Bass With Waves is on.</summary>
        [Serializable]
        public sealed class Waves
        {
            [Tooltip("The size of the wave simulation's cells, in meters. Smaller reaches higher pitches and takes far longer.")]
            [Min(0.03f)] public float cell = 0.125f;
            [Tooltip("The highest pitch simulated, in Hz.")]
            [Min(20f)] public float cutoffHz = 400f;
            [Tooltip("How far (meters) the simulation of a room reaches past its box into the rooms next to it.")]
            [Min(0f)] public float reach = 4f;
            [Tooltip("Rooms that need more cells than this (in millions) keep the bass the rays measured.")]
            [Min(0.1f)] public float cellBudget = 4f;
            [Tooltip("Sound sources per room.")]
            [Min(1)] public int sourcesPerRoom = 2;
            [Tooltip("Each room is simulated for this many times its bass echo time, up to Longest Run.")]
            [Min(0.1f)] public float runPerEcho = 1.2f;
            [Tooltip("The most seconds simulated per room.")]
            [Min(0.05f)] public float longestRun = 1.5f;
            [Tooltip("The waves may change how much bass passes an opening to no less than this times what the rays found.")]
            [Min(0.01f)] public float leastFactor = 0.25f;
            [Tooltip("The waves may change how much bass passes an opening to no more than this times what the rays found.")]
            [Min(1f)] public float mostFactor = 4f;
        }

        /// <summary>How sound is heard while playing. Changes take effect at once, with no new bake.</summary>
        [Serializable]
        public sealed class Playing
        {
            [Tooltip("The most ways round through openings a sound is heard by at once; the shortest win.")]
            [Range(1, 64)] public int mostWays = 32;
            [Tooltip("Ways round less than this much (meters) longer than the straight line are heard as the direct sound.")]
            [Min(0f)] public float directWithin = 0.6f;
            [Tooltip("The ways round are heard from the direction they point on the whole when they agree at least this " +
                     "much (0 to 1), and from the loudest when they do not.")]
            [Range(0f, 1f)] public float agree = 0.5f;
            [Tooltip("Within this distance (meters) of an opening, past its own size, the next room's echo blends in.")]
            [Min(0f)] public float blendReach = 1f;
            [Tooltip("Openings less open than this share count as shut.")]
            [Range(0f, 1f)] public float shutBelow = 0.02f;
            [Tooltip("Seconds between checks of how far the doors are open.")]
            [Min(0.01f)] public float doorCheckEvery = 0.1f;
            [Tooltip("A door must move at least this share of the way before the hearing is worked out again.")]
            [Range(0f, 1f)] public float doorChange = 0.02f;
        }
    }
}
