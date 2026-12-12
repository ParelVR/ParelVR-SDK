using System;
using System.Collections.Generic;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Sparse octree over the root cube. Leaf coordinates and sizes are in MinLeaf units; leaves are ordered largest first.</summary>
    public sealed class RoomTree
    {
        public readonly Vector3 Origin;
        public readonly float MinLeaf;
        public readonly int Depth;
        public readonly int LeafCount;
        public readonly int[] X, Y, Z, Size;
        public readonly bool[] Solid;

        /// <summary>Per node: v &gt;= 0 is an inner node with children at v..v+7, v &lt; 0 is leaf ~v.</summary>
        internal readonly int[] Nodes;

        /// <summary>Face adjacency in CSR form: the neighbours of leaf i are Adj[AdjStart[i]..AdjStart[i+1]).</summary>
        internal readonly int[] AdjStart, Adj;

        internal RoomTree(Vector3 origin, float minLeaf, int depth, int[] nodes, int[] x, int[] y, int[] z, int[] size, bool[] solid)
        {
            Origin = origin;
            MinLeaf = minLeaf;
            Depth = depth;
            Nodes = nodes;
            X = x;
            Y = y;
            Z = z;
            Size = size;
            Solid = solid;
            LeafCount = x.Length;
            RoomAdjacency.Build(this, out AdjStart, out Adj);
        }

        /// <summary>Root cube edge in MinLeaf units.</summary>
        public int RootUnits => 1 << Depth;

        /// <summary>Root cube edge in metres.</summary>
        public float RootSize => RootUnits * MinLeaf;

        /// <summary>Leaf containing the point, or -1 outside the root cube.</summary>
        public int LeafAt(Vector3 p)
        {
            var u = (p - Origin) / MinLeaf;
            float n = RootUnits;
            if (!(u.X >= 0 && u.Y >= 0 && u.Z >= 0 && u.X < n && u.Y < n && u.Z < n)) return -1;
            return ~Nodes[NodeAt((int)u.X, (int)u.Y, (int)u.Z, 1)];
        }

        public Vector3 Corner(int i) => Origin + new Vector3(X[i], Y[i], Z[i]) * MinLeaf;

        public Vector3 Centre(int i) => Corner(i) + new Vector3(Size[i] * 0.5f * MinLeaf);

        public float Edge(int i) => Size[i] * MinLeaf;

        public double Volume(int i)
        {
            double e = Edge(i);
            return e * e * e;
        }

        /// <summary>Area in square MinLeaf units of the face shared by two adjacent leaves.</summary>
        internal long SharedUnits(int i, int j)
        {
            long s = Math.Min(Size[i], Size[j]);
            return s * s;
        }

        /// <summary>Clears the list and fills it with the face neighbours of a leaf and the shared face areas in m2.</summary>
        public void Neighbours(int leaf, List<(int Leaf, float Area)> into)
        {
            into.Clear();
            float unit = MinLeaf * MinLeaf;
            for (int k = AdjStart[leaf]; k < AdjStart[leaf + 1]; k++)
            {
                int j = Adj[k];
                into.Add((j, SharedUnits(leaf, j) * unit));
            }
        }

        /// <summary>Deepest node no smaller than size units that contains the unit cell (x, y, z).</summary>
        internal int NodeAt(int x, int y, int z, int size)
        {
            int node = 0;
            int half = RootUnits >> 1;
            while (Nodes[node] >= 0 && half >= size)
            {
                node = Nodes[node] + ChildIndex(x, y, z, half);
                half >>= 1;
            }
            return node;
        }

        internal static int ChildIndex(int x, int y, int z, int half) =>
            ((x & half) != 0 ? 1 : 0) | ((y & half) != 0 ? 2 : 0) | ((z & half) != 0 ? 4 : 0);

        /// <summary>Adds the leaves across one face (0..5 = -X, +X, -Y, +Y, -Z, +Z) of a leaf.</summary>
        internal void FaceNeighbours(int leaf, int face, List<int> into)
        {
            int axis = face >> 1;
            bool up = (face & 1) != 0;
            int s = Size[leaf];
            int step = up ? s : -s;
            int x = X[leaf] + (axis == 0 ? step : 0);
            int y = Y[leaf] + (axis == 1 ? step : 0);
            int z = Z[leaf] + (axis == 2 ? step : 0);
            int n = RootUnits;
            if (x < 0 || y < 0 || z < 0 || x >= n || y >= n || z >= n) return;
            int node = NodeAt(x, y, z, s);
            if (Nodes[node] < 0) into.Add(~Nodes[node]);
            else CollectSide(node, axis, up ? 0 : 1, into);
        }

        void CollectSide(int node, int axis, int bit, List<int> into)
        {
            int first = Nodes[node];
            if (first < 0)
            {
                into.Add(~first);
                return;
            }
            for (int c = 0; c < 8; c++)
                if (((c >> axis) & 1) == bit) CollectSide(first + c, axis, bit, into);
        }
    }
}
