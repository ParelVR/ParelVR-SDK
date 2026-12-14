using System;
using UnityEngine;

namespace ParelVR.WorldSDK
{
    /// <summary>Low, middle and high pitch values (below ~350 Hz, between, above ~2.2 kHz).</summary>
    [Serializable]
    public struct ParelBands
    {
        public float low, mid, high;

        public ParelBands(float low, float mid, float high)
        {
            this.low = low;
            this.mid = mid;
            this.high = high;
        }

        public float this[int band] => band == 0 ? low : band == 1 ? mid : high;
    }

    /// <summary>
    /// The rooms the SDK found in a scene when it built the world, for 3D Audio Rooms: the air split into zones (rooms,
    /// halls, outdoors), the openings between them and the walls they share, measured by a ray simulation. Made by the
    /// build; not edited by hand.
    /// </summary>
    public sealed class ParelAudioRoomsData : ScriptableObject
    {
        [Serializable]
        public struct Zone
        {
            public Vector3 center;
            public Bounds bounds;
            public float volume, surface;
            public ParelBands absorptionArea, decaySeconds;
            public bool outdoors;

            /// <summary>The share of sound lost in the zone that its own surfaces and air take, the rest going to open air: 1 shut, 0 outdoors.</summary>
            public float enclosure;
        }

        /// <summary>A gap between two zones: a rectangle (centre, axes, half sizes) and how much sound it passes per band, in m2.</summary>
        [Serializable]
        public struct Opening
        {
            public int a, b;
            public Vector3 center, normal, right, up;
            public float halfWidth, halfHeight, area;
            public ParelBands coupling;
            public int door;
        }

        [Serializable]
        public struct Wall
        {
            public int a, b;
            public Vector3 center;
            public float area;
            public ParelBands transmission;
        }

        /// <summary>A point the simulation listened and played from, and the zone it ended up in.</summary>
        [Serializable]
        public struct Probe
        {
            public Vector3 position;
            public int zone;
        }

        /// <summary>The data format; bakes before <see cref="CurrentFormat"/> have no zone enclosure.</summary>
        public int format;

        public const int CurrentFormat = 2;

        /// <summary>Where the rooms were looked for; the zone tree is a cube around it.</summary>
        public Bounds area;
        public Vector3 origin;
        public float rootSize;
        public int[] lookup = new int[0];
        public Zone[] zones = new Zone[0];
        public Opening[] openings = new Opening[0];
        public Wall[] walls = new Wall[0];
        public Probe[] probes = new Probe[0];

        /// <summary>Goes up each time the rooms are found again in place, so anything built from them starts over.</summary>
        [NonSerialized] internal int Version;

        internal void Changed() => Version++;

        private void OnValidate() => Changed();

        public bool Contains(Vector3 p) => lookup.Length > 0 && area.Contains(p);

        /// <summary>The zone at <paramref name="p"/> (a point inside a wall goes to the nearer side); -1 for none.</summary>
        public int ZoneAt(Vector3 p) => ParelAudioRoomsLookup.ZoneAt(lookup, origin, rootSize, p);
    }
}
