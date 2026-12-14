using System.Collections.Generic;
using ParelVR.WorldSDK;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Puts the found zones and what the rays measured into the data the game reads.</summary>
    internal static class AudioRoomsAssemble
    {
        internal static ParelAudioRoomsData ToData(AudioRoomsFind found, List<ParelAudioOpening> doors)
        {
            RoomSpace space = found.Space;
            RoomZoning zoning = found.Zoning;
            AudioRoomsMeasure m = found.Measured;
            var data = ScriptableObject.CreateInstance<ParelAudioRoomsData>();
            data.format = ParelAudioRoomsData.CurrentFormat;
            data.area = found.Area;
            data.origin = space.Tree.Origin.ToUnity();
            data.rootSize = space.Tree.MinLeaf * (1 << space.Tree.Depth);
            data.lookup = zoning.Lookup;
            data.zones = new ParelAudioRoomsData.Zone[zoning.ZoneCount];
            for (int z = 0; z < data.zones.Length; z++) data.zones[z] = Zone(zoning, m, z);
            data.openings = new ParelAudioRoomsData.Opening[zoning.Openings.Length];
            List<Bounds> doorBounds = DoorBounds(doors, found.Settings.openings.doorReach);
            for (int o = 0; o < data.openings.Length; o++) data.openings[o] = Opening(zoning, m, o, doorBounds);
            data.walls = new ParelAudioRoomsData.Wall[zoning.Walls.Length];
            for (int w = 0; w < data.walls.Length; w++) data.walls[w] = Wall(zoning, m, w);
            data.probes = new ParelAudioRoomsData.Probe[space.Probes.Length];
            for (int p = 0; p < data.probes.Length; p++) data.probes[p] = new ParelAudioRoomsData.Probe { position = space.Probes[p].ToUnity(), zone = zoning.ZoneOfProbe[p] };
            return data;
        }

        private static ParelAudioRoomsData.Zone Zone(RoomZoning zoning, AudioRoomsMeasure m, int z)
        {
            var zone = zoning.Zones[z];
            var bounds = new Bounds();
            bounds.SetMinMax(zone.Min.ToUnity(), zone.Max.ToUnity());
            return new ParelAudioRoomsData.Zone
            {
                center = zone.Centre.ToUnity(),
                bounds = bounds,
                volume = zone.Volume,
                surface = m.Surface[z],
                absorptionArea = m.Absorption[z],
                decaySeconds = m.Decay[z],
                outdoors = m.Outdoors[z],
                enclosure = m.Enclosure[z]
            };
        }

        private static ParelAudioRoomsData.Opening Opening(RoomZoning zoning, AudioRoomsMeasure m, int o, List<Bounds> doors)
        {
            var opening = zoning.Openings[o];
            Vector3 centre = opening.Centre.ToUnity();
            return new ParelAudioRoomsData.Opening
            {
                a = opening.A,
                b = opening.B,
                center = centre,
                normal = opening.Normal.ToUnity().normalized,
                right = opening.Right.ToUnity().normalized,
                up = opening.Up.ToUnity().normalized,
                halfWidth = opening.HalfWidth,
                halfHeight = opening.HalfHeight,
                area = opening.Area + m.OpeningLeak[o],
                coupling = m.OpeningCoupling[o],
                door = DoorAt(doors, centre)
            };
        }

        private static ParelAudioRoomsData.Wall Wall(RoomZoning zoning, AudioRoomsMeasure m, int w)
        {
            var wall = zoning.Walls[w];
            return new ParelAudioRoomsData.Wall { a = wall.A, b = wall.B, center = wall.Centre.ToUnity(), area = wall.Area, transmission = m.WallTransmission[w] };
        }

        private static List<Bounds> DoorBounds(List<ParelAudioOpening> doors, float reach)
        {
            var bounds = new List<Bounds>();
            foreach (ParelAudioOpening door in doors)
            {
                var b = new Bounds(door.transform.position, Vector3.zero);
                bool any = false;
                foreach (Collider c in door.GetComponentsInChildren<Collider>())
                {
                    if (any) b.Encapsulate(c.bounds);
                    else b = c.bounds;
                    any = true;
                }

                b.Expand(reach * 2f);
                bounds.Add(b);
            }

            return bounds;
        }

        private static int DoorAt(List<Bounds> doors, Vector3 centre)
        {
            int best = -1;
            float nearest = float.MaxValue;
            for (int d = 0; d < doors.Count; d++)
            {
                if (!doors[d].Contains(centre)) continue;
                float distance = (doors[d].center - centre).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                best = d;
            }

            return best;
        }
    }
}
