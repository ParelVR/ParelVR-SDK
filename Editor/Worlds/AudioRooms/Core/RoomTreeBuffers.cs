using System.Collections.Generic;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Nodes of one octree level waiting for their Overlaps answer.</summary>
    internal sealed class NodeLevel
    {
        internal readonly List<int> Node = new List<int>(), X = new List<int>(), Y = new List<int>(), Z = new List<int>();

        internal int Count => Node.Count;

        internal void Add(int node, int x, int y, int z)
        {
            Node.Add(node);
            X.Add(x);
            Y.Add(y);
            Z.Add(z);
        }
    }

    /// <summary>Growing per-leaf arrays of the octree under construction.</summary>
    internal sealed class LeafBuffer
    {
        readonly List<int> x = new List<int>(), y = new List<int>(), z = new List<int>(), size = new List<int>();
        readonly List<bool> solid = new List<bool>();

        internal int Count => x.Count;

        internal void Add(int lx, int ly, int lz, int lsize, bool lsolid)
        {
            x.Add(lx);
            y.Add(ly);
            z.Add(lz);
            size.Add(lsize);
            solid.Add(lsolid);
        }

        internal RoomTree ToTree(RoomSpaceInput input, int[] nodes) =>
            new RoomTree(input.Origin, input.MinLeaf, input.Depth, nodes, x.ToArray(), y.ToArray(), z.ToArray(), size.ToArray(), solid.ToArray());
    }
}
