using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>The square face shared by two face-adjacent leaves, oriented from the first leaf to the second.</summary>
    internal struct LeafFace
    {
        internal int Axis;
        internal float Sign, Edge;
        internal Vector3 Centre;

        internal float Area => Edge * Edge;

        internal Vector3 Normal => AxisVector(Axis) * Sign;

        /// <summary>Half of each of the face's two sides, as vectors from its centre.</summary>
        internal (Vector3 S, Vector3 T) Halves => (AxisVector((Axis + 1) % 3) * (Edge * 0.5f), AxisVector((Axis + 2) % 3) * (Edge * 0.5f));

        /// <summary>How far the face reaches from its centre along an axis.</summary>
        internal float HalfAlong(Vector3 axis)
        {
            var (s, t) = Halves;
            return System.MathF.Abs(Vector3.Dot(s, axis)) + System.MathF.Abs(Vector3.Dot(t, axis));
        }

        internal static Vector3 AxisVector(int axis) => axis == 0 ? Vector3.UnitX : axis == 1 ? Vector3.UnitY : Vector3.UnitZ;

        internal static LeafFace Between(RoomTree tree, int from, int to)
        {
            var face = new LeafFace { Axis = AxisBetween(tree, from, to, out float sign), Sign = sign };
            int small = tree.Size[from] <= tree.Size[to] ? from : to;
            face.Edge = tree.Edge(small);
            float side = small == from ? sign : -sign;
            face.Centre = tree.Centre(small) + AxisVector(face.Axis) * (side * face.Edge * 0.5f);
            return face;
        }

        static int AxisBetween(RoomTree tree, int from, int to, out float sign)
        {
            if (Touches(tree.X, tree.Size, from, to, out sign)) return 0;
            if (Touches(tree.Y, tree.Size, from, to, out sign)) return 1;
            Touches(tree.Z, tree.Size, from, to, out sign);
            return 2;
        }

        static bool Touches(int[] coord, int[] size, int from, int to, out float sign)
        {
            sign = coord[from] + size[from] == coord[to] ? 1 : coord[to] + size[to] == coord[from] ? -1 : 0;
            return sign != 0;
        }
    }
}
