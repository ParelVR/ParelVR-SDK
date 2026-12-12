using System.Collections.Generic;
using System.Linq;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Walls: the solid-solid faces between two zones, one entry per zone pair.</summary>
    internal static class ZoneWalls
    {
        internal static RoomWall[] Find(RoomTree tree, int[] zone)
        {
            var faces = ZoneFaces.Collect(tree, zone, i => tree.Solid[i]);
            var walls = new List<RoomWall>();
            foreach (var pair in faces.OrderBy(p => p.Key))
            {
                var centre = new WeightedSum();
                foreach (var (low, high) in pair.Value)
                {
                    var face = LeafFace.Between(tree, low, high);
                    centre.Add(face.Centre, face.Area);
                }
                walls.Add(new RoomWall { A = pair.Key.Low, B = pair.Key.High, Centre = centre.Mean, Area = (float)centre.Weight });
            }
            return walls.ToArray();
        }
    }
}
