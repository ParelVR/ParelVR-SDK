using System.Collections.Generic;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Source places for a zone's runs: up to count of its probes that have an air cell, spread by farthest-point sampling.</summary>
    internal static class WaveSources
    {
        internal static List<(int Cell, Vector3 At)> Pick(RoomSpace space, RoomZoning zoning, WaveGrid grid, int zone, int count)
        {
            var candidates = new List<(int Cell, Vector3 At)>();
            for (int p = 0; p < space.Probes.Length; p++)
            {
                if (zoning.ZoneOfProbe[p] != zone) continue;
                int cell = grid.AirCellNear(space.Probes[p]);
                if (cell >= 0) candidates.Add((cell, space.Probes[p]));
            }
            var places = new Vector3[candidates.Count];
            for (int k = 0; k < places.Length; k++) places[k] = candidates[k].At;
            var picked = new List<(int Cell, Vector3 At)>();
            foreach (int k in RoomAnchors.Choose(places, count)) picked.Add(candidates[k]);
            return picked;
        }
    }
}
